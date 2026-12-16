using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Upgrades;
using VeejaRobotAssistant.Common;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

public sealed class FishingSentinelRobot : StorageRobotBase<FishingSentinelRobot.Cast>
{
    public readonly record struct Cast(Point16 Position) : ISentinelJob
    {
        public bool IsPickup => false;
        public byte TypeByte => 0;
        public int ItemIndex => -1;
    }

    protected override Vector2 SpriteAnchor => new(39, 35);
    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = FishingAnimation.Wrist.Length;

    public override void FindFrame(int frameHeight)
    {
        int index = Recovering ? 6 : FishingAnimation.Frame((int)(Main.GameUpdateCount % 72),
            castTicks, Reeling ? (int)(Main.GameUpdateCount - hookedAt) : -1);
        NPC.frame = new Rectangle(0, index * RobotAnimation.FrameHeight,
            RobotAnimation.FrameWidth, RobotAnimation.FrameHeight);
    }
    protected override int DefaultWorkRadius => 20;
    protected override int DefaultWorkAreaHeight => 12;
    protected override string CenterTagKey => "fishingCenter";
    protected override string ErrorLogName => "Fishing Sentinel";
    protected override string LogKeyPrefix => "Logs.Fishing";
    protected override bool Flies => true;
    protected override bool PauseForInteraction => false;
    private int castTicks, catchType, failedFloat;
    private readonly FishingRodMount mount = new();
    private Item? reelRod;
    private ulong hookedAt;
    private Point16 reelSpot;
    private bool Reeling => catchType > 0 && Main.GameUpdateCount - hookedAt < 52;
    protected override void IdlePatrol() => NPC.velocity = Vector2.Zero;
    internal FishingTackle Tackle { get; set; } = new();
    internal Item? Rod => Tackle.Rod;
    internal Item? Bait => Tackle.Bait;

    public override void SaveData(TagCompound tag)
    {
        base.SaveData(tag);
        Tackle.Save(tag);
    }

    public override void LoadData(TagCompound tag)
    {
        base.LoadData(tag);
        Tackle = FishingTackle.Load(tag, inventory);
    }
    private SentinelFishing? fishing;
    private bool hookFailed;
    private int progress;
    protected override int JobScanFrames => 60;
    private int pondSize, required, liquid;
    private Point16? water;
    private ulong nextSearch;
    private bool lavaAllowed;
    private bool tooSmall, needsLava, blocked;
    private string lastCatch = "";

    internal int CargoLevel => inventory.Length / InventorySlots;
    internal const int MaxCargoLevel = UpgradeBars.MaxLevel;

    // SaveData includes empty slots, so the serialized array length also stores the tier.
    internal static Item[] ResizeCargo(Item[] items, int slots)
    {
        int level = Math.Clamp((slots + InventorySlots - 1) / InventorySlots, 1, MaxCargoLevel);
        int old = items.Length;
        Array.Resize(ref items, level * InventorySlots);
        for (int i = old; i < items.Length; i++) items[i] = new Item();
        return items;
    }

    internal bool UpgradeCargo() => UpgradeCargo(Main.LocalPlayer);

