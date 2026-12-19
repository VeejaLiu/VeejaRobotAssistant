using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
using VeejaRobotAssistant.Common.UI;
using static VeejaRobotAssistant.Content.Robots.Mining.MiningStation;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Mining;

[Autoload(Side = ModSide.Client)]
public sealed partial class MiningUI : ModSystem
{
    private UserInterface? ui;
    private bool clearChat;
    private MiningTerminal? recallRequest;

    // GUIChatDrawInner still uses talkNPC after invoking the chat button.
    internal void RequestRecall(MiningTerminal terminal) => recallRequest = terminal;

    private void FinishRecall()
    {
        if (recallRequest is not MiningTerminal terminal) return;
        recallRequest = null;
        Player player = Main.LocalPlayer;
        int index = player.talkNPC;
        if (Main.netMode != NetmodeID.SinglePlayer || !player.active || player.dead ||
            (uint)index >= Main.maxNPCs || !Main.npc[index].active ||
            !ReferenceEquals(Main.npc[index].ModNPC, terminal) || terminal.Unit is not Miner miner) return;
        if (!Current.Recall(player, miner)) return;
        player.SetTalkNPC(-1);
        Main.npcChatCornerItem = 0;
        Main.npcChatText = string.Empty;
        terminal.NPC.active = false;
    }
    internal void Open(Miner? selected = null)
    {
        if (!Current.Installed || Main.netMode != NetmodeID.SinglePlayer) return;
        if (selected == null ? !Current.CheckRoom(true) : !Current.Fleet.Contains(selected)) return;
        ui ??= new UserInterface();
        ui.SetState(new MinePanel(Close, selected));
        clearChat = true;
    }

    internal bool HandleShiftDeposit(Item item)
    {
        if (ui?.CurrentState is not MinePanel { UsesInventory: true } panel || !Main.playerInventory ||
            Main.LocalPlayer.chest != -1 || !Current.Connected) return false;
        if (panel.InUpgrades)
        {
            int slot = Array.FindIndex(Main.LocalPlayer.inventory, i => ReferenceEquals(i, item));
            if (slot >= 0 && Current.Pickaxe.IsAir && !item.IsAir)
                Current.ExchangePickaxe(ref Main.LocalPlayer.inventory[slot]);
        }
        else panel.Supplies.Deposit(item);
        return true; // Never let a rejected transfer fall through to quick trash.
    }
    private void Close()
    {
        if (ui?.CurrentState is MinePanel panel) panel.RestoreInventory();
        ui?.SetState(null);
    }
    public override void OnWorldUnload()
    {
        recallRequest = null;
        Close();
    }

    public override void PostDrawTiles()
    {
        if (ui?.CurrentState is not MinePanel { Preview: true } panel || !Current.Connected) return;
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try { MinePreview.DrawWorld(Main.spriteBatch, Current, panel.Proposal, panel.Problem != null); }
        finally { Main.spriteBatch.End(); }
    }

