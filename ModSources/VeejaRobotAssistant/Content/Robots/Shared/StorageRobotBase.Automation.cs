using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Configs;
using VeejaRobotAssistant.Common.Navigation;
using VeejaRobotAssistant.Common.Upgrades;

namespace VeejaRobotAssistant.Content.Robots.Shared;

public abstract partial class StorageRobotBase<TJob> where TJob : struct, ISentinelJob
{
    protected virtual int JobTimeoutTicks => 1200;
    protected virtual bool Flies => false;
    protected float TravelSpeed => RobotMovement.Speed(1.25f, MovementLevel);

    public override void AI()
    {
        if (Flies && Main.netMode != NetmodeID.MultiplayerClient)
            NPC.velocity = Vector2.Zero;
        UpdateRepairs();
        RunAutomationAI();
#if VEEJA_DEV
        if (Vector2.DistanceSquared(NPC.Center, lastMotionAnchor) >= 1f)
        {
            lastMotionAnchor = NPC.Center;
            lastMotionTick = Main.GameUpdateCount;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient && ++aiHeartbeatTimer >= 300)
        {
            aiHeartbeatTimer = 0;
            string state = Rebuilding ? "rebuilding" : Recovering ? "recovering" :
                interactionWasOpen ? "interaction" : !enabled ? "paused" :
                currentJob.HasValue ? "working" : idleResting ? "resting" : "patrolling";
            Log($"state={state} job={currentJob} queued={jobs.Count} jobTicks={activeJobTimer} stationaryTicks={Main.GameUpdateCount - lastMotionTick} " +
                $"idleTicksLeft={idleBehaviorTimer} patrolX={idleTargetX / 16f:0.0} velocity={NPC.velocity} collision={NPC.collideX},{NPC.collideY}");
        }
#endif
        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            float pause = !enabled || Recovering || interactionWasOpen ? 1 : 0;
            if (NPC.ai[2] != pause)
            {
                NPC.ai[2] = pause;
                NPC.netUpdate = true;
            }
        }
        UpdateAnimation();
    }

    protected virtual bool PauseForInteraction => true;
    private void RunAutomationAI()
    {
        NPC.timeLeft = 750;
        if (Rebuilding) return;
        ReleasePendingOverflowItems();
        // Keep the robot still while its dialogue or storage is open so players can interact reliably.
        bool dialogueOpen = Main.netMode != NetmodeID.Server && Main.LocalPlayer.talkNPC == NPC.whoAmI;
        bool storageOpen = Main.netMode != NetmodeID.Server && Common.UI.RobotManagementSystem.IsOpenFor(NPC.whoAmI);
        if (Recovering)
        {
            NPC.velocity.X = 0f;
            return;
        }
        if (PauseForInteraction && (dialogueOpen || storageOpen))
        {
            NPC.velocity.X = 0f;
            // This is deliberately throttled: it makes a genuine interaction pause visible in
            // the debug log without turning an idle robot into a log flood.
            if (!interactionWasOpen || ++interactionPauseLogTimer >= 300)
            {
                interactionWasOpen = true;
                interactionPauseLogTimer = 0;
                Log($"Automation paused for player interaction ({(storageOpen ? "storage" : "dialogue")}).");
            }
            return;
        }

        interactionWasOpen = false;
        interactionPauseLogTimer = 0;

        if (!enabled || Main.netMode == NetmodeID.MultiplayerClient)
            return;

        // Keep all mutable world work inside this boundary: a bad tile/item state pauses this robot, not the game.
        try
        {
            RunServerAI();
        }
        catch (Exception exception)
        {
            enabled = false;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            Mod.Logger.Error($"[{ErrorLogName} #{NPC.whoAmI}] Paused after an unexpected automation error.", exception);
        }
    }

    // Scan only when idle, then prefer the nearest job within each priority. World changes
    // invalidate a job instead of retrying forever.
    private void RunServerAI()
    {
        // Nearby drops behave like vanilla player pickups: items visibly fly toward the robot
        // and are only transferred after reaching it. Distant drops still become walk-to jobs.
        AttractNearbyItems();

        if (currentJob is null && jobs.Count == 0 && ++scanTimer >= JobScanFrames)
        {
            scanTimer = 0;
            DiscoverJobs();
        }

        if (currentJob is null && jobs.Count > 0)
            SelectNearestJob();

        if (currentJob is TJob job)
        {
            // A malformed item/tile state must never hold the sole active-job slot forever.
            // This is a last-resort guard; normal walking, chopping, and pickup work finish far sooner.
            if (++activeJobTimer >= JobTimeoutTicks)
            {
                Log($"Timed out after {activeJobTimer} ticks while executing {DescribeJob(job)}; discarded the job and resumed patrol.");
                FinishJob(job, false);
                return;
            }
            ExecuteJob(job);
            return;
        }

        activeJobTimer = 0;
        ResetWorkAnimation();
        IdlePatrol();
    }

    protected virtual int JobPriority(TJob job) => 0;

    private void SelectNearestJob()
    {
        // Nearest-target routing is predictable and inexpensive in these work areas.
        int index = 0;
        float bestDistance = float.MaxValue;
        int bestPriority = int.MinValue;
        for (int i = 0; i < jobs.Count; i++)
        {
            float distance = Vector2.DistanceSquared(NPC.Center, jobs[i].Position.ToWorldCoordinates());
            int priority = JobPriority(jobs[i]);
            if (priority > bestPriority || (priority == bestPriority && distance < bestDistance))
            {
                bestPriority = priority;
                bestDistance = distance;
                index = i;
            }
        }

        currentJob = jobs[index];
        jobs.RemoveAt(index);
        activeJobTimer = 0;
        LogJobSelected(currentJob.Value);
    }

    protected void AnimatePickup(TJob job)
    {
        if (!IsValidPickupIndex(job.ItemIndex))
        {
            pickupAnimationItemIndex = -1;
            FinishJob(job, false);
            return;
        }

        if (pickupAnimationItemIndex != job.ItemIndex)
        {
            pickupAnimationItemIndex = job.ItemIndex;
            Log($"Reached pickup item #{job.ItemIndex}; beginning item attraction.");
            OnPickupAnimationStarted(job.ItemIndex);
        }

        Item item = Main.item[job.ItemIndex];
        if (!AttractItem(item, out float distance) || distance > ItemAbsorbRange)
            return;

        bool completed = TryStorePickup(job.ItemIndex);
        if (completed)
            PlayPickupEffects();

        pickupAnimationItemIndex = -1;
        FinishJob(job, completed);
    }

    private void AttractNearbyItems()
    {
        for (int itemIndex = 0; itemIndex < Main.maxItems; itemIndex++)
        {
            if (!IsValidPickupIndex(itemIndex))
                continue;

            Item item = Main.item[itemIndex];
            if (!CanStore(item) || !AttractItem(item, out float distance) || distance > ItemAbsorbRange)
                continue;

            if (TryStorePickup(itemIndex))
                PlayPickupEffects();
        }
    }

    private bool AttractItem(Item item, out float distance)
    {
        Vector2 offset = NPC.Center - item.Center;
        distance = offset.Length();
        if (distance > ItemAttractionRange
            || !Collision.CanHitLine(item.position, item.width, item.height, NPC.position, NPC.width, NPC.height))
            return false;

        item.noGrabDelay = 0;
        float speed = MathHelper.Lerp(5f, 15f, 1f - distance / ItemAttractionRange);
        Vector2 targetVelocity = offset.SafeNormalize(Vector2.Zero) * speed;
        item.velocity = Vector2.Lerp(item.velocity, targetVelocity, 0.3f);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncItem, number: item.whoAmI);
        return true;
    }

    private void PlayPickupEffects()
    {
        SoundEngine.PlaySound(SoundID.Grab, NPC.Center);
        for (int i = 0; i < 8; i++)
        {
            Dust dust = Dust.NewDustPerfect(NPC.Center, DustID.TintableDustLighted, Main.rand.NextVector2Circular(1.5f, 1.5f), 0, new Color(151, 215, 255), 0.8f);
            dust.noGravity = true;
        }
    }

    protected void FinishJob(TJob job, bool completed)
    {
        // A target can be altered by the player, growth, or another mod while waiting in the queue.
        // Either result consumes the job, preventing duplicate execution and an infinite retry loop.
        ResetWorkAnimation();
        OnJobFinishing(job);
        Log(JobFinishedMessage(job, completed));
        DebugChat(Text($"{LogKeyPrefix}.{(completed ? "Completed" : "Discarded")}", DescribeJob(job)));
        currentJob = null;
        activeJobTimer = 0;
        NPC.netUpdate = true;
    }

    private protected virtual GardenNavigator? IdleFlight => null;

    protected virtual void IdlePatrol()
    {
        GardenNavigator? flight = IdleFlight;
        Point center = new(workCenter.X, workCenter.Y);
        if (flight != null && flight.TryGreeting(NPC, center, WorkRadius, WorkHeight, out Vector2 nearby))
        {
            flight.FlyTo(NPC, nearby, TravelSpeed);
            return;
        }
        if (idleResting)
        {
            NPC.velocity.X = 0f;
            // An upper-row job can interrupt a rest. Descend even if no walk is due.
            if (flight != null) FlyLow(flight, center, NPC.Center.X);
            if (--idleBehaviorTimer <= 0)
                ChooseIdleWalk();
            return;
        }

        bool reachedTarget = patrolDirection < 0 ? NPC.Center.X <= idleTargetX : NPC.Center.X >= idleTargetX;
        if (reachedTarget || --idleBehaviorTimer <= 0)
        {
            idleResting = true;
            idleBehaviorTimer = Main.rand.Next(IdleRestMinimum, IdleRestMaximum + 1);
            NPC.velocity.X = 0f;
            OnIdleRestStarted();
            NPC.netUpdate = true;
            return;
        }

        if (flight != null)
            FlyLow(flight, center, idleTargetX);
        else
            MoveToward(new Vector2(idleTargetX, workCenter.Y * 16), float.PositiveInfinity);
    }

    private void FlyLow(GardenNavigator flight, Point center, float x)
    {
        Vector2 target = flight.PatrolTarget(x, center, WorkRadius, WorkHeight, !IsWoodlandArt);
        if (!flight.FlyTo(NPC, target, TravelSpeed))
        {
            NPC.velocity = Vector2.Zero;
            if (!idleResting) idleBehaviorTimer = 0;
        }
    }

    private void ChooseIdleWalk(bool preferOppositeDirection = false)
    {
        float left = (workCenter.X - WorkRadius) * 16f;
        float right = (workCenter.X + WorkRadius) * 16f;
        patrolDirection = preferOppositeDirection ? -patrolDirection : (Main.rand.NextBool() ? 1 : -1);
        float maximumDistance = Main.rand.Next(4, WorkRadius + 1) * 16f;
        idleTargetX = MathHelper.Clamp(NPC.Center.X + patrolDirection * maximumDistance, left, right);
        // If the selected side is already at the boundary, walk toward a random point on the other side instead.
        if (Math.Abs(idleTargetX - NPC.Center.X) < 8f)
            idleTargetX = MathHelper.Clamp(NPC.Center.X - patrolDirection * maximumDistance, left, right);
        patrolDirection = NPC.Center.X <= idleTargetX ? 1 : -1;
        idleResting = false;
        idleBehaviorTimer = Main.rand.Next(IdleWalkMinimum, IdleWalkMaximum + 1);
        OnIdleWalkChosen();
        NPC.netUpdate = true;
    }

    protected void MoveToward(Vector2 target, float verticalReach)
    {
        float targetX = target.X;
        ResetWorkAnimation();
        float horizontalDistance = targetX - NPC.Center.X;
        if (Math.Abs(horizontalDistance) <= TaskReachHorizontalDistance && Math.Abs(target.Y - NPC.Center.Y) <= verticalReach)
        {
            NPC.velocity.X = 0f;
            stuckTimer = 0;
            noProgressTimer = 0;
            ResetMovementProgress(targetX);
            return;
        }

        int desiredDirection = navigation.Direction(NPC, target, TaskReachHorizontalDistance, verticalReach, out bool jump);
        if (desiredDirection != 0)
            NPC.direction = NPC.spriteDirection = desiredDirection;
        NPC.velocity.X = desiredDirection * TravelSpeed;

        if (++movementLogTimer >= 60)
        {
            movementLogTimer = 0;
            string job = currentJob is TJob active ? DescribeJob(active) : "patrol";
            Log($"Moving {job}: x gap={horizontalDistance:0}px, position={NPC.Center.ToTileCoordinates().X},{NPC.Center.ToTileCoordinates().Y}, collision={NPC.collideX}.");
        }

        if ((jump || NPC.collideX && desiredDirection != 0) && NPC.velocity.Y == 0f)
        {
            NPC.velocity.Y = -5f;
            stuckTimer++;
        }
        else
        {
            stuckTimer = 0;
        }

        // Do not count vertical jumping as route progress.  It previously reset this counter
        // while a robot repeatedly jumped into a wall, leaving it vibrating at the patrol edge.
        float distanceToTarget = Math.Abs(horizontalDistance);
        if (Math.Abs(targetX - lastMovementTargetX) > 2f)
        {
            lastMovementTargetX = targetX;
            lastHorizontalDistance = distanceToTarget;
            noProgressTimer = 0;
        }
        else if (distanceToTarget < lastHorizontalDistance - 0.25f)
        {
            lastHorizontalDistance = distanceToTarget;
            noProgressTimer = 0;
        }
        else
        {
            noProgressTimer++;
        }

        if (stuckTimer >= 45 || noProgressTimer >= 90)
        {
            bool wasExecutingJob = currentJob is not null;
            // Never relocate a visible NPC to recover from terrain.  An unreachable task is
            // discarded at the robot's actual position, then it resumes a natural patrol.
            NPC.velocity = Vector2.Zero;
            stuckTimer = 0;
            noProgressTimer = 0;
            movementLogTimer = 0;
            ResetMovementProgress(float.NaN);
            Log($"Movement stalled while {(wasExecutingJob ? DescribeJob(currentJob) : "patrolling")}; {(wasExecutingJob ? "discarded the unreachable job and resumed patrol" : "reversing patrol direction")}.");
            if (wasExecutingJob)
                OnMovementStuck();
            ChooseIdleWalk(preferOppositeDirection: !wasExecutingJob);
        }
    }

    private void ResetMovementProgress(float targetX)
    {
        lastMovementTargetX = targetX;
        lastHorizontalDistance = float.MaxValue;
    }
}
