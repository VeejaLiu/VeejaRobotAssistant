using Microsoft.Xna.Framework;

namespace VeejaRobotAssistant.Content.Robots.Shared;

// A snapshot for management surfaces. Each job controller owns its actual state.
public interface IRobotStatus
{
    RobotReport Report { get; }
}

public enum RobotState { Idle, Working, Moving, Returning, Waiting, Paused, Blocked, Repairing }

public readonly record struct RobotReport(RobotState State, string Detail)
{
    public Color Tint => State switch
    {
        RobotState.Blocked or RobotState.Repairing => Color.Salmon,
        RobotState.Paused or RobotState.Idle => Color.Silver,
        RobotState.Working => Color.LightGreen,
        _ => Color.Gold
    };
}
