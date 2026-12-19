using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Combat;

internal readonly record struct BannerBonus(float Dealt, float Received)
{
    internal static readonly BannerBonus None = new(1f, 1f);

    // Use the same tML hooks as the player, including any active bag upgrades.
    internal static BannerBonus Local(Player player, int id)
    {
        if (id <= 0 || id >= Main.SceneMetrics.NPCBannerBuff.Length || !player.HasNPCBannerBuff(id))
            return None;
        NPC.HitModifiers hit = new();
        Player.HurtModifiers hurt = new();
        player.ApplyBannerOffenseBuff(id, ref hit);
        player.ApplyBannerDefenseBuff(id, ref hurt);
        return new(hit.TargetDamageMultiplier.Value, hurt.IncomingDamageMultiplier.Value);
    }

    internal static BannerBonus For(Player player, string owner, int id)
    {
        if (id <= 0 || !player.active || player.dead) return None;
        if (Main.netMode == NetmodeID.SinglePlayer) return Local(player, id);
        if (Main.netMode != NetmodeID.Server || owner.Length == 0 || player.name != owner) return None;
        return player.GetModPlayer<CombatBannerPlayer>().Lookup(id);
    }
}

// SceneMetrics and portable banner inventories are local to the player. Never
// read the server's shared scene as if it belonged to the projectile owner.
public sealed class CombatBannerPlayer : ModPlayer
{
    private readonly Dictionary<int, BannerBonus> active = new();
    private readonly Dictionary<int, BannerBonus> staging = new();
    private ulong updated;
    private const int MaxEntries = 5000;

    internal BannerBonus Lookup(int id) => Main.GameUpdateCount - updated < 180
        ? active.GetValueOrDefault(id, BannerBonus.None) : BannerBonus.None;

    public override void OnEnterWorld() => Clear();
    public override void PlayerDisconnect() => Clear();
    public override void UpdateDead() => Clear();

    private void Clear()
    {
        active.Clear();
        staging.Clear();
        updated = 0;
    }

    public override void PostUpdate()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer ||
            Main.GameUpdateCount % 15 != 0) return;

        staging.Clear();
        bool changed = false;
        bool[] flags = Main.SceneMetrics.NPCBannerBuff;
        for (int id = 1; id < flags.Length && staging.Count < MaxEntries; id++)
        {
            if (!flags[id]) continue;
            BannerBonus bonus = BannerBonus.Local(Player, id);
            if (bonus == BannerBonus.None) continue;
            staging.Add(id, bonus);
            changed |= !active.TryGetValue(id, out var old) || old != bonus;
        }
        if (!changed && staging.Count == active.Count &&
            (active.Count == 0 || Main.GameUpdateCount - updated < 90)) return;

        var packet = Mod.GetPacket();
        packet.Write((byte)VeejaRobotAssistant.PacketType.CombatBanners);
        packet.Write((ushort)staging.Count);
        foreach (var (id, bonus) in staging)
        {
            packet.Write(id);
            packet.Write(bonus.Dealt);
            packet.Write(bonus.Received);
        }
        packet.Send();
        Commit();
    }

    private void Commit()
    {
        active.Clear();
        foreach (var entry in staging) active.Add(entry.Key, entry.Value);
        updated = Main.GameUpdateCount;
    }

    internal void Receive(BinaryReader reader)
    {
        // tML can pass a reader backed by a larger, reusable message buffer.
        var stream = reader.BaseStream;
        if (stream.Length - stream.Position < 2) return;
        int count = reader.ReadUInt16();
        if (count > MaxEntries || stream.Length - stream.Position < count * 12) return;
        bool accept = Player.active && !Player.dead &&
            (updated == 0 || Main.GameUpdateCount - updated >= 3);
        staging.Clear();
        for (int i = 0; i < count; i++)
        {
            int id = reader.ReadInt32();
            var bonus = new BannerBonus(reader.ReadSingle(), reader.ReadSingle());
            if (accept && (!Valid(id, bonus) || !staging.TryAdd(id, bonus))) accept = false;
        }
        if (accept) Commit();
    }

    // The sender can report only their own scene. Reject unknown IDs, NaN,
    // and effects outside the installed banner rules for this difficulty.
    private static bool Valid(int id, BannerBonus bonus)
    {
        if (id <= 0 || id >= Main.SceneMetrics.NPCBannerBuff.Length) return false;
        int item = Item.BannerToItem(id);
        if (item <= 0 || item >= ItemID.Sets.BannerStrength.Length) return false;
        var effect = ItemID.Sets.BannerStrength[item];
        if (!effect.Enabled) return false;
        float dealt = Main.expertMode ? effect.ExpertDamageDealt : effect.NormalDamageDealt;
        float received = Main.expertMode ? effect.ExpertDamageReceived : effect.NormalDamageReceived;
        if (bonus == new BannerBonus(dealt, received)) return true;
        if (!ModLoader.HasMod("VacuumBags")) return false;
        float extra = Math.Clamp(dealt - 1f, 0f, Main.expertMode ? 1f : .5f) * (Main.expertMode ? 2f : 1f);
        float reduction = Math.Clamp(1f - received, 0f, Main.expertMode ? .5f : .25f) * (Main.expertMode ? .2f : .6f);
        return bonus.Dealt >= dealt && bonus.Dealt <= dealt + extra &&
            bonus.Received <= received && bonus.Received >= Math.Max(0f, received - reduction);
    }
}

public sealed class CombatBannerShot : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private string? owner;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        owner = source is EntitySource_Parent parent ? parent.Entity switch
        {
            NPC { ModNPC: CombatSentinel robot } => robot.FollowName,
            Projectile previous when previous.TryGetGlobalProjectile<CombatBannerShot>(out var shot) => shot.owner,
            _ => null
        } : null;
    }

    public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (owner == null || Main.netMode == NetmodeID.MultiplayerClient) return;
        // Projectile.Damage already invokes ApplyBannerOffenseBuff on normal local shots.
        if (Main.netMode == NetmodeID.SinglePlayer && !projectile.npcProj && !projectile.trap) return;
        int id = Item.NPCtoBanner(target.BannerID());
        if (id <= 0) return;
        if (Main.netMode == NetmodeID.SinglePlayer)
            modifiers.TargetDamageMultiplier *= BannerBonus.Local(Main.LocalPlayer, id).Dealt;
        else
            foreach (Player player in Main.ActivePlayers)
                if (player.name == owner)
                {
                    modifiers.TargetDamageMultiplier *= BannerBonus.For(player, owner, id).Dealt;
                    break;
                }
    }
}
