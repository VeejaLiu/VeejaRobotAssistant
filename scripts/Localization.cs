using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class Localization
{
    private static readonly string[] Runtime = ["en-US","zh-Hans","de-DE","es-ES","fr-FR","it-IT","pl-PL","pt-BR","ru-RU"];
    private static readonly string[] Pending = ["ja-JP","ko-KR","zh-Hant"];
    // Reviewed spellings that legitimately match English.
    private static readonly HashSet<string> Shared = [
        "NPCHappinessDisplay fr-FR HappinessDetails.Potential",
        "VeejaRobotAssistant de-DE UI.TabStatus",
        "VeejaRobotAssistant es-ES Combat.Chips",
        "VeejaRobotAssistant pt-BR Combat.Chips",
        "VeejaRobotAssistant fr-FR Mining.SupplyTorches",
        "VeejaRobotAssistant fr-FR Mining.RouteSection",
        "VeejaRobotAssistant fr-FR Combat.ModeLabel",
        "VeejaRobotAssistant fr-FR Combat.Mode",
        "AutoFishingByVeeja fr-FR Configs.AnglingConfig.Headers.Messages"
    ];

    public static void Check(DirectoryInfo[] projects, string dll)
    {
        var type = Assembly.LoadFrom(Path.GetFullPath(dll)).GetType("Hjson.HjsonValue", true)!;
        var load = type.GetMethod("Load", new[] { typeof(string) })
            ?? throw new MissingMethodException("HjsonValue.Load(string)");
        var issues = new List<string>();
        foreach (var project in projects)
        {
            string id = project.Name;
            string PathFor(string lang) => Path.Combine(project.FullName,
                Runtime.Contains(lang) ? "Localization" : "docs/localization", $"{lang}_Mods.{id}.hjson");
            var english = Read(load, PathFor("en-US"));
            if (english.Count == 0) throw new InvalidDataException($"No English strings for {id}");
            int before = issues.Count;
            foreach (string lang in Runtime.Skip(1).Concat(Pending))
            {
                string path = PathFor(lang);
                if (!File.Exists(path)) { issues.Add($"Missing {path}"); continue; }
                var strings = Read(load, path);
                foreach (var (key, text) in english)
                {
                    string label = $"{id} {lang} {key}";
                    if (!strings.TryGetValue(key, out var value)) issues.Add($"Missing {label}");
                    else if (text.Trim().Length > 0 && value.Trim().Length == 0) issues.Add($"Empty {label}");
                    else if (!Markers(text).SequenceEqual(Markers(value))) issues.Add($"Marker mismatch {label}");
                    else if (text == value && Regex.IsMatch(text, "[a-zA-Z]{3}") && !Shared.Contains(label) &&
                             !(key.StartsWith("Configs.") && key.EndsWith(".DisplayName") && text.EndsWith(" by Veeja")))
                        issues.Add($"Review unchanged English {label}");
                }
                foreach (string key in strings.Keys.Except(english.Keys)) issues.Add($"Extra {id} {lang} {key}");
            }
            if (before == issues.Count)
                Console.WriteLine($"PASS {id} · {english.Count} keys · {Runtime.Length} runtime + {Pending.Length} pending");
        }
        if (issues.Count > 0)
            throw new InvalidDataException($"{issues.Count} localization issues\n" + string.Join("\n", issues.Take(25)));
    }

    private static IEnumerable<string> Markers(string text) =>
        Regex.Matches(text, @"\{[^{}]*\}|[{}]|\[(?:i(?:/[^:\]]+)?|a|g):[^\]]+\]|\[c/[0-9a-fA-F]{6}:")
             .Select(m => m.Value).Order(StringComparer.Ordinal);

    private static Dictionary<string, string> Read(MethodInfo load, string path)
    {
        var result = new Dictionary<string, string>();
        void Flatten(JsonElement obj, string prefix)
        {
            foreach (var entry in obj.EnumerateObject())
            {
                string key = prefix + entry.Name;
                if (entry.Value.ValueKind == JsonValueKind.Object) Flatten(entry.Value, key + ".");
                else if (entry.Value.ValueKind != JsonValueKind.String || !result.TryAdd(key, entry.Value.GetString()!))
                    throw new InvalidDataException($"Duplicate or non-string key {key} in {path}");
            }
        }
        using var document = JsonDocument.Parse(load.Invoke(null, [path])!.ToString()!);
        Flatten(document.RootElement, "");
        return result;
    }
}
