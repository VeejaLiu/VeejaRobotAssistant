using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.UI;

namespace VeejaRobotAssistant.Common.UI;

internal sealed class RobotWindow : UIPanel
{
    private Vector2 dragOffset;
    private bool dragging;

    public RobotWindow(float height, Action close)
    {
        Width.Set(600f, 0f);
        Height.Set(height, 0f);
        HAlign = .5f;
        VAlign = 1f;
        Top.Set(-16f, 0f);
        SetPadding(12f);
        BackgroundColor = new Color(54, 74, 125) * 0.97f;
        BorderColor = new Color(112, 144, 210);

        RobotButton button = new(() => Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Close"), close);
        button.Width.Set(66f, 0f);
        button.Height.Set(28f, 0f);
        button.HAlign = 1f;
        button.Left.Set(-12f, 0f);
        button.Top.Set(7f, 0f);
        Append(button);
    }

    public override void LeftMouseDown(UIMouseEvent evt)
    {
        base.LeftMouseDown(evt);
        // Only the top bar drags. Controls in the body must keep their own clicks.
        if (evt.Target is not RobotButton && evt.MousePosition.Y <= GetDimensions().Y + 42f)
        {
            dragOffset = evt.MousePosition - GetDimensions().Position();
            dragging = true;
        }
    }

    public override void LeftMouseUp(UIMouseEvent evt)
    {
        base.LeftMouseUp(evt);
        dragging = false;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (IsMouseHovering)
            Main.LocalPlayer.mouseInterface = true;

        if (!dragging)
            return;
        if (!Main.mouseLeft)
        {
            dragging = false;
            return;
        }

        CalculatedStyle dimensions = GetDimensions();
        Vector2 next = Main.MouseScreen - dragOffset;
        float maxX = Math.Max(8f, Parent.GetInnerDimensions().Width - dimensions.Width - 8f);
        float maxY = Math.Max(8f, Parent.GetInnerDimensions().Height - dimensions.Height - 8f);
        Left.Set(MathHelper.Clamp(next.X, 8f, maxX), 0f);
        Top.Set(MathHelper.Clamp(next.Y, 8f, maxY), 0f);
        HAlign = 0f;
        VAlign = 0f;
        Recalculate();
        Main.LocalPlayer.mouseInterface = true;
    }

    internal static void DrawMeter(SpriteBatch batch, Rectangle bar, int value, int maximum, bool disabled)
    {
        Vector2 center = bar.Center.ToVector2();
        batch.Draw(TextureAssets.MagicPixel.Value, bar, Color.Black * .6f);
        bar.Width = (int)(bar.Width * Math.Clamp(value / (float)Math.Max(1, maximum), 0f, 1f));
        batch.Draw(TextureAssets.MagicPixel.Value, bar, disabled ? Color.IndianRed : Color.SeaGreen);
        Utils.DrawBorderString(batch, $"{value} / {maximum}", center, Color.White, .7f, .5f, .45f);
    }
}

internal sealed class RobotButton : UIPanel
{
    private readonly Func<string> caption;
    private readonly Action click;

    public RobotButton(Func<string> caption, Action click)
    {
        this.caption = caption;
        this.click = click;
        SetPadding(0);
    }

    public override void LeftClick(UIMouseEvent evt)
    {
        base.LeftClick(evt);
        click();
    }

    protected override void DrawSelf(SpriteBatch batch)
    {
        BorderColor = IsMouseHovering ? new Color(175, 212, 255) : Color.Black;
        base.DrawSelf(batch);
        CalculatedStyle box = GetDimensions();
        string text = caption();
        float scale = Math.Min(.7f, (box.Width - 12f) / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(text).X));
        Utils.DrawBorderString(batch, text, box.Center(), IsMouseHovering ? Color.Gold : Color.White, scale, .5f, .45f);
    }
}

internal sealed class RobotTab(Func<string> caption, Func<bool> active, Action select) : UIPanel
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
        string text = caption();
        float scale = Math.Min(.8f, (GetDimensions().Width - 14) / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(text).X));
        Utils.DrawBorderString(batch, text, GetDimensions().Center(),
            selected || IsMouseHovering ? Color.White : new Color(167, 186, 212), scale, .5f, .45f);
    }
}

internal class RobotLabel : UIElement
{
    internal Func<Content.Robots.Shared.RobotReport>? Status { get; init; }
    private readonly Func<string> caption;
    private readonly Func<string>? hint;
    private readonly Color color;
    private readonly bool alignLeft;
    internal RobotLabel(int x, int y, int width, Func<string> caption, Func<string>? hint = null, Color? color = null, bool alignLeft = false)
    {
        this.caption = caption;
        this.alignLeft = alignLeft;
        this.hint = hint;
        this.color = color ?? Color.White;
        Left.Set(x, 0);
        Top.Set(y, 0);
        Width.Set(width, 0);
        Height.Set(22, 0);
    }
    protected override void DrawSelf(SpriteBatch batch)
    {
        var report = Status?.Invoke();
        string text = report?.Detail ?? caption();
        var box = GetDimensions();
        float scale = Math.Min(.8f, box.Width / Math.Max(1f, Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(text).X));
        Vector2 position = box.Center();
        if (alignLeft) position.X = box.X;
        Utils.DrawBorderString(batch, text, position, report?.Tint ?? color, scale, alignLeft ? 0f : .5f, .45f);
        if (IsMouseHovering && hint != null) Main.instance.MouseText(hint());
    }
}
