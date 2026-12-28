using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace LookupAnything;

internal sealed class LookupMenu : IClickableMenu
{
    private sealed class RenderLine
    {
        public string? Label { get; init; }
        public string Text { get; init; } = "";
        public Color TextColor { get; init; }
        public int Height { get; init; }
    }

    private readonly LookupSubject _subject;
    private readonly IClickableMenu? _previousMenu;
    private readonly ModConfig _config;

    private readonly List<RenderLine> _lines = new();
    private int _scrollOffset;
    private int _maxScroll;
    private Rectangle _contentViewport;

    private const int CardWidth = 780;
    private const int CardHeight = 560;
    private const int HeaderHeight = 112;
    private const int FooterHeight = 40;
    private const int LabelColumnWidth = 210;

    public LookupMenu(LookupSubject subject, IClickableMenu? previousMenu, ModConfig config)
        : base(0, 0, CardWidth, CardHeight, showUpperRightCloseButton: true)
    {
        _subject = subject;
        _previousMenu = previousMenu;
        _config = config;

        RecenterAndLayout();
    }

    private void RecenterAndLayout()
    {
        Vector2 topLeft = Utility.getTopLeftPositionForCenteringOnScreen(CardWidth, CardHeight);
        xPositionOnScreen = (int)topLeft.X;
        yPositionOnScreen = Math.Max(32, (int)topLeft.Y);
        initializeUpperRightCloseButton();

        _contentViewport = new Rectangle(
            xPositionOnScreen + 32,
            yPositionOnScreen + HeaderHeight + 12,
            width - 80,
            height - HeaderHeight - FooterHeight - 24);

        BuildWrappedLines();
    }

    private void BuildWrappedLines()
    {
        _lines.Clear();
        SpriteFont font = Game1.smallFont;
        int totalHeight = 0;

        if (!string.IsNullOrWhiteSpace(_subject.Description))
        {
            string wrappedDesc = Game1.parseText(_subject.Description.Trim(), font, _contentViewport.Width - 16);
            int h = (int)MathF.Ceiling(font.MeasureString(wrappedDesc).Y) + 14;
            _lines.Add(new RenderLine
            {
                Label = null,
                Text = wrappedDesc,
                TextColor = new Color(92, 58, 32),
                Height = h
            });
            totalHeight += h;
        }

        int valueWidth = Math.Max(220, _contentViewport.Width - LabelColumnWidth - 20);
        foreach (var field in _subject.Fields)
        {
            string wrappedVal = Game1.parseText(field.Value, font, valueWidth);
            int labelH = (int)MathF.Ceiling(font.MeasureString(field.Label + ":").Y);
            int valH = (int)MathF.Ceiling(font.MeasureString(wrappedVal).Y);
            int rowH = Math.Max(labelH, valH) + 12;

            _lines.Add(new RenderLine
            {
                Label = field.Label + ":",
                Text = wrappedVal,
                TextColor = field.AccentColor ?? Game1.textColor,
                Height = rowH
            });
            totalHeight += rowH;
        }

        _maxScroll = Math.Max(0, totalHeight - _contentViewport.Height);
        _scrollOffset = Math.Clamp(_scrollOffset, 0, _maxScroll);
    }

    public void CloseAndRestore()
    {
        Game1.playSound("bigDeSelect");
        if (_previousMenu != null && _previousMenu is not LookupMenu)
            Game1.activeClickableMenu = _previousMenu;
        else
            exitThisMenuNoSound();
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        RecenterAndLayout();
    }

    public override void receiveScrollWheelAction(int direction)
    {
        base.receiveScrollWheelAction(direction);
        int step = Math.Clamp(_config.ScrollStepPixels, 16, 128);
        if (direction > 0)
            ScrollBy(-step);
        else if (direction < 0)
            ScrollBy(step);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (upperRightCloseButton != null && upperRightCloseButton.containsPoint(x, y))
        {
            CloseAndRestore();
            return;
        }

        if (!isWithinBounds(x, y))
        {
            CloseAndRestore();
            return;
        }

        base.receiveLeftClick(x, y, playSound);
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            CloseAndRestore();
            return;
        }
        if (key == Keys.Up || key == Keys.W)
        {
            ScrollBy(-_config.ScrollStepPixels);
            return;
        }
        if (key == Keys.Down || key == Keys.S)
        {
            ScrollBy(_config.ScrollStepPixels);
            return;
        }
        if (key == Keys.PageUp)
        {
            ScrollBy(-_contentViewport.Height / 2);
            return;
        }
        if (key == Keys.PageDown)
        {
            ScrollBy(_contentViewport.Height / 2);
            return;
        }

