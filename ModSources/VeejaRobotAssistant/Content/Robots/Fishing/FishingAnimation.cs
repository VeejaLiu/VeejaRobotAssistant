using Microsoft.Xna.Framework;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

// Wrist positions on the 40 x 36 logical canvas. The atlas authoring tool
// reads this same table so held rods follow the claw in both directions.
internal static class FishingAnimation
{
    internal static readonly Point[] Wrist =
    [
        // Stowed
        new(25,21), new(25,20), new(25,20), new(25,20), new(25,21), new(25,22), new(25,22), new(25,22),
        // Wind up, launch, follow through
        new(26,19), new(24,16), new(22,12), new(26,13), new(30,16), new(32,20), new(31,21), new(30,20),
        // Watch the float
        new(29,20), new(29,19), new(29,19), new(29,19), new(29,20), new(29,21), new(29,21), new(29,21),
        // Bite
        new(30,21), new(31,23), new(32,24), new(30,20),
        // Lift and crank
        new(28,17), new(26,14), new(25,13), new(25,14), new(26,15), new(26,16), new(27,17), new(26,19)
    ];

    internal static int Frame(int ticks, int cast, int reel)
    {
        if (reel >= 0) return reel < 12 ? 24 + reel / 3 : 28 + System.Math.Min(7, (reel - 12) / 5);
        if (cast <= 0) return ticks / 9 % 8;
        return cast <= 32 ? 8 + (cast - 1) / 4 : 16 + (cast - 33) / 8 % 8;
    }
}
