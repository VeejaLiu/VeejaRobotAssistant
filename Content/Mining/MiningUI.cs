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
using static VeejaRobotAssistant.Content.Mining.MiningStation;

namespace VeejaRobotAssistant.Content.Mining;

[Autoload(Side = ModSide.Client)]
public sealed class MiningUI : ModSystem
{
    private UserInterface? ui;
    private bool clearChat;
    internal void Open()
    {
        if (!Current.Installed || Main.netMode != NetmodeID.SinglePlayer) return;
        if (!Current.CheckRoom(true)) return;
        ui ??= new UserInterface();
        ui.SetState(new MinePanel(Close));
        clearChat = true;
    }

    internal bool HandleShiftDeposit(Item item)
    {
        if (ui?.CurrentState is not MinePanel { InWarehouse: true } panel || !Main.playerInventory ||
            Main.LocalPlayer.chest != -1 || !Current.Connected) return false;
        panel.Supplies.Deposit(item);
        return true; // Never let a rejected transfer fall through to quick trash.
    }
    private void Close()
    {
        if (ui?.CurrentState is MinePanel panel) panel.RestoreInventory();
        ui?.SetState(null);
    }
    public override void OnWorldUnload() => Close();

    public override void PostDrawTiles()
    {
        if (ui?.CurrentState is not MinePanel { Preview: true } panel || !Current.Connected) return;
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try { MinePreview.DrawWorld(Main.spriteBatch, Current, panel.Site, panel.Problem != null); }
        finally { Main.spriteBatch.End(); }
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (ui?.CurrentState == null) return;
        if (clearChat)
        {
            Main.LocalPlayer.SetTalkNPC(-1);
            Main.npcChatText = string.Empty;
            Main.LocalPlayer.chest = -1;
            clearChat = false;
        }
        if (!Current.Connected || Main.LocalPlayer.dead || Main.LocalPlayer.talkNPC >= 0 ||
            (ui.CurrentState is MinePanel { InWarehouse: true } && !Main.playerInventory) || Main.LocalPlayer.chest != -1 ||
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

internal sealed class MinePanel(Action close) : UIState
{
    private readonly MiningStation mine = MiningStation.Current;
    internal MiningSupplyPanel Supplies { get; } = new();
    internal bool Preview { get; private set; } = Automation.Preview;
    private enum Page { Settings, Warehouse, Upgrades, Status }
    private readonly UIElement content = new();
    private Page? page;
    private bool openedInventory;
    internal bool InWarehouse => page == Page.Warehouse;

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
            case Page.Upgrades:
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

    private void Number(UIElement parent, int x, string key, Func<int> value, Action<int> set, int min, Func<int> maximum, int step)
    {
        void Change(int sign)
        {
            int max = maximum();
            if (max < min) return;
            int next = Math.Clamp(value() + sign * step, min, max);
            if (next == value()) return;
            mine.Running = false;
            set(next);
            mine.Plan(preserveProgress: true);
        }
        Button(parent, x, 35, 34, () => "−", () => Change(-1));
        Button(parent, x + 240, 35, 34, () => "+", () => Change(1));
        parent.Append(new MineLabel(x + 36, 39, 202, () => Text(key, value())));
    }

    private Point? draft;
    private bool following;
    private int refresh;
    private ulong forceRetryUntil;
    internal Point Site { get; private set; }
    internal string? Problem { get; private set; }

    private void RefreshSite()
    {
        Site = following ? MinePreview.Underfoot : draft ?? mine.Mouth;
        Problem = mine.MouthProblem(Site);
        refresh = 15;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (--refresh <= 0 || (following && Site != MinePreview.Underfoot)) RefreshSite();
    }

    private void Propose(Point? point)
    {
        Preview = Automation.Preview;
        following = point == null;
        draft = point;
        RefreshSite();
    }

    private void Confirm()
    {
        RefreshSite();
        if (!mine.SetMouth(Site)) { RefreshSite(); return; }
        draft = null;
        following = false;
        RefreshSite();
    }

    private void Direction(UIElement parent, int x, int y, string symbol, int dx, int dy) =>
        Button(parent, x, y, 32, () => symbol, () => Propose(new Point(Site.X + dx, Site.Y + dy)));

    public override void OnInitialize()
    {
        following = mine.Mouth == Point.Zero;
        RefreshSite();
        var window = new RobotWindow(504, close)
        {
            HAlign = 1f, VAlign = .5f,
            BackgroundColor = new Color(43, 59, 102) * .96f,
            BorderColor = new Color(106, 137, 198)
        };
        Append(window);
        float margin = Math.Clamp(Main.screenWidth / Main.UIScale - 1180f, 16f, 210f);
        window.Left.Set(-margin, 0);
        window.Top.Set(0, 0);
        window.Append(new MineLabel(0, 10, 486, () => Text("Title", mine.Fleet.Count, mine.Routes[0].Done, mine.TotalWidth)));
        foreach (Page target in Enum.GetValues<Page>())
        {
            var tab = new MineTab("Tab" + target, () => page == target, () => SelectPage(target));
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
            Page.Warehouse => Text("SupplyHint"),
            Page.Upgrades => Text(Automation.FastMiningTest ? "TestUpgradeSource" : "UpgradeSource"),
            Page.Status => mine.StockSummary(),
            _ => Text("Hint")
        }, color: new Color(187, 210, 246)));
        Button(window, 0, 438, 282, () => Text(mine.Running ? "Pause" : "Start"), () =>
        {
            if (!mine.Running && (following || draft.HasValue))
            {
                RefreshSite();
                Main.NewText(Problem ?? Text("ConfirmFirst"));
                return;
            }
            mine.ToggleWork();
        }, 40).BackgroundColor = new Color(35, 122, 93);
        Button(window, 294, 438, 282, () => Text(mine.Fleet.Count == 0 ? "Pack" : "Recall"), () =>
        {
            if (mine.Running || mine.Fleet.Any(m => !mine.Docked(m))) Main.NewText(Text("Wait"));
            else
            {
                mine.Recall(Main.LocalPlayer);
                if (!mine.Installed) close();
            }
        }, 40);
    }

    private void ShowSettings()
    {
        var plan = new MineSection(0, 0, 576, 104, "PlanSection");
        content.Append(plan);
        int LimitAtSite() => MaxDepth(Site);
        plan.Append(new MineLabel(110, 6, 458, () => Text("PlanSize", mine.TotalWidth, LimitAtSite(), BottomBuffer)));
        Number(plan, 8, "Depth", () => mine.Depth, v => mine.Depth = v, 10, LimitAtSite, 10);
        Number(plan, 294, "Reach", () => mine.Reach, v => mine.Reach = v, 5, () => 500, 5);
        plan.Append(new MineLabel(8, 73, 560, () => Text(Preview ? "Legend" : "FixedSpacing")));

        var shaft = new MineSection(0, 114, 576, 204, "ShaftSection");
        content.Append(shaft);
        shaft.Append(new MineLabel(126, 6, 434, () => Text(following ? "Following" :
            draft.HasValue ? "Candidate" : "MouthPosition", Site.X, Site.Y)));
        Button(shaft, 16, 44, 185, () => Text("FollowFeet"), () => Propose(null), 36);
        Button(shaft, 16, 88, 185, () => Text("ResetMouth"), () => Propose(mine.DefaultMouth), 36);
        Direction(shaft, 272, 44, "^", 0, -1);
        Direction(shaft, 232, 88, "<", -1, 0);
        Direction(shaft, 272, 88, "v", 0, 1);
        Direction(shaft, 312, 88, ">", 1, 0);
        shaft.Append(new MineLabel(370, 48, 190, () => Text("Nudge")));
        Button(shaft, 370, 88, 190, () => Text(following ? "SetMouth" : "ConfirmMouth"), Confirm, 36)
            .BackgroundColor = new Color(48, 99, 164);
        shaft.Append(new MineLabel(10, 153, 556, () => Problem ??
            Text(following || draft.HasValue ? "SiteReady" : "ConfirmedSite"), color: Color.Gold));
    }

    private void ShowUpgrades()
    {
        foreach (var part in Enum.GetValues<Part>())
        {
            string hint = part + "UpgradeHint";
            var panel = new MineSection(0, (int)part * 109, 576, 100, part + "Section", hint);
            content.Append(panel);
            int level = mine.Level(part);
            bool max = level == MaxLevel(part);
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

    private void ShowStatus()
    {
        var fleet = new MineSection(0, 0, 576, 232, "FleetSection");
        content.Append(fleet);
        fleet.Append(new MineLabel(112, 6, 454, () => mine.Fleet.Count == 0 ? Text("NoRobots") : Guidance()));
        int spacing = Math.Min(48, 192 / Math.Max(1, mine.Fleet.Count));
        for (int i = 0; i < mine.Fleet.Count; i++)
        {
            int index = i;
            fleet.Append(new MineLabel(10, 32 + i * spacing + (spacing - 24) / 2, 556, () => Status(index),
                color: i % 2 == 0 ? Color.White : new Color(181, 214, 255)));
        }
        var routes = new MineSection(0, 240, 576, 78, "RouteSection");
        content.Append(routes);
        routes.Append(new MineLabel(10, 44, 556, BlockedRoute, color: Color.Gold));
        Button(routes, 284, 6, 280, () => Text(Main.GameUpdateCount < forceRetryUntil ? "ForceRetry" : "Retry",
            mine.Routes.Count(r => r.Obstacle != null)), () =>
        {
            int skipped = mine.RetryObstacles(Main.GameUpdateCount < forceRetryUntil);
            forceRetryUntil = skipped > 0 ? Main.GameUpdateCount + 240 : 0;
            if (skipped > 0) Main.NewText(Text("Skipped", skipped));
        });

    }

    private string Guidance()
    {
        if (mine.Running && mine.Fleet.Any(m => m.Status == "DepotFull")) return Text("DepotFull");
        if (mine.Running && mine.Routes.Any(mine.WaitingForStock))
        {
            var groups = mine.Routes.Where(mine.WaitingForStock).GroupBy(r => r.Waiting switch
            {
                SupplyNeed.Rope => "NeedRope",
                SupplyNeed.Torch => Automation.Lights ? "NeedTorch" : "NeedManualLight",
                SupplyNeed.WaterTorch => Automation.Lights ? "NeedWaterTorch" : "NeedManualLight",
                SupplyNeed.Stone => "NeedStone",
                SupplyNeed.LightStone => Automation.Lights ? "NeedStone" : "NeedManualLight",
                _ => "NeedSupport"
            });
            return string.Join(" · ", groups.Select(g => Text(g.Key, g.Count())));
        }
        if (mine.Repairing && mine.Routes[0].Obstacle == null)
            return Text("ShaftRepair", mine.Face(mine.Routes[0]).Y - mine.Mouth.Y + 1);
        if (mine.PlanComplete()) return Text("Complete");
        return Text(mine.Running ? "WorkingNow" : "StoppedNow");
    }

    private string BlockedRoute()
    {
        int count = mine.Routes.Count(r => r.Obstacle != null);
        int index = count == 0 ? 0 : (int)(Main.GameUpdateCount / 240 % (ulong)count);
        Route? blocked = null;
        foreach (Route r in mine.Routes)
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
        return Text("Status", i + 1, m.StatusText, m.Job?.Completed ?? 0, m.Cargo.Count(s => !s.IsAir), m.Cargo.Length);
    }
}

internal sealed class MineTab(string key, Func<bool> active, Action select) : UIPanel
{
    public override void LeftClick(UIMouseEvent evt)
    {
        base.LeftClick(evt);
        select();
    }

    protected override void DrawSelf(SpriteBatch batch)
    {
        bool selected = active();
        BackgroundColor = selected ? new Color(65, 92, 160) :
            IsMouseHovering ? new Color(39, 54, 96) : new Color(24, 34, 62);
        BorderColor = selected ? new Color(147, 197, 253) : new Color(15, 23, 42);
        base.DrawSelf(batch);
        Utils.DrawBorderString(batch, Text(key), GetDimensions().Center(),
            selected || IsMouseHovering ? Color.White : new Color(167, 186, 212), .8f, .5f, .45f);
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

internal sealed class MineLabel : UIElement
{
    private readonly Func<string> caption;
    private readonly string? hint;
    private readonly Color color;
    internal MineLabel(int x, int y, int width, Func<string> caption, string? hint = null, Color? color = null)
    {
        this.caption = caption;
        this.hint = hint;
        this.color = color ?? Color.White;
        Left.Set(x, 0);
        Top.Set(y, 0);
        Width.Set(width, 0);
        Height.Set(22, 0);
    }
    protected override void DrawSelf(SpriteBatch batch)
    {
        string text = caption();
        var box = GetDimensions();
        float scale = Math.Min(.8f, box.Width / Math.Max(1f, Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(text).X));
        Utils.DrawBorderString(batch, text, box.Center(), color, scale, .5f, .45f);
        if (IsMouseHovering && hint != null) Main.instance.MouseText(Text(hint));
    }
}
