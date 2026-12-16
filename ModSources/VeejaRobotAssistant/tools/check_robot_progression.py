"""Run shared payment, capacity, persistence and movement code against small Terraria stand-ins."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess

root = Path(__file__).resolve().parents[1]
shared = root / "Content/Robots/Shared"
project = """<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
<ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>"""
test = """
using Terraria;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.Robots.Shared;
using VeejaRobotAssistant.Content.Robots.Mining;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Common.Upgrades;

void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
}

for (int level = 1; level <= 2; level++)
{
    int first = level * 2 - 1, second = first + 1;
    int cost = 8;
    Player p = new();
    p.inventory[0] = new() { type = first, stack = 4 };
    p.inventory[1] = new() { type = second, stack = cost - 5 };
    p.inventory[2] = new() { type = first, stack = 20, favorited = true };
    p.inventory[50] = new() { type = first, stack = 20 };
    Check(!UpgradeBars.TrySpend(p, level) && p.inventory[0].stack == 4 &&
        UpgradeBars.Available(p, level) == cost - 1, "partial payment");
    Check(!UpgradeBars.TrySpend(level, [p.inventory[0], p.inventory[1], p.inventory[0]]), "duplicate stack");
    p.inventory[1].stack += 3;
    Terraria.Main.netMode = 1;
    Check(!UpgradeBars.TrySpend(p, level), "client payment");
    Terraria.Main.netMode = 2;
    Check(UpgradeBars.TrySpend(p, level) && p.inventory[0].IsAir && p.inventory[1].stack == 2 &&
        p.inventory[2].stack == 20 && p.inventory[50].stack == 20, "mixed metals or favorites");
    Item chest = new() { type = second, stack = 14 };
    Check(!UpgradeBars.TrySpend(level, [chest], fleet: true) && chest.stack == 14, "fleet shortage");
    Check(UpgradeBars.TrySpend(level, [chest, p.inventory[1]], fleet: true) &&
        chest.IsAir && p.inventory[1].stack == 1, "fleet price");
}
Check(UpgradeBars.MaxLevel == 3 && !UpgradeBars.TrySpend(3,
    [new Item { type = 5, stack = 50 }], fleet: true), "legacy only");
Check(Network.Synced == 4, "payment sync");
Check(MiningTiming.BreakTicks(12, 40) == 36 && MiningTiming.BreakTicks(6, 40) == 18 &&
    MiningTiming.BreakTicks(8, 50) == 16 && MiningTiming.BreakTicks(5, 110) == 5 &&
    MiningTiming.BreakTicks(5, 0) == int.MaxValue, "pick speed, resistance or blocked tile");
List<Item> overflow = new();
Item[] slots = RobotCargo.Load(new(), overflow, "extra");
Check(slots.Length == 20, "legacy empty");
slots[0].stack = 7;
for (int level = 1; level <= 4; level++)
{
    slots = RobotCargo.Resize(slots, RobotCargo.Capacity(level));
    TagCompound tag = new();
    RobotCargo.Save(tag, slots, overflow, "extra");
    slots = RobotCargo.Load(tag, overflow, "extra");
    Check(slots.Length == level * 20 && slots[0].stack == 7 && RobotCargo.Used(slots) == 1, "cargo");
    Check(RobotMovement.Speed(2, level) == level + 1, "speed");
}
slots = RobotCargo.Resize(slots, 81);
slots[80].stack = 9;
TagCompound legacy = new();
RobotCargo.Save(legacy, slots, [new Item { stack = 11 }], "extra");
slots = RobotCargo.Load(legacy, overflow, "extra");
Check(slots.Length == 80 && overflow.Select(i => i.stack).SequenceEqual(new[] { 9, 11 }), "overflow");
for (int size = 0; size <= 255; size++)
{
    using var reader = new BinaryReader(new MemoryStream([(byte)size]));
    bool valid = size is 20 or 40 or 60 or 80;
    try { Check(RobotCargo.ReadSize(reader) == size && valid, "invalid size accepted"); }
    catch (InvalidDataException) { Check(!valid, "valid size rejected"); }
}
foreach (int duration in new[] { 60 * 60, 30 * 60, 15 * 60 })
for (int level = 0; level <= 2; level++)
{
    int work = duration, elapsed = 0;
    while (work > 0)
    {
        int eta = ChipRules.RepairTime(work, level);
        work = ChipRules.AdvanceRepair(work, level);
        Check(ChipRules.RepairTime(work, level) == eta - 1, "repair progress");
        elapsed++;
    }
    Check(elapsed == duration * (4 - level) / 4, "repair duration");
    Check(ChipRules.Recovery(1.5f, level, false) == 1.5f + .75f * level, "idle repair");
    Check(ChipRules.Recovery(1.5f, level, true) == (level == 2 ? .5f : 0), "combat repair");
}
Console.WriteLine("PASS chip recovery and repair times for all tiers");
Console.WriteLine("PASS robot payments, cargo, save compatibility, network sizes and speed");

namespace Terraria
{
    public class Item
    {
        public int type, stack;
        public bool favorited;
        public bool IsAir => stack == 0;
        public void TurnToAir() => type = stack = 0;
    }
    public class Player { public Item[] inventory = Enumerable.Range(0, 58).Select(_ => new Item()).ToArray(); }
    public static class Main { public static int netMode = 2; }
}
namespace Terraria.ID
{
    public static class ItemID { public const int IronBar=1, LeadBar=2, GoldBar=3, PlatinumBar=4, HellstoneBar=5; }
    public static class NetmodeID { public const int MultiplayerClient=1, Server=2; }
}
namespace Terraria.ModLoader.IO
{
    public class TagCompound : Dictionary<string, object>
    {
        public List<T> GetList<T>(string key) => TryGetValue(key, out var value) ? (List<T>)value : new();
    }
    public static class ItemIO
    {
        public static TagCompound Save(Item item) => new() { ["stack"] = item.stack };
        public static Item Load(TagCompound tag) => new() { stack = (int)tag["stack"] };
    }
}
public static class Network
{
    public static int Synced;
    public static void SyncSlot(Player p, int slot) => Synced++;
}
"""
with TemporaryDirectory() as directory:
    temp = Path(directory)
    (temp / "Progression.csproj").write_text(project)
    (temp / "Program.cs").write_text(test)
    for path in (root / "Common/Upgrades/UpgradeBars.cs", shared / "RobotCargo.cs", shared / "RobotMovement.cs",
                 shared.parent / "Mining/Station/MiningTiming.cs", shared.parent / "Combat/Equipment/ChipRules.cs"):
        (temp / path.name).write_bytes(path.read_bytes())
    subprocess.run(["dotnet", "run"], cwd=temp, check=True)
