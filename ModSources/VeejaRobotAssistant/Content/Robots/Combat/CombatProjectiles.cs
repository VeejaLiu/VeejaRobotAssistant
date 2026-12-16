using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed class CombatSpark : ModProjectile
{
    public override string Texture => $"{Mod.Name}/Content/Robots/Combat/CombatSpark";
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
