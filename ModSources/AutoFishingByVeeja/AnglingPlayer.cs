using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AutoFishingByVeeja;

public sealed class AnglingPlayer : ModPlayer
{
    private enum Phase { Idle, Ready, Casting, Waiting, Returning }
    private Phase phase;
    private Item? rod;
    private Vector2 aim;
    private int reelBait;
    private bool pressing, inventoryInput, reportPool;
    // At 60 updates per second, eight ticks leave the dip and recovery visible.
    private const int PauseTicks = 8;
    private int biteTicks, recoveredTicks;
    private int biteIdentity = -1;
    private int ticks;
    internal bool Running => phase != Phase.Idle;
    private static AnglingConfig Config => ModContent.GetInstance<AnglingConfig>();

    private void Stop(string? reason = null, params object[] values)
    {
        phase = Phase.Idle;
        inventoryInput = false;
        rod = null;
        reelBait = 0;
        biteTicks = recoveredTicks = 0;
        biteIdentity = -1;
        ticks = 0;
        if (reason != null && Config.ShowMessages)
            Main.NewText(Language.GetTextValue("Mods.AutoFishingByVeeja." + reason, values), new Color(136, 255, 209));
    }

    public override void UpdateDead() => Stop();
    public override void OnEnterWorld() => Stop();

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Player.whoAmI == Main.myPlayer && AutoFishingByVeeja.Toggle.JustPressed)
            Toggle();
    }

    private static bool IsPole(Item item) => !item.IsAir && item.fishingPole > 0 && item.shootSpeed > 0;

    private void Toggle()
    {
        if (Running) { Stop(); return; }
        if (ModLoader.HasMod("AutoFishing")) { Stop("Conflict"); return; }
        if (!Config.Enabled) { Stop("Disabled"); return; }
        if (Player.dead || Player.CCed || Player.noItems || Player.itemAnimation > 0 ||
            Main.mapFullscreen || Player.talkNPC >= 0 || !Main.mouseItem.IsAir)
        {
            Stop("Busy");
            return;
        }

        if (!IsPole(Player.HeldItem))
        {
            int best = -1;
            for (int i = 0; i < 10; i++)
            {
                Item item = Player.inventory[i];
                if (IsPole(item) &&
                    (best < 0 || item.fishingPole > Player.inventory[best].fishingPole))
                    best = i;
            }
            if (best < 0) { Stop("NoRod"); return; }
            Player.selectedItem = best;
        }

        rod = Player.HeldItem;
        reportPool = Config.ShowMessages;
        phase = Phase.Ready;
    }

    // The normal rod-use path handles consumption, accessories, rewards and networking.
    // The selected stack stays in its original slot.
    private Item? SelectBait()
    {
        Item? bait = Player.GetFishingConditions().Bait;
        if (bait == null || bait.IsAir || bait.bait <= 0)
            Stop("NoBait");
        else if (bait.type == ItemID.TruffleWorm)
            Stop("SpecialBait");
        else
            return bait;
        return null;
    }

    public override bool PreItemCheck()
    {
        if (!Running || Player.whoAmI != Main.myPlayer)
            return true;

        if (!Config.Enabled || Player.dead || rod == null || !IsPole(rod))
        {
            Stop();
            return true;
        }

        // dropItemCheck temporarily selects the cursor slot. Vanilla bobber AI
        // kills the float if that slot isn't a rod. Keep the original pole selected
        // before ItemCheck and projectile AI, leaving both cursor items untouched.
        if (Player.selectedItem == 58 && (uint)Player.oldSelectItem < 58 &&
            Player.inventory[Player.oldSelectItem] == rod)
            Player.selectedItem = Player.oldSelectItem;

        // Consume the inventory click, not the fishing update. A bite during
        // a drag should still go through the usual reel and recast sequence.
        if (!Main.mouseLeft && !Player.controlUseItem)
            inventoryInput = false;
        else if (Player.mouseInterface || !Main.mouseItem.IsAir)
            inventoryInput = true;
        if (inventoryInput)
            Player.controlUseItem = false;

        if (Player.HeldItem != rod || !IsPole(Player.HeldItem) ||
            (Player.controlUseItem && Player.releaseUseItem))
        {
            Stop();
            return true;
        }

        bool any = false, deployed = false, wet = false;
        int biting = -1;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != Player.whoAmI || !p.bobber)
                continue;
            any = true;
            if (p.ai[0] != 0)
                continue;
            deployed = true;
            wet |= p.wet;
            if (reportPool && p.wet && Config.ShowMessages)
            {
                int count = CastPlanner.MeasurePool(p.Center, out int optimal);
                if (count > 0)
                {
                    reportPool = false;
                    string key = count < optimal ? "PoolPenalty" : "PoolSize";
                    Main.NewText(Language.GetTextValue("Mods.AutoFishingByVeeja." + key,
                        count), new Color(136, 255, 209));
                }
            }
            if (biting < 0 && p.ai[1] < 0 && p.localAI[1] != 0)
                biting = p.identity;
        }

        if (phase == Phase.Casting)
        {
            if (deployed) { phase = Phase.Waiting; ticks = 0; }
            else if (++ticks > 60) Stop("NoCast");
            return true;
        }

        if (biting != biteIdentity)
        {
            biteTicks = 0;
            biteIdentity = biting;
        }
        if (biting >= 0 && biteTicks < PauseTicks)
            biteTicks++;
        if (phase == Phase.Returning && !any && recoveredTicks < PauseTicks)
            recoveredTicks++;

        if (Player.controlUseItem || Player.itemAnimation > 0 || Player.itemTime > 0 ||
            Player.noItems || Player.CCed || Player.talkNPC >= 0 || Main.drawingPlayerChat ||
            Main.mapFullscreen)
            return true;

        if (phase == Phase.Waiting)
        {
            if (!deployed) { Stop(); return true; }
            if (!wet && ++ticks > 150) { Stop("NoWater"); return true; }
            if (wet) ticks = 0;
            if (biting < 0 || (!Config.FastMode && biteTicks < PauseTicks) ||
                SelectBait() is not Item selectedBait)
                return true;
            // Preserve the bait type before the game consumes the last item in a stack.
            reelBait = selectedBait.type;
            recoveredTicks = 0;
            phase = Phase.Returning;
            ticks = 0;
        }
        else
        {
            if (any)
            {
                if (phase == Phase.Ready && deployed)
                {
                    // Take over an existing cast, without sending a second use.
                    phase = Phase.Waiting;
                    ticks = 0;
                }
                else if (++ticks > 180)
                    Stop("NoCast");
                return true;
            }

            if (phase == Phase.Returning && !Config.FastMode && recoveredTicks < PauseTicks)
                return true;

            Item? bait = SelectBait();
            if (bait == null) return true;
            Item pole = Player.HeldItem;
            bool lava = Player.accLavaFishing || ItemID.Sets.CanFishInLava[pole.type] ||
                ItemID.Sets.IsLavaBait[bait.type];
            if (!CastPlanner.TryAim(Player.MountedCenter, pole.shootSpeed, lava, Config.FastMode, Player.direction, out aim, out var shortage))
            {
                if (shortage.Missing > 0)
                    Stop("PoolTooSmall", shortage.Count, shortage.Missing);
                else
                    Stop("NoWater");
                return true;
            }
            phase = Phase.Casting;
            ticks = 0;
        }

        pressing = true;
        Player.releaseUseItem = true;
        Player.controlUseItem = true;
        return true;
    }

    public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity,
        ref int type, ref int damage, ref float knockback)
    {
        if (phase != Phase.Casting || item != rod)
            return;
        velocity = aim;
        if (aim.X != 0)
            Player.ChangeDir(aim.X > 0 ? 1 : -1);
    }

    public override void PostItemCheck()
    {
        if (!pressing) return;
        Player.controlUseItem = false;
        pressing = false;

        // Vanilla marks a snapped line and a hooked NPC as state 2 on the reel tick.
        // A negative local catch ID represents an NPC, never a missed fish.
        if (phase != Phase.Returning || !Config.ShowMessages)
            return;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != Player.whoAmI || !p.bobber || p.ai[0] != 2 || p.ai[1] >= 0)
                continue;
            int hooked = (int)p.localAI[1];
            if (hooked < 0 && hooked > -NPCLoader.NPCCount)
                Announce("Hooked", Lang.GetNPCNameValue(-hooked), ItemLabel(reelBait));
            else if (hooked > 0 && Config.ShowEscaped)
                Announce("Escaped", ItemLabel(reelBait));
        }
    }

    // Only announce the actual reward on return, never a prediction at bite time.
    public override void ModifyCaughtFish(Item fish)
    {
        if (Player.whoAmI != Main.myPlayer || phase != Phase.Returning || !Config.ShowMessages ||
            fish.IsAir || (Config.FilterSmallCatch && fish.rare <= ItemRarityID.White))
            return;

        Announce("Caught", ItemLabel(fish.type), ItemLabel(reelBait));
    }

    private static string ItemLabel(int type) =>
        Config.ShowItemIcons ? $"[i:{type}]" : Lang.GetItemNameValue(type);

    private static void Announce(string key, params object[] values)
    {
        string message = Language.GetTextValue("Mods.AutoFishingByVeeja." + key, values);
        if (Config.SharedMessages && Main.netMode == NetmodeID.MultiplayerClient)
            ChatHelper.SendChatMessageFromClient(new ChatMessage(message));
        else
            Main.NewText(message, new Color(136, 255, 209));
    }
}
