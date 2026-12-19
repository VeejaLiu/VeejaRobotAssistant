using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel
{
    internal void CheckBanners(Player player, NPC target)
    {
        static void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("banner " + label);
        }
        Player original = player;
        player = Main.player[player.whoAmI] = new Player { whoAmI = player.whoAmI, active = true };
        int id = Item.NPCtoBanner(target.BannerID());
        int mode = Main.netMode, local = Main.myPlayer, durability = Kit.Durability;
        string follow = FollowName;
        int oldCooldown = hurtCooldown;
        bool[] flags = Main.SceneMetrics.NPCBannerBuff;
        Dictionary<int,int>? mastery = null;
        try
        {
            Main.myPlayer = player.whoAmI;
            FollowName = player.name = "banner-test";
            Check(id > 0 && id < flags.Length, $"slime id={id} length={flags.Length}");
            flags[id] = false;
            Check(BannerBonus.Local(player, id) == BannerBonus.None, "inactive");
            flags[id] = true;
            var one = BannerBonus.Local(player, id);
            Check(one.Dealt > 1 && one.Received < 1 && one.Received > 0, $"vanilla {one}");
            if (ModLoader.TryGetMod("VacuumBags", out Mod bag))
            {
                mastery = (Dictionary<int,int>)bag.Code.GetType("VacuumBags.Items.BannerMastery")!
                    .GetField("Active", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
                mastery[id] = 10;
            }
            var bonus = BannerBonus.Local(player, id);
            if (mastery != null) Check(bonus.Dealt > one.Dealt && bonus.Received < one.Received, "mastery");
            Console.WriteLine($"checked banner {id}: {one} -> {bonus}");
            Kit.Durability = 500;
            Hurt(player, 100, 0, id);
            Check(Kit.Durability == 500 - (int)(100 * bonus.Received), "contact reduction");
            Hurt(player, 45, 0);
            Check(Kit.Durability == 455 - (int)(100 * bonus.Received), "environment unchanged");

            var shot = new Projectile();
            shot.SetDefaults(ProjectileID.WoodenArrowFriendly);
            var tag = shot.GetGlobalProjectile<CombatBannerShot>();
            tag.OnSpawn(shot, NPC.GetSource_FromAI());
            NPC.HitModifiers hit = new();
            player.ApplyBannerOffenseBuff(target, ref hit);
            tag.ModifyHitNPC(shot, target, ref hit);
            Check(hit.TargetDamageMultiplier.Value == bonus.Dealt, "local single application");

            Main.netMode = NetmodeID.Server;
            var state = player.GetModPlayer<CombatBannerPlayer>();
            state.UpdateDead();
            using var buffer = new MemoryStream();
            var writer = new BinaryWriter(buffer);
            writer.Write((ushort)1);
            writer.Write(id);
            writer.Write(bonus.Dealt);
            writer.Write(bonus.Received);
            writer.Write(1234); // Remaining space in the shared tML message buffer.
            buffer.Position = 0;
            state.Receive(new BinaryReader(buffer));
            Check(buffer.Position == 14, "read exactly one message");
            Check(BannerBonus.For(player, "someone else", id) == BannerBonus.None, "no borrowed effects");
            Check(BannerBonus.For(player, FollowName, id) == bonus, "sync");
            hit = new();
            tag.ModifyHitNPC(shot, target, ref hit);
            Check(hit.TargetDamageMultiplier.Value == bonus.Dealt, "server single application");
            state.UpdateDead();
            Check(state.Lookup(id) == BannerBonus.None, "death clears bonuses");
            buffer.Position = 6;
            writer.Write(float.NaN);
            buffer.Position = 0;
            state.Receive(new BinaryReader(buffer));
            Check(state.Lookup(id) == BannerBonus.None, "invalid multiplier rejected");
            Check(BannerBonus.For(player, FollowName, 0) == BannerBonus.None, "unattributed hazard");
            Console.WriteLine("checked combat banner ownership and damage");
        }
        finally
        {
            mastery?.Remove(id);
            if (id > 0 && id < flags.Length) flags[id] = false;
            Main.netMode = mode;
            Main.myPlayer = local;
            Main.player[player.whoAmI] = original;
            FollowName = follow;
            Kit.Durability = durability;
            hurtCooldown = oldCooldown;
        }
    }
}
