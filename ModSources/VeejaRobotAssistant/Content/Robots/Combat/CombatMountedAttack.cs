using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel
{
    private readonly CombatMountedAttack?[] mounted = new CombatMountedAttack?[2];

    internal bool MountedAttack(int hand) => mounted[hand] is { } attack &&
        attack.Projectile.active && attack.Projectile.ModProjectile == attack;

    internal void Attach(int hand, CombatMountedAttack attack) => mounted[hand] = attack;
    internal Vector2 Grip(int hand) => Mount(hand, mountSides[hand]);

    internal bool LaunchMounted(int hand, WeaponKind kind, Player player, NPC enemy, Vector2 origin,
        Vector2 velocity, int damage, float knockback, int armor, int crit)
    {
        if (MountedAttack(hand)) return false;
        Item weapon = Kit.Items[hand];
        bool blade = kind == WeaponKind.Blade;
        if (blade && Vector2.Distance(origin, enemy.Hitbox.ClosestPointInRect(origin)) > CombatBlade.Reach(weapon))
            return false;
        int type = blade ? ModContent.ProjectileType<CombatBlade>() : ModContent.ProjectileType<CombatReturnDisc>();
        int slot = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity, type, damage, knockback,
            Main.dedServ ? Main.myPlayer : player.whoAmI, NPC.whoAmI, hand + 1, weapon.type);
        if ((uint)slot >= Main.maxProjectiles || Main.projectile[slot].ModProjectile is not CombatMountedAttack attack)
            return false;
        if (!MountedAttack(hand)) attack.Bind(this, hand);
        attack.Projectile.ArmorPenetration = armor;
        attack.Projectile.CritChance = crit;
        return true;
    }
}

// The equipped item never leaves its slot. Bind to the actual NPC instance, not its player owner.
public abstract class CombatMountedAttack : ModProjectile
{
    public override string Texture => $"{Mod.Name}/Content/Robots/Combat/CombatReturnDisc";
    private CombatSentinel? robot;
    protected int Hand => (int)Math.Abs(Projectile.ai[1]) - 1;
    protected int WeaponType => (int)Projectile.ai[2];

    internal void Bind(CombatSentinel sentinel, int hand)
    {
        robot = sentinel;
        sentinel.Attach(hand, this);
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 180;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.noDropItem = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (source is EntitySource_Parent { Entity: NPC { ModNPC: CombatSentinel sentinel } } &&
            (uint)Hand < 2 && sentinel.NPC.whoAmI == Projectile.ai[0])
            Bind(sentinel, Hand);
    }

    public override bool CanHitPvp(Player target) => false;
    public override bool? CanDamage() => robot == null ? false : null;

    public sealed override void AI()
    {
        int id = (int)Projectile.ai[0];
        if ((uint)id >= Main.maxNPCs || (uint)Hand >= 2 || !Main.npc[id].active ||
            Main.npc[id].ModNPC is not CombatSentinel owner || owner.Kit.Disabled ||
            owner.Kit.Items[Hand].type != WeaponType || WeaponType <= 0 || WeaponType >= ItemID.Count ||
            (robot != owner && (robot != null || Main.netMode != NetmodeID.MultiplayerClient)))
        {
            Projectile.Kill();
            return;
        }
        if (robot == null) Bind(owner, Hand);
        Advance(owner.Grip(Hand), owner.Kit.Items[Hand]);
    }

    protected abstract void Advance(Vector2 grip, Item item);

    public override bool PreDraw(ref Color lightColor)
    {
        if (robot == null) return false;
        Main.GetItemDrawFrame(WeaponType, out Texture2D sprite, out Rectangle frame);
        bool blade = this is CombatBlade;
        Main.EntitySpriteDraw(sprite, Projectile.Center - Main.screenPosition, frame, lightColor,
            Projectile.rotation, blade ? new Vector2(0, frame.Height) : frame.Size() / 2,
            blade ? CombatBlade.Scale(robot.Kit.Items[Hand]) : 1f, SpriteEffects.None);
        return false;
    }
}

public sealed class CombatReturnDisc : CombatMountedAttack
{
    private float distance;
    private void Recall()
    {
        if (Projectile.ai[1] < 0) return;
        Projectile.ai[1] *= -1;
        Projectile.tileCollide = false;
        Projectile.netUpdate = true;
    }

    public override bool OnTileCollide(Vector2 oldVelocity) { Recall(); return false; }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Recall();

    protected override void Advance(Vector2 grip, Item item)
    {
        Projectile.rotation += .38f;
        distance += Projectile.velocity.Length();
        if (distance >= 420 || Projectile.timeLeft <= 125) Recall();
        if (Projectile.ai[1] > 0) return;
        Projectile.tileCollide = false;
        Vector2 delta = grip - Projectile.Center;
        if (delta.LengthSquared() < 22 * 22) { Projectile.Kill(); return; }
        Vector2 desired = delta.SafeNormalize(Vector2.Zero) * Math.Clamp(item.shootSpeed * 1.6f, 14f, 26f);
        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, .28f);
    }
}

public sealed class CombatBlade : CombatMountedAttack
{
    private Vector2 tip;
    private int age;
    internal static float Reach(Item item) => Math.Clamp(new Vector2(item.width, item.height).Length() * item.scale, 38, 72);
    internal static float Scale(Item item) => Reach(item) / Math.Max(1, new Vector2(item.width, item.height).Length());

    public override bool ShouldUpdatePosition() => false;
    protected override void Advance(Vector2 grip, Item item)
    {
        Projectile.tileCollide = false;
        int duration = Math.Clamp(item.useAnimation, 10, 24);
        if (++age > duration) { Projectile.Kill(); return; }
        float angle = Projectile.velocity.ToRotation() + (Projectile.velocity.X >= 0 ? 1 : -1) *
            MathHelper.SmoothStep(-1.2f, 1.2f, age / (float)duration);
        Projectile.Center = grip;
        Projectile.rotation = angle + MathHelper.PiOver4;
        tip = grip + angle.ToRotationVector2() * Reach(item);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float point = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Projectile.Center, tip, 12, ref point) &&
            Collision.CanHitLine(Projectile.Center, 1, 1, targetHitbox.Center.ToVector2(), 1, 1);
    }
}
