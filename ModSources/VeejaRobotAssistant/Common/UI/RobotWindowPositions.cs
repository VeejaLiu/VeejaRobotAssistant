using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Common.UI;

// Fractions of the space left after subtracting the panel, local to this client.
internal sealed class RobotWindowPositions(string file, Action<Exception> warn)
{
    internal static readonly RobotWindowPositions Local = new(
        Path.Combine(Main.SavePath, "ModConfigs", "VeejaRobotAssistant.Windows.json"),
        error => ModContent.GetInstance<VeejaRobotAssistant>().Logger.Warn("Robot window positions", error));

    private Dictionary<string, float[]>? positions;

    internal Vector2? Read(string key)
    {
        if (positions == null)
        {
            positions = new();
            try
            {
                if (File.Exists(file))
                    positions = JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(file)) ?? new();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                warn(ex);
            }
        }
        if (positions.TryGetValue(key, out var pair) && pair is [>= 0 and <= 1, >= 0 and <= 1])
            return new Vector2(pair[0], pair[1]);
        return null;
    }

    internal void Save(string key, Vector2 value)
    {
        if (Read(key) == value) return;
        positions![key] = [value.X, value.Y];
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(positions));
            File.Move(file + ".tmp", file, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            warn(ex);
        }
    }

    internal static float Fraction(float offset, float free) =>
        free <= 16f ? 0f : Math.Clamp((offset - 8f) / (free - 16f), 0f, 1f);

    internal static float Offset(float fraction, float free) =>
        8f + fraction * Math.Max(0f, free - 16f);
}