    public override void UpdateUI(GameTime gameTime)
    {
        FinishRecall();
        if (ui?.CurrentState == null) return;
        if (clearChat)
        {
            Main.LocalPlayer.SetTalkNPC(-1);
            Main.npcChatText = string.Empty;
            Main.LocalPlayer.chest = -1;
            clearChat = false;
        }
        if (ui.CurrentState is MinePanel { Available: false } || Main.LocalPlayer.dead || Main.LocalPlayer.talkNPC >= 0 ||
            (ui.CurrentState is MinePanel { UsesInventory: true } && !Main.playerInventory) || Main.LocalPlayer.chest != -1 ||
            Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape)) Close();
        else ui.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (ui?.CurrentState == null) return;
        int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
        if (index >= 0)
            layers.Insert(index, new LegacyGameInterfaceLayer("Veeja Robot Assistant: Mining", () =>
            {
                ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
    }
}

internal sealed partial class MinePanel(Action close, Miner? selected) : UIState
{
    private readonly MiningStation mine = MiningStation.Current;
    internal MiningSupplyPanel Supplies { get; } = new();
    internal bool Preview { get; private set; } = Automation.Preview;
    private enum Page { Settings, Warehouse, Upgrades, Status, Cargo }
    private readonly UIElement content = new();
    private Page? page;
    private bool openedInventory;
    internal bool UsesInventory => page is Page.Warehouse or Page.Upgrades;
    internal bool InUpgrades => page == Page.Upgrades;

    internal void RestoreInventory()
    {
        if (openedInventory && Main.LocalPlayer.chest == -1 && Main.LocalPlayer.talkNPC < 0 && Main.mouseItem.IsAir)
            Main.playerInventory = false;
        openedInventory = false;
    }

    private void SelectPage(Page next)
    {
        if (next == page) return;
        RestoreInventory();
        page = next;
        content.RemoveAllChildren();
        switch (page)
        {
            case Page.Settings:
                ShowSettings();
                break;
            case Page.Warehouse:
                openedInventory = !Main.playerInventory;
                Main.playerInventory = true;
                content.Append(Supplies);
                break;
            case Page.Cargo:
                ShowCargo();
                break;
            case Page.Upgrades:
                openedInventory = !Main.playerInventory;
                Main.playerInventory = true;
                ShowUpgrades();
                break;
            case Page.Status:
                ShowStatus();
                break;
        }
        content.Recalculate();
    }

    private static RobotButton Button(UIElement parent, int x, int y, int width, Func<string> caption, Action action, int height = 30)
    {
        var b = new RobotButton(caption, action);
        b.Left.Set(x, 0);
        b.Top.Set(y, 0);
        b.Width.Set(width, 0);
        b.Height.Set(height, 0);
        parent.Append(b);
        return b;
    }

    private void NumberRow(UIElement parent, int y, string title, Func<string> detail,
        Func<int> value, Action<int> set, int min, Func<int> maximum)
    {
        void Change(int delta)
        {
            int max = maximum();
            if (max < min) return;
            int next = Math.Clamp(value() + delta, min, max);
            if (next == value()) return;
            set(next);
            if (!following && Site == mine.Selected.Site) mine.ResizeSelected(Proposal);
        }
        parent.Append(new MineLabel(22, y + 6, 112, () => Text(title), alignLeft: true));
        parent.Append(new MineLabel(140, y + 6, 164, detail, color: new Color(187, 210, 246), alignLeft: true));
        Button(parent, 312, y, 54, () => "−10", () => Change(-10), 34);
        parent.Append(new MineLabel(366, y + 6, 60, () => value().ToString(), color: Color.Gold));
        Button(parent, 426, y, 54, () => "+10", () => Change(10), 34);
        Button(parent, 488, y, 66, () => "+100", () => Change(100), 34);
    }

    private RobotButton? workButton, packButton;
    private int shownFleetSize;
    private int requestedDepth, requestedReach;
    internal Layout Proposal => new(Site, Math.Min(requestedDepth, MaxDepth(Site)), requestedReach);
    private bool IsSelected => !following && Proposal == mine.Selected;
    private bool following;
    internal bool Available => cargoOwner == null ? mine.Connected : mine.Fleet.Contains(cargoOwner);
    private int refresh;
    private ulong forceRetryUntil;
    internal Point Site { get; private set; }
    internal string? Problem { get; private set; }

    private void RefreshSite()
    {
        if (following) Site = MinePreview.Underfoot;
        Problem = mine.HasPickaxe ? mine.MouthProblem(Site) : Text("NeedPickaxe");
        refresh = 15;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (cargoOwner != null) return;
        if (--refresh <= 0 || (following && Site != MinePreview.Underfoot)) RefreshSite();
        if (shownFleetSize != mine.Fleet.Count)
        {
            shownFleetSize = mine.Fleet.Count;
            if (shownFleetSize > 0 && packButton != null && workButton != null)
            {
                packButton.Remove();
                packButton = null;
                workButton.Width.Set(576, 0);
                workButton.Recalculate();
            }
            if (page == Page.Status)
            {
                content.RemoveAllChildren();
                ShowStatus();
                content.Recalculate();
            }
        }
        if (workButton != null)
            workButton.BackgroundColor = !mine.Running && !mine.AwaitingMiner && Problem != null
                ? new Color(65, 74, 99) : new Color(35, 122, 93);
    }

    private void Propose(Point? point)
    {
        Preview = Automation.Preview;
        following = point == null;
        if (point.HasValue) Site = point.Value;
        RefreshSite();
    }

    private void SelectLayout(Layout layout)
    {
        requestedDepth = layout.Depth;
        requestedReach = layout.Reach;
        Propose(layout.Site == Point.Zero ? null : layout.Site);
    }

    private void ConfirmSite()
    {
        RefreshSite();
        if (mine.ConfirmMouth(Proposal)) SelectLayout(mine.Selected);
    }

    private void ToggleWork()
    {
        RefreshSite();
        mine.ToggleWork(Proposal);
        if (mine.Running || mine.AwaitingMiner) SelectLayout(mine.Selected);
        else RefreshSite();
    }

    private void Direction(UIElement parent, int x, int y, string symbol, int dx, int dy) =>
        Button(parent, x, y, 32, () => symbol, () => Propose(new Point(Site.X + dx, Site.Y + dy)));

    public override void OnInitialize()
    {
        if (cargoOwner != null)
        {
            Preview = false;
            var pack = new RobotWindow(438, close) { HAlign = .5f, VAlign = .5f };
            pack.RestorePosition("minerPack");
            Append(pack);
            pack.Append(new MineLabel(8, 8, 480, () => Text("TabCargo")));
            content.Top.Set(52, 0);
            content.Width.Set(576, 0);
            content.Height.Set(318, 0);
            pack.Append(content);
            SelectPage(Page.Cargo);
            pack.Append(new MineLabel(8, 378, 560, () => Text("CargoHint")));
            return;
        }
        SelectLayout(mine.Selected);
        var window = new RobotWindow(504, close)
        {
            HAlign = 1f, VAlign = .5f,
            BackgroundColor = new Color(43, 59, 102) * .96f,
            BorderColor = new Color(106, 137, 198)
        };
        float margin = Math.Clamp(Main.screenWidth / Main.UIScale - 1180f, 16f, 210f);
        window.Left.Set(-margin, 0);
        window.Top.Set(0, 0);
        window.Append(new MineLabel(0, 10, 486, () => mine.DeepestBranch > mine.Routes[0].Done
            ? Text("SideTitle", mine.Fleet.Count, mine.Routes[0].Done, mine.DeepestBranch)
            : Text("Title", mine.Fleet.Count, mine.Routes[0].Done)));
        window.RestorePosition("mining");
        Append(window);
        foreach (Page target in Enum.GetValues<Page>())
        {
            if (target == Page.Cargo) continue;
            var tab = new RobotTab(() => Text("Tab" + target), () => page == target, () => SelectPage(target));
            tab.Left.Set((int)target * 146, 0);
            tab.Top.Set(43, 0);
            tab.Width.Set(138, 0);
            tab.Height.Set(36, 0);
            window.Append(tab);
        }
        content.Top.Set(89, 0);
        content.Width.Set(576, 0);
        content.Height.Set(318, 0);
        window.Append(content);
        SelectPage(Page.Settings);
        window.Append(new MineLabel(0, 410, 576, () => page switch
        {
            Page.Upgrades => Text(Accelerated ? "TestUpgradeSource" : "UpgradeSource"),
            Page.Status => mine.StockSummary(),
            _ => string.Empty
        }, color: new Color(187, 210, 246)));
        shownFleetSize = mine.Fleet.Count;
        bool empty = shownFleetSize == 0;
        workButton = Button(window, 0, 438, empty ? 282 : 576, () => Text(mine.AwaitingMiner ? "CancelStart" :
                mine.Running ? "Pause" : mine.Fleet.Count == 0 ? "QueueStart" : "Start"),
            ToggleWork, 40);
        if (empty)
            packButton = Button(window, 294, 438, 282, () => Text("Pack"), () =>
            {
                mine.PackComputer(Main.LocalPlayer);
                if (!mine.Installed) close();
            }, 40);
    }

    private void ShowSettings()
    {
        var plan = new MineSection(0, 0, 576, 124, "PlanSection");
        content.Append(plan);
        int LimitAtSite() => MaxDepth(Site);
        NumberRow(plan, 34, "Depth", () => Text("PlanSize", LimitAtSite()),
            () => Proposal.Depth, v => requestedDepth = v, 10, LimitAtSite);
        NumberRow(plan, 78, "Reach", () => Text("TotalWidth", requestedReach * 2 + ShaftWidth),
            () => requestedReach, v => requestedReach = v, 5, () => 500);

        var shaft = new MineSection(0, 134, 576, 184, "ShaftSection");
        content.Append(shaft);
        shaft.Append(new MineLabel(126, 6, 434, () => Text(following ? "Following" : "MouthPosition", Site.X, Site.Y)));
        Button(shaft, 14, 40, 154, () => Text("FollowFeet"), () => Propose(null), 36);
        Button(shaft, 14, 86, 154, () => Text("ResetMouth"), () => Propose(mine.DefaultMouth), 36);
        Button(shaft, 178, 40, 154, () => Text(IsSelected ? "SiteConfirmed" : "ConfirmSite"),
            () => { if (!IsSelected) ConfirmSite(); }, 36);
        Button(shaft, 178, 86, 154, () => Text("SavedSite"), () => SelectLayout(mine.Selected), 36);
        Direction(shaft, 404, 44, "^", 0, -1);
        Direction(shaft, 364, 88, "<", -1, 0);
        Direction(shaft, 404, 88, "v", 0, 1);
        Direction(shaft, 444, 88, ">", 1, 0);
        shaft.Append(new MineLabel(10, 140, 556, () => Problem ??
            (mine.AwaitingMiner ? Text("WaitingDeployment") :
                mine.Mouth != Point.Zero && Site != mine.Mouth ?
                    Text(IsSelected && mine.Fleet.Count == 0 ? "SavedReplanWarning" : "ReplanWarning") :
                mine.Fleet.Count == 0 ? Text(IsSelected ? "NoRobots" : "CanConfirmSite") : string.Empty), color: Color.Gold));
    }

    private sealed class PickSlot : UIElement
    {
        internal PickSlot()
        {
            Left.Set(24, 0);
            Top.Set(34, 0);
            Width.Set(52, 0);
            Height.Set(52, 0);
        }

        protected override void DrawSelf(SpriteBatch batch)
        {
            float scale = Main.inventoryScale;
            try
            {
                Main.inventoryScale = 1f;
                if (IsMouseHovering && Main.netMode == NetmodeID.SinglePlayer)
                {
                    Main.LocalPlayer.mouseInterface = true;
                    if (Main.mouseLeft && Main.mouseLeftRelease)
                    {
                        Main.mouseLeftRelease = false;
                        if (Current.ExchangePickaxe(ref Main.mouseItem))
                            Terraria.Audio.SoundEngine.PlaySound(SoundID.Grab);
                    }
                    Item hover = Current.Pickaxe;
                    if (!hover.IsAir) ItemSlot.MouseHover(ref hover, ItemSlot.Context.BankItem);
                }
                Item shown = Current.Pickaxe;
                ItemSlot.Draw(batch, ref shown, ItemSlot.Context.BankItem, GetDimensions().Position());
            }
            finally { Main.inventoryScale = scale; }
        }
    }

    private void ShowUpgrades()
    {
        var tool = new MineSection(0, 0, 576, 100, "PickSlot", "PickHint");
        content.Append(tool);
        tool.Append(new PickSlot());
        tool.Append(new MineLabel(110, 7, 452, () => mine.ToolSummary, "PickHint", Color.Gold));
        tool.Append(new MineLabel(92, 47, 470, () => Text("PickHint")));
        foreach (var part in Enum.GetValues<Part>())
        {
            string hint = part + "UpgradeHint";
            var panel = new MineSection(0, (int)part * 109, 576, 100, part + "Section", hint);
            content.Append(panel);
            int level = mine.Level(part);
            bool max = level >= MaxLevel;
            string caption = Text("PartLevel" + level);
            if (!max) caption += " → " + Text("PartLevel" + (level + 1));
            panel.Append(new MineLabel(110, 5, 454, () => caption, hint));
            string benefit = UpgradeBenefit(part, level);
            panel.Append(new MineLabel(8, 30, 560, () => benefit, hint, new Color(161, 237, 198)));
            if (max)
            {
                panel.Append(new MineLabel(10, 63, 556, () => Text("MaxPart"), color: Color.Gold));
                continue;
            }
            panel.Append(new MineLabel(6, 63, 248, () => Text("BarsAvailable", mine.AvailableBars(level), UpgradeCost(level))));
            Button(panel, 262, 56, 304, () => UpgradeLabel(level), () =>
            {
                if (!mine.Upgrade(part)) return;
                content.RemoveAllChildren();
                ShowUpgrades();
                content.Recalculate();
            }, 36).BackgroundColor = new Color(54, 93, 147);
        }
    }

    private int fleetPage;

    private void ChangeFleetPage(int pageIndex)
    {
        fleetPage = pageIndex;
        content.RemoveAllChildren();
        ShowStatus();
        content.Recalculate();
    }

    private void ShowStatus()
    {
        var fleet = new MineSection(0, 0, 576, 232, "FleetSection");
        content.Append(fleet);
        const int pageSize = 8;
        int pages = Math.Max(1, (mine.Fleet.Count + pageSize - 1) / pageSize);
        fleetPage = Math.Clamp(fleetPage, 0, pages - 1);
        fleet.Append(new MineLabel(112, 6, pages > 1 ? 316 : 454, () => mine.Fleet.Count == 0
            ? Text(mine.AwaitingMiner ? "WaitingDeployment" : "NoRobots") : Guidance()));
        if (pages > 1)
        {
            Button(fleet, 434, 0, 36, () => "<", () => ChangeFleetPage((fleetPage + pages - 1) % pages), 28);
            fleet.Append(new MineLabel(470, 4, 60, () => $"{fleetPage + 1}/{pages}"));
            Button(fleet, 530, 0, 36, () => ">", () => ChangeFleetPage((fleetPage + 1) % pages), 28);
        }
        int first = fleetPage * pageSize;
        int rows = Math.Min(pageSize, mine.Fleet.Count - first);
        int spacing = Math.Min(48, 192 / Math.Max(1, rows));
        for (int i = 0; i < rows; i++)
        {
            int index = first + i;
            fleet.Append(new MineLabel(10, 32 + i * spacing + (spacing - 24) / 2, 556, () => Status(index),
                color: i % 2 == 0 ? Color.White : new Color(181, 214, 255)));
        }
        var routes = new MineSection(0, 240, 576, 78, "RouteSection");
        content.Append(routes);
        routes.Append(new MineLabel(10, 44, 556, BlockedRoute, color: Color.Gold));
        Button(routes, 284, 6, 280, () => Text(Main.GameUpdateCount < forceRetryUntil ? "ForceRetry" : "Retry",
            mine.WorkRecords.Count(r => r.Obstacle != null)), () =>
        {
            int skipped = mine.RetryObstacles(Main.GameUpdateCount < forceRetryUntil);
            forceRetryUntil = skipped > 0 ? Main.GameUpdateCount + 240 : 0;
            if (skipped > 0) Main.NewText(Text("Skipped", skipped));
        });

    }

    private string Guidance()
    {
        if (mine.Running && mine.Fleet.Any(m => m.Status == "DepotFull")) return Text("DepotFull");
        if (mine.Running && mine.WorkRecords.Any(mine.WaitingForStock))
        {
            var groups = mine.WorkRecords.Where(mine.WaitingForStock).GroupBy(r => r.Waiting switch
            {
                SupplyNeed.Rope => "NeedRope",
                SupplyNeed.Floor => "NeedFloor",
                SupplyNeed.Torch => Automation.Lights ? "NeedTorch" : "NeedManualLight",
                SupplyNeed.WaterTorch => Automation.Lights ? "NeedWaterTorch" : "NeedManualLight",
                SupplyNeed.Stone => "NeedStone",
                SupplyNeed.LightStone => Automation.Lights ? "NeedStone" : "NeedManualLight",
                _ => "NeedSupport"
            });
            return string.Join(" · ", groups.Select(g => Text(g.Key, g.Count())));
        }
        if (mine.Running && mine.RestState is string state) return Text(state);
        if (mine.Repairing && mine.Routes[0] is { Obstacle: null, Detour: null })
        {
            if (mine.ReclaimingOre && !Automation.Rope) return Text("BypassNeedsRope");
            return Text(mine.ReclaimingOre ? "OreReturn" : "ShaftRepair", mine.Face(mine.Routes[0]).Y - mine.Mouth.Y + 1);
        }
        if (mine.Running && mine.Routes[0] is { Detour: LakeBypass path, Obstacle: null })
            return Automation.Rope ? Text(path.OrePower > 0 ? "OreBypassProgress" : "BypassProgress", path.Step, path.Length, path.Bottom)
                : Text("BypassNeedsRope");
        if (mine.PlanComplete()) return Text("Complete");
        return Text(mine.Running ? "WorkingNow" : "StoppedNow");
    }

    private string BlockedRoute()
    {
        int count = mine.WorkRecords.Count(r => r.Obstacle != null);
        int index = count == 0 ? 0 : (int)(Main.GameUpdateCount / 240 % (ulong)count);
        Route? blocked = null;
        foreach (Route r in mine.WorkRecords)
        {
            if (r.Obstacle == null || index-- > 0) continue;
            blocked = r;
            break;
        }
        if (blocked?.Obstacle is Point p)
        {
            string route = blocked.Auxiliary
                ? Text(blocked.Offset < 0 ? "AuxLeft" : "AuxRight", Math.Abs(blocked.Offset), p.Y - mine.Mouth.Y + 1)
                : blocked.Side == 0 ? Text("MainDepth", p.Y - mine.Mouth.Y + 1)
                : Text(blocked.Side < 0 ? "BranchLeft" : "BranchRight", blocked.Level / Interval);
            string reason = blocked.ProblemKey != null
                ? Text(blocked.ProblemKey, blocked.ProblemLocation.X, blocked.ProblemLocation.Y)
                : Text(blocked.WaterBehind ? "WaterBehind" : blocked.FloodRisk ? "WaterBarrier" : "Blocked", p.X, p.Y);
            return route + " · " + reason;
        }
        return Text("RoutesClear");
    }

    private string Status(int i)
    {
        if (i >= mine.Fleet.Count) return string.Empty;
        Miner m = mine.Fleet[i];
        return Text("Status", i + 1, m.Report.Detail, m.Job?.Completed ?? 0, RobotCargo.Used(m.Cargo), m.Cargo.Length);
    }
}

internal class MineSection : UIPanel
{
    internal MineSection(int x, int y, int width, int height, string title, string? hint = null)
    {
        Left.Set(x, 0);
        Top.Set(y, 0);
        Width.Set(width, 0);
        Height.Set(height, 0);
        SetPadding(0);
        BackgroundColor = new Color(29, 42, 82) * .88f;
        BorderColor = new Color(84, 111, 172);
        Append(new MineLabel(6, 6, 96, () => Text(title), hint, new Color(128, 226, 255)));
    }
}

internal sealed class MineLabel(int x, int y, int width, Func<string> caption, string? hint = null,
    Color? color = null, bool alignLeft = false)
    : RobotLabel(x, y, width, caption, hint == null ? null : () => Text(hint), color, alignLeft);
