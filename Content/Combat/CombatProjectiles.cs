using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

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

    public override void AI()
    {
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