    internal bool UpgradeCargo(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !NPC.active || !player.active || player.dead ||
            player.Distance(NPC.Center) > 400f || CargoLevel >= MaxCargoLevel ||
            !UpgradeBars.TrySpend(player, CargoLevel)) return false;
        inventory = ResizeCargo(inventory, inventory.Length + InventorySlots);
        ModContent.GetInstance<RobotRegistry>().Track(this);
        return true;
    }

    public override void SetDefaults()
    {
        NPC.width = 28;
        NPC.height = 30;
        NPC.aiStyle = -1;
        NPC.lifeMax = 250;
        NPC.defense = 12;
        NPC.knockBackResist = 0;
        NPC.friendly = NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPCID.Sets.NoTownNPCHappiness[Type] = true;
    }

    private int GearPower => Rod is Item rod && Bait is Item bait
        ? FishingRules.Current.Apply(rod.fishingPole + bait.bait) : 0;

    private SentinelFishing? inspector;
    private SentinelFishing.Power? reading;
    private ulong refresh;
    private (Point16, int, int, int, int, int, FishingRules.Factors) key;
    private SentinelFishing.Power? ReadPower()
    {
        Locate();
        if (water is not Point16 spot || Rod is not Item rod || Bait is not Item bait) return null;
        var current = (spot, rod.type, rod.fishingPole, bait.type, bait.bait,
            RobotPotions.FishingBonus(RobotPotions.Nearest(spot.ToWorldCoordinates())), FishingRules.Current);
        if (current.Equals(key) && Main.GameUpdateCount < refresh) return reading;
        key = current;
        refresh = Main.GameUpdateCount + 60;
        try
        {
            inspector ??= new SentinelFishing();
            return reading = inspector.Inspect(spot, rod, bait, inventory);
        }
        catch (Exception error)
        {
            Mod.Logger.Warn("Cannot inspect fishing power", error);
            refresh += 540;
            inspector = null;
            return reading = null;
        }
    }

    internal string Detail(int row)
    {
        var f = FishingRules.Current;
        int rod = Rod?.fishingPole ?? 0, bait = Bait?.bait ?? 0;
        static string Signed(int n) => n.ToString("+0;-0;0");
        if (row == 0) return Text("Fishing.Base", rod, bait, rod + bait);
        if (row == 1) return Text("Fishing.Weather", Signed(f.Rain), Signed(f.Clouds), Signed(f.Time));
        if (row == 2) return Text("Fishing.Moons", Signed(f.Moon), Signed(f.Blood));
        if (ReadPower() is not { } p)
            return row == 3 ? Rod == null ? Text("Fishing.NeedRod") : Bait == null ? Text("Fishing.NeedBait")
                : water == null ? PondInfo : Text("Fishing.CheckFailed") : "";
        return row == 3 ? Text("Fishing.Extra", GearPower, Signed(p.Level - GearPower), p.Chum)
            : Text("Fishing.Penalty", p.Size, p.Required, Signed(p.Total - p.Level - p.Chum));
    }

    internal string TackleInfo => Text("Fishing.Tackle", Rod?.Name ?? "—", Bait?.Name ?? "—", Bait?.stack ?? 0);
    internal string PowerInfo
    {
        get
        {
            return Text("Fishing.Power", ReadPower()?.Total.ToString() ?? "—");
        }
    }
    internal string PondInfo
    {
        get
        {
            Locate();
            return water is null ? Text(needsLava ? "Fishing.Lava" : tooSmall ? "Fishing.Small" : blocked ? "Fishing.Blocked" : "Fishing.NoWater")
                : Text("Fishing.Pond", pondSize, required);
        }
    }
    internal string CatchInfo => Text("Fishing.Last", lastCatch.Length == 0 ? "—" : lastCatch);

    private static bool IsSurface(Point16 p)
    {
        if (!WorldGen.InWorld(p.X, p.Y, 3)) return false;
        Tile t = Main.tile[p.X, p.Y];
        return t.LiquidAmount > 0 && t.LiquidType != LiquidID.Shimmer &&
            !WorldGen.SolidTile(p.X, p.Y) && Main.tile[p.X, p.Y - 1].LiquidAmount == 0 &&
            !WorldGen.SolidTile(p.X, p.Y - 1);
    }

    private bool Reachable(Point16 p) => FishingRules.ClearCast(NPC.Center, p.X, p.Y) ||
        Collision.CanHitLine(NPC.Center, 1, 1, p.ToWorldCoordinates(), 1, 1);

    private void Locate(bool force = false)
    {
        bool lava = Rod is Item pole && Bait is Item bait &&
            (ItemID.Sets.CanFishInLava[pole.type] || ItemID.Sets.IsLavaBait[bait.type]);
        if (!force && lava == lavaAllowed && Main.GameUpdateCount < nextSearch) return;
        nextSearch = Main.GameUpdateCount + 120;
        lavaAllowed = lava;
        water = null;
        tooSmall = needsLava = blocked = false;
        pondSize = 0;
        required = 300;
        Point origin = NPC.Center.ToTileCoordinates();
        float best = float.MaxValue;
        for (int y = origin.Y - WorkHeight; y <= origin.Y + WorkHeight; y++)
        for (int x = origin.X - WorkRadius; x <= origin.X + WorkRadius; x++)
        {
            Point16 p = new(x, y);
            float distance = Vector2.DistanceSquared(NPC.Center, p.ToWorldCoordinates());
            if (distance >= best || !IsSurface(p)) continue;
            if (!Reachable(p)) { blocked = true; continue; }
            int kind = Main.tile[x, y].LiquidType;
            if (kind == LiquidID.Lava && !lava) { needsLava = true; continue; }
            int size = FishingRules.Size(x, y, kind);
            if (size < 75) { tooSmall = true; continue; }
            water = p;
            pondSize = size;
            required = FishingRules.Required(y);
            liquid = kind;
            best = distance;
        }
    }

    private bool HasRoom => Array.Exists(inventory, item => item.IsAir);

    public override void AI()
    {
        base.AI();
        if (Main.dedServ || !Reeling || Recovering) return;
        switch (Main.GameUpdateCount - hookedAt)
        {
            case 10: SoundEngine.PlaySound(SoundID.Item17, NPC.Center); break;
            case 49: SoundEngine.PlaySound(SoundID.Grab, NPC.Center); break;
        }
    }
    public override void SendExtraAI(BinaryWriter writer)
    {
        base.SendExtraAI(writer);
        ItemIO.Send(Tackle.Slots[0], writer, true, true);
        ItemIO.Send(Bait ?? new Item(), writer, true, true);
        writer.Write(castTicks);
        writer.Write(Reeling ? catchType : 0);
        writer.Write(reelSpot.X);
        writer.Write(reelSpot.Y);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        base.ReceiveExtraAI(reader);
        Tackle.Slots[0] = ItemIO.Receive(reader, true, true);
        Tackle.Slots[1] = ItemIO.Receive(reader, true, true);
        castTicks = reader.ReadInt32();
        int caught = reader.ReadInt32();
        reelSpot = new Point16(reader.ReadInt16(), reader.ReadInt16());
        if (caught > 0 && (!Reeling || caught != catchType))
        {
            hookedAt = Main.GameUpdateCount;
            reelRod = Rod?.Clone();
        }
        catchType = caught;
    }

    protected override void DiscoverJobs()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Rod == null || Bait == null || !HasRoom) return;
        Locate(true);
        if (water is Point16 p) jobs.Add(new Cast(p));
    }

    protected override void ExecuteJob(Cast job)
    {
        Item? bait = Bait;
        Item? pole = Rod;
        int power = GearPower + RobotPotions.FishingBonus(RobotPotions.Nearest(job.Position.ToWorldCoordinates()));
        if (power <= 0 || pole == null || bait == null || !HasRoom || !IsSurface(job.Position) || !Reachable(job.Position))
        {
            FinishJob(job, false);
            return;
        }
        if (Main.tile[job.Position.X, job.Position.Y].LiquidType != liquid ||
            (liquid == LiquidID.Lava && !ItemID.Sets.CanFishInLava[pole.type] && !ItemID.Sets.IsLavaBait[bait.type]))
        {
            FinishJob(job, false);
            return;
        }
        NPC.direction = NPC.spriteDirection = job.Position.X < NPC.Center.X / 16f ? -1 : 1;
        castTicks++;
        if (castTicks <= 36 && castTicks % 6 == 0) NPC.netUpdate = true;
        if (castTicks == 10)
            SoundEngine.PlaySound(pole.UseSound ?? SoundID.Item1, NPC.Center);
        if (castTicks == 35)
            SoundEngine.PlaySound(SoundID.SplashWeak, job.Position.ToWorldCoordinates());
        progress += Main.rand.Next(1, 3) + power / 30;
        if (Main.rand.Next(300) < power) progress += Main.rand.Next(1, 3);
        if (Main.rand.Next(60) == 0) progress += 60;
        if (progress <= 660) return;
        progress = 0;
        Locate(true);
        if (water is not Point16 p || p != job.Position)
        {
            FinishJob(job, false);
            return;
        }
        // FishingCheck already rolls the bite and the loot. Never make a second roll here.
        Item? caught;
        bool consume;
        try
        {
            fishing ??= new SentinelFishing();
            caught = fishing.Roll(p, pole, bait, inventory, out consume);
            hookFailed = false;
        }
        catch (Exception error)
        {
            if (!hookFailed) Mod.Logger.Error("Fishing check failed. Retrying without consuming bait.", error);
            hookFailed = true;
            fishing = null;
            FinishJob(job, false);
            return;
        }
        if (caught == null) return;
        int empty = Array.FindIndex(inventory, item => item.IsAir);
        if (empty < 0) { FinishJob(job, false); return; }
        // Preserve modded data and respect CanStack. A free slot is reserved for the remainder.
        string name = caught.Name;
        int caughtType = caught.type;
        foreach (Item stored in inventory)
        {
            if (stored.IsAir || stored.type != caught.type || stored.stack >= stored.maxStack ||
                stored.prefix != caught.prefix || ReferenceEquals(stored, bait)) continue;
            ItemLoader.TryStackItems(stored, caught, out _);
            if (caught.IsAir || caught.stack <= 0) break;
        }
        if (!caught.IsAir && caught.stack > 0) inventory[empty] = caught;
        lastCatch = name;
        catchType = caughtType;
        NPC.netUpdate = true;
        reelSpot = p;
        reelRod = pole.Clone();
        hookedAt = Main.GameUpdateCount;
        SoundEngine.PlaySound(SoundID.Splash, p.ToWorldCoordinates());
        if (consume && --bait.stack <= 0) bait.TurnToAir();
        for (int i = 0; i < 5; i++) Dust.NewDust(p.ToWorldCoordinates(), 10, 4, DustID.Water);
        FinishJob(job, true);
    }

    protected override void OnJobFinishing(Cast job) => castTicks = progress = 0;
    protected override string GetActivityStatusText()
    {
        if (Reeling) return Text("Fishing.Reeling");
        if (Rod == null) return Text("Fishing.NeedRod");
        if (Bait == null) return Text("Fishing.NeedBait");
        if (!HasRoom) return Text("Fishing.Full");
        if (hookFailed) return Text("Fishing.CheckFailed");
        Locate();
        return water == null ? PondInfo : Text(currentJob.HasValue ? "Fishing.Casting" : "Fishing.Ready");
    }
    protected override string GetInventoryStatusText() => Text("Fishing.BaitCount", Bait?.stack ?? 0);
    public override string GetChat() => RebuildTicks > 0 ? base.GetChat() :
        CustomDisplayName + "\n" + GetActivityStatusText();

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        base.PreDraw(batch, screenPos, drawColor);
        bool reel = Reeling;
        Item? rod = reel ? reelRod : Rod;
        if (Recovering || RebuildTicks > 0 || rod == null || (!reel && currentJob == null)) return false;
        Point16 spot = reel ? reelSpot : currentJob.GetValueOrDefault().Position;
        float age = reel ? Main.GameUpdateCount - hookedAt : 0;
        float pull = MathHelper.SmoothStep(0, 1, Math.Clamp((age - 9) / 40f, 0, 1));
        float flight = reel ? 1 : Math.Clamp((castTicks - 9) / 26f, 0, 1);
        float wave = MathF.Sin(Main.GameUpdateCount * .085f);
        float angle = reel ? .3f - .98f * MathHelper.SmoothStep(0, 1, Math.Clamp((age - 6) / 16, 0, 1)) + .4f * pull
            : castTicks < 10 ? -.09f * castTicks : castTicks < 25 ? MathHelper.SmoothStep(-.9f, .26f, (castTicks - 10) / 15f)
            : .14f + wave * .07f;
        int direction = NPC.spriteDirection < 0 ? -1 : 1;
        angle *= direction;
        Vector2 wrist = FishingAnimation.Wrist[NPC.frame.Y / RobotAnimation.FrameHeight].ToVector2() * 2
            + Vector2.One - SpriteAnchor;
        Vector2 grip = SpritePosition(screenPos) + new Vector2(direction * wrist.X, wrist.Y) * NPC.scale;
        Main.GetItemDrawFrame(rod.type, out Texture2D texture, out Rectangle frame);
        float scale = 38f / Math.Max(frame.Width, frame.Height);
        bool left = direction < 0;
        var (handle, eye) = mount.Anchors(texture, frame);
        Vector2 span = eye - handle;
        if (left)
        {
            handle.X = frame.Width - handle.X;
            span.X = -span.X;
        }
        Vector2 tip = grip + span.RotatedBy(angle) * scale;
        Vector2 surface = spot.ToWorldCoordinates() - screenPos;
        surface.Y += 7 - 16 * Main.tile[spot.X, spot.Y].LiquidAmount / 255f + wave * 2;
        Vector2 bobber = reel ? Vector2.Lerp(surface, grip, pull) : Vector2.Lerp(tip, surface, flight);
        bobber.Y += reel ? 9 * MathF.Sin(MathF.Min(1, age / 12) * MathF.PI) - 48 * MathF.Sin(pull * MathF.PI)
            : -FishingRules.CastLift * MathF.Sin(flight * MathF.PI);
        if (failedFloat != rod.shoot)
        {
            try
            {
                fishing ??= new SentinelFishing();
                Vector2 end = fishing.Draw(rod, direction, tip + screenPos, bobber + screenPos,
                    reel && age >= 10 ? catchType : 0, flight >= 1 && (!reel || age < 10)) - screenPos;
                // Fit the visible rod to the actual line origin, including the first
                // frame after a rod swap or direction change.
                float length = Vector2.Distance(grip, end);
                if (length > 1 && length < 100 && span.LengthSquared() > 1)
                {
                    angle = (end - grip).ToRotation() - span.ToRotation();
                    scale = length / span.Length();
                }
            }
            catch (Exception error)
            {
                failedFloat = rod.shoot;
                Mod.Logger.Warn($"Failed to render fishing float {rod.shoot}", error);
            }
        }
        batch.Draw(texture, grip, frame, drawColor, angle, handle, scale,
            left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        return false;
    }

    protected override bool TryDropPackedRemote(IEntitySource source)
    {
        int slot = Item.NewItem(source, NPC.Hitbox, ModContent.ItemType<FishingSentinelRemote>(), noBroadcast: true);
        if (slot < 0 || slot >= Main.maxItems || Main.item[slot].ModItem is not FishingSentinelRemote remote)
            return false;
        remote.StoreRobot(this);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncItem, number: slot);
        return true;
    }

    protected override void LogDeployed() => Log("Deployed at fishing spot.");
    protected override void LogJobSelected(Cast job) => Log($"Cast at {job.Position}.");
    protected override string DescribeJob(Cast? job) => job?.Position.ToString() ?? "-";
    protected override string JobFinishedMessage(Cast job, bool completed) => $"Fishing at {job.Position}: {completed}.";
    protected override Cast ReadJobExtraAI(BinaryReader reader)
    {
        reader.ReadByte();
        return new Cast(new Point16(reader.ReadInt16(), reader.ReadInt16()));
    }
    protected override bool IsValidPickupIndex(int itemIndex) => false;
    protected override bool TryStorePickup(int itemIndex) => false;
    protected override void OnMovementStuck() { }
}
