using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace VeejaRobotAssistant.Common;

internal static class RobotTooltip
{
    internal static string Text(string key, params object[] args) =>
        Language.GetTextValue("Mods.VeejaRobotAssistant.UI." + key, args);

    internal static void AddItems(Mod mod, List<TooltipLine> lines, string section,
        IEnumerable<Item> items, bool equipment = false)
    {
        var groups = items.Where(item => !item.IsAir)
            .GroupBy(item => (item.type, item.prefix, item.Name));
        List<string> row = new();
        int index = 0;
        void Flush()
        {
            if (row.Count == 0)
                return;
            lines.Add(new TooltipLine(mod, section + index++, "   " + string.Join("  ·  ", row)));
            row.Clear();
        }

        foreach (var group in groups)
        {
            if (!equipment && !ItemSlot.ShiftInUse)
            {
                lines.Add(new TooltipLine(mod, "ShowContents", Text("ShowContents")));
                return;
            }
            long count = group.Sum(item => (long)item.stack);
            string name = group.First().AffixName();
            string entry = count > 1 ? $"{name} ×{count}" : name;
            if (row.Count >= 3 || row.Sum(s => s.Length) + entry.Length > 40)
                Flush();
            row.Add(entry);
        }
        Flush();
    }
}