        base.receiveKeyPress(key);
    }

    public override void receiveGamePadButton(Buttons b)
    {
        if (b == Buttons.B)
        {
            CloseAndRestore();
            return;
        }
        if (b == Buttons.DPadUp)
        {
            ScrollBy(-_config.ScrollStepPixels);
            return;
        }
        if (b == Buttons.DPadDown)
        {
            ScrollBy(_config.ScrollStepPixels);
            return;
        }

        base.receiveGamePadButton(b);
    }

    private void ScrollBy(int delta)
    {
        int next = Math.Clamp(_scrollOffset + delta, 0, _maxScroll);
        if (next != _scrollOffset)
        {
            _scrollOffset = next;
            Game1.playSound("shiny4");
        }
    }

    public override void draw(SpriteBatch b)
    {
        // Dim backdrop
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.55f);

        // Main Stardew info card box
        drawTextureBox(
            b,
            Game1.menuTexture,
            new Rectangle(0, 256, 60, 60),
            xPositionOnScreen,
            yPositionOnScreen,
            width,
            height,
            Color.White,
            1f,
            drawShadow: true);

        // Header icon / portrait
        int titleX = xPositionOnScreen + 32;
        if (HasPreview())
        {
            Rectangle previewFrame = new(xPositionOnScreen + 32, yPositionOnScreen + 24, 72, 72);
            b.Draw(Game1.staminaRect, new Rectangle(previewFrame.X - 2, previewFrame.Y - 2, previewFrame.Width + 4, previewFrame.Height + 4), new Color(108, 70, 38));
            b.Draw(Game1.staminaRect, previewFrame, new Color(246, 226, 186));
            DrawPreview(b, previewFrame);
            titleX += 88;
        }

        // Title & Subtitle
        SpriteText.drawString(b, _subject.Title, titleX, yPositionOnScreen + 24);
        Utility.drawTextWithShadow(b, _subject.Subtitle, Game1.smallFont, new Vector2(titleX, yPositionOnScreen + 68), new Color(118, 72, 34));

        // Divider
        b.Draw(Game1.staminaRect, new Rectangle(xPositionOnScreen + 28, yPositionOnScreen + HeaderHeight, width - 56, 3), new Color(165, 118, 72));

        // Draw scrollable body clipped by row visibility
        DrawScrollableFields(b);

        // Scrollbar indicator if needed
        if (_maxScroll > 0)
            DrawScrollbar(b);

        // Footer hint
        string scrollHint = _maxScroll > 0 ? ModI18n.Get("footer.scroll_hint", "  |  Scroll: Mouse Wheel / Up-Down") : "";
        string footer = ModI18n.Format("footer.close_hint", "[{0}] or [ESC] Close{1}", _config.LookupKey, scrollHint);
        Utility.drawTextWithShadow(
            b,
            footer,
            Game1.smallFont,
            new Vector2(xPositionOnScreen + 32, yPositionOnScreen + height - 36),
            new Color(120, 82, 48),
            0.8f);

        upperRightCloseButton?.draw(b);
        drawMouse(b);
    }

    private void DrawScrollableFields(SpriteBatch b)
    {
        SpriteFont font = Game1.smallFont;
        int curY = _contentViewport.Y - _scrollOffset;

        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            int rowTop = curY;
            int rowBottom = curY + line.Height;
            curY = rowBottom;

            if (rowBottom < _contentViewport.Top || rowTop > _contentViewport.Bottom - 20)
                continue;

            // Subtle alternating row shading for key/value rows
            if (line.Label != null && i % 2 == 1)
            {
                Rectangle bg = new(_contentViewport.X - 6, rowTop - 2, _contentViewport.Width + 6, line.Height - 4);
                b.Draw(Game1.staminaRect, bg, new Color(172, 128, 82) * 0.12f);
            }

            if (line.Label == null)
            {
                Utility.drawTextWithShadow(b, line.Text, font, new Vector2(_contentViewport.X, rowTop), line.TextColor);
            }
            else
            {
                Utility.drawTextWithShadow(b, line.Label, font, new Vector2(_contentViewport.X, rowTop), new Color(102, 52, 20));
                Utility.drawTextWithShadow(b, line.Text, font, new Vector2(_contentViewport.X + LabelColumnWidth, rowTop), line.TextColor);
            }
        }
    }

    private void DrawScrollbar(SpriteBatch b)
    {
        int trackX = xPositionOnScreen + width - 32;
        int trackY = _contentViewport.Y;
        int trackH = _contentViewport.Height;
        int trackW = 10;

        b.Draw(Game1.staminaRect, new Rectangle(trackX, trackY, trackW, trackH), new Color(165, 125, 85) * 0.4f);

        float ratio = _maxScroll > 0 ? (float)_scrollOffset / _maxScroll : 0f;
        int thumbH = Math.Max(36, (int)(trackH * ((float)_contentViewport.Height / (_contentViewport.Height + _maxScroll))));
        int thumbY = trackY + (int)((trackH - thumbH) * ratio);

        b.Draw(Game1.staminaRect, new Rectangle(trackX, thumbY, trackW, thumbH), new Color(128, 72, 32));
    }

    private bool HasPreview() =>
        _subject.PreviewNpc != null || _subject.PreviewItem != null || _subject.PreviewTexture != null;

    private void DrawPreview(SpriteBatch b, Rectangle frame)
    {
        Rectangle inner = new(frame.X + 4, frame.Y + 4, frame.Width - 8, frame.Height - 8);
        if (_subject.PreviewNpc != null)
        {
            if (_subject.PreviewNpc.Portrait != null)
            {
                b.Draw(_subject.PreviewNpc.Portrait, inner, new Rectangle(0, 0, 64, 64), Color.White);
                return;
            }
            if (_subject.PreviewNpc.Sprite?.Texture != null)
            {
                b.Draw(_subject.PreviewNpc.Sprite.Texture, inner, _subject.PreviewNpc.getMugShotSourceRect(), Color.White);
                return;
            }
        }

        if (_subject.PreviewItem != null)
        {
            _subject.PreviewItem.drawInMenu(b, new Vector2(inner.X, inner.Y), 1f, 1f, 1f, StackDrawType.Hide);
            return;
        }

        if (_subject.PreviewTexture != null)
        {
            b.Draw(_subject.PreviewTexture, inner, _subject.PreviewSourceRect, Color.White);
        }
    }
}
