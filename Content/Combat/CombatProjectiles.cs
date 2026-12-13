using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Combat;

public class CombatSpark : ModProjectile
{
    public override string Texture => $"{Mod.Name}/Content/Combat/CombatSpark";
    public override void SetDefaults()
    {
        Projectile.width = 8;
        Projectile.height = 8;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.tileCollide = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 26;
        Projectile.DamageType = DamageClass.Default;
    }

    // Only the built-in pulse uses substeps. Ordinary sparks keep their original sprite and speed.
    private CombatSentinel? emitter;
    private Vector2 start;

    internal void InitializePulse(CombatSentinel robot)
    {
        emitter = robot;
        start = Projectile.Center;
        // Resolve the full trace in one game tick with ordinary tile and NPC collisions.
        Projectile.timeLeft = 46;
        Projectile.extraUpdates = Projectile.timeLeft - 1;
    }

    public override bool PreDraw(ref Color lightColor) => emitter is null;

    public override void OnKill(int timeLeft)
    {
        if (emitter is null) return;
        emitter.ShowPulse(start, Projectile.Center);
        if (timeLeft <= 0) return;
        for (int i = 0; i < 6; i++)
        {
            Vector2 drift = (MathHelper.TwoPi * i / 6f).ToRotationVector2() * (i % 2 == 0 ? 1.6f : .95f);
            Dust spark = Dust.NewDustPerfect(Projectile.Center, DustID.Electric, drift, 50, default, .75f);
            spark.noGravity = true;
        }
    }

    public override void AI()
    {
        if (emitter is not null) return;
        Projectile.rotation = Projectile.velocity.ToRotation();
        Lighting.AddLight(Projectile.Center, new Vector3(.16f, .39f, .31f));
    }

    public override bool CanHitPvp(Player target) => false;
}

public sealed class CombatPhaseBolt : CombatSpark
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.tileCollide = false;
        Projectile.timeLeft = 18;
    }
}

public sealed class CombatReturnDisc : CombatSpark
{
    private int robot = -1;
    private int ticks;
    public override string Texture => $"{Mod.Name}/Content/Combat/CombatReturnDisc";

    internal void Initialize(int index) => robot = index;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = 70;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 70;
    }

    public override void AI()
    {
        if (robot < 0 || !Main.npc[robot].active || Main.npc[robot].ModNPC is not CombatSentinel)
        {
            Projectile.Kill();
            return;
        }
        Projectile.rotation += .33f;
        if (++ticks < 20)
            return;
        Vector2 home = Main.npc[robot].Center - Projectile.Center;
        if (home.LengthSquared() < 18 * 18)
        {
            Projectile.Kill();
            return;
        }
        Projectile.velocity = home.SafeNormalize(Vector2.UnitX) * 14f;
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        // A blocked return despawns the projectile, not the equipment.
        if (ticks >= 20)
            return true;
        ticks = 20;
        return false;
    }
}
