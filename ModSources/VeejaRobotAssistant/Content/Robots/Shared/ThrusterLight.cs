using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Content.Robots.Shared;

// One world light per flying chassis, including those with paired nozzles.
internal sealed class ThrusterLight
{
    internal static readonly Vector3 Amber = new(1f, .67f, .32f);
    internal static readonly Vector3 Mint = new(.42f, 1f, .65f);
    internal static readonly Vector3 Ice = new(.4f, .78f, 1f);
    private float thrust;

    internal void Emit(NPC npc, Vector2 nozzle, Vector3 color)
    {
        if (Main.dedServ) return;
        // Ease between a small hover flame and torch brightness at cruising speed.
        float speed = Math.Min(1f, npc.velocity.Length() / 1.25f);
        thrust = MathHelper.Lerp(thrust, speed, .15f);
        float phase = (Main.GameUpdateCount % 120) * (MathHelper.TwoPi / 120f) + npc.whoAmI;
        float intensity = .63f + .37f * thrust + .025f * MathF.Sin(phase * 5f);
        Lighting.AddLight(nozzle, color * intensity);
    }
}
