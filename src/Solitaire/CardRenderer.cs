using System.Drawing;
using System.Drawing.Drawing2D;
using Solitaire.Core;

namespace Solitaire;

/// <summary>
/// Draws cards, card backs and empty pile outlines with GDI+. No image files are used:
/// every card is drawn from shapes and text at whatever size the window needs.
/// </summary>
internal static class CardRenderer
{
    private static readonly Color RedInk = Color.FromArgb(196, 28, 36);
    private static readonly Color BlackInk = Color.FromArgb(28, 28, 32);
    private static readonly Color FaceFill = Color.FromArgb(252, 252, 248);
    private static readonly Color Edge = Color.FromArgb(120, 120, 120);
    private static readonly Color BackDark = Color.FromArgb(24, 58, 120);
    private static readonly Color BackLight = Color.FromArgb(54, 104, 186);

    private static readonly Dictionary<(string Family, int Size, FontStyle Style), Font> FontCache = new();

    // Pip positions for 2..10, as fractions of the card's width and height.
    private static readonly PointF[][] PipLayouts =
    {
        Array.Empty<PointF>(), // 0 (unused)
        new[] { P(0.5f, 0.5f) }, // Ace (drawn large separately)
        new[] { P(0.5f, 0.22f), P(0.5f, 0.78f) },
        new[] { P(0.5f, 0.22f), P(0.5f, 0.5f), P(0.5f, 0.78f) },
        new[] { P(0.32f, 0.22f), P(0.68f, 0.22f), P(0.32f, 0.78f), P(0.68f, 0.78f) },
        new[] { P(0.32f, 0.22f), P(0.68f, 0.22f), P(0.5f, 0.5f), P(0.32f, 0.78f), P(0.68f, 0.78f) },
        new[] { P(0.32f, 0.22f), P(0.68f, 0.22f), P(0.32f, 0.5f), P(0.68f, 0.5f), P(0.32f, 0.78f), P(0.68f, 0.78f) },
        new[] { P(0.32f, 0.22f), P(0.68f, 0.22f), P(0.5f, 0.36f), P(0.32f, 0.5f), P(0.68f, 0.5f), P(0.32f, 0.78f), P(0.68f, 0.78f) },
        new[] { P(0.32f, 0.22f), P(0.68f, 0.22f), P(0.5f, 0.36f), P(0.32f, 0.5f), P(0.68f, 0.5f), P(0.5f, 0.64f), P(0.32f, 0.78f), P(0.68f, 0.78f) },
        new[] { P(0.32f, 0.2f), P(0.68f, 0.2f), P(0.32f, 0.4f), P(0.68f, 0.4f), P(0.5f, 0.5f), P(0.32f, 0.6f), P(0.68f, 0.6f), P(0.32f, 0.8f), P(0.68f, 0.8f) },
        new[] { P(0.32f, 0.2f), P(0.68f, 0.2f), P(0.5f, 0.3f), P(0.32f, 0.4f), P(0.68f, 0.4f), P(0.32f, 0.6f), P(0.68f, 0.6f), P(0.5f, 0.7f), P(0.32f, 0.8f), P(0.68f, 0.8f) },
    };

    public static void DrawFace(Graphics g, Card card, RectangleF r)
    {
        using var path = RoundedRect(r, r.Width * 0.08f);
        using (var fill = new SolidBrush(FaceFill))
        {
            g.FillPath(fill, path);
        }

        using (var pen = new Pen(Edge, 1f))
        {
            g.DrawPath(pen, path);
        }

        var ink = card.IsRed ? RedInk : BlackInk;
        using var brush = new SolidBrush(ink);

        // Corner indices: top-left, then the same rotated 180 degrees for bottom-right.
        DrawCorner(g, card, r, brush);
        var state = g.Save();
        g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
        g.RotateTransform(180f);
        g.TranslateTransform(-(r.X + r.Width / 2f), -(r.Y + r.Height / 2f));
        DrawCorner(g, card, r, brush);
        g.Restore(state);

        if (card.Rank == 1)
        {
            DrawCentered(g, card.SuitSymbol, SymbolFont(r.Height * 0.42f), brush, Center(r, 0.5f, 0.5f));
        }
        else if (card.Rank <= 10)
        {
            var pipFont = SymbolFont(r.Height * 0.17f);
            foreach (var pip in PipLayouts[card.Rank])
            {
                DrawCentered(g, card.SuitSymbol, pipFont, brush, Center(r, pip.X, pip.Y));
            }
        }
        else
        {
            DrawCourtCard(g, card, r, ink, brush);
        }
    }

    public static void DrawBack(Graphics g, RectangleF r)
    {
        using var path = RoundedRect(r, r.Width * 0.08f);
        using (var fill = new LinearGradientBrush(r, BackLight, BackDark, LinearGradientMode.ForwardDiagonal))
        {
            g.FillPath(fill, path);
        }

        var inner = RectangleF.Inflate(r, -r.Width * 0.09f, -r.Width * 0.09f);
        using (var innerPath = RoundedRect(inner, r.Width * 0.05f))
        {
            using var hatch = new HatchBrush(HatchStyle.OutlinedDiamond, Color.FromArgb(70, 255, 255, 255), Color.Transparent);
            g.FillPath(hatch, innerPath);
            using var innerPen = new Pen(Color.FromArgb(200, 255, 255, 255), Math.Max(1f, r.Width * 0.02f));
            g.DrawPath(innerPen, innerPath);
        }

        // A small emblem in the middle.
        float d = r.Width * 0.3f;
        var emblem = new RectangleF(r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d);
        using (var emblemFill = new SolidBrush(Color.FromArgb(230, 245, 245, 255)))
        {
            g.FillEllipse(emblemFill, emblem);
        }

        using (var emblemInk = new SolidBrush(BackDark))
        {
            DrawCentered(g, "♠", SymbolFont(d * 0.6f), emblemInk, Center(emblem, 0.5f, 0.5f));
        }

        using var pen = new Pen(Color.FromArgb(20, 30, 60), 1f);
        g.DrawPath(pen, path);
    }

    /// <summary>An empty pile: a faint rounded outline with an optional symbol in the middle.</summary>
    public static void DrawPlaceholder(Graphics g, RectangleF r, string? label)
    {
        using var path = RoundedRect(r, r.Width * 0.08f);
        using (var fill = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
        {
            g.FillPath(fill, path);
        }

        using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), Math.Max(1f, r.Width * 0.02f)))
        {
            g.DrawPath(pen, path);
        }

        if (!string.IsNullOrEmpty(label))
        {
            using var brush = new SolidBrush(Color.FromArgb(110, 255, 255, 255));
            DrawCentered(g, label, SymbolFont(r.Height * 0.3f), brush, Center(r, 0.5f, 0.5f));
        }
    }

    /// <summary>Outlines a pile that will accept the cards being dragged.</summary>
    public static void DrawHighlight(Graphics g, RectangleF r)
    {
        var grown = RectangleF.Inflate(r, 2f, 2f);
        using var path = RoundedRect(grown, r.Width * 0.09f);
        using var pen = new Pen(Color.FromArgb(240, 255, 215, 64), Math.Max(2f, r.Width * 0.04f));
        g.DrawPath(pen, path);
    }

    public static void DrawShadow(Graphics g, RectangleF r)
    {
        var shadow = r;
        shadow.Offset(r.Width * 0.04f, r.Width * 0.05f);
        using var path = RoundedRect(shadow, r.Width * 0.08f);
        using var brush = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
        g.FillPath(brush, path);
    }

    private static void DrawCorner(Graphics g, Card card, RectangleF r, Brush brush)
    {
        float cx = r.X + r.Width * 0.12f;
        var rankFont = TextFont(r.Height * 0.13f);
        var suitFont = SymbolFont(r.Height * 0.11f);
        DrawCentered(g, card.RankText, rankFont, brush, new PointF(cx, r.Y + r.Height * 0.09f));
        DrawCentered(g, card.SuitSymbol, suitFont, brush, new PointF(cx, r.Y + r.Height * 0.2f));
    }

    private static void DrawCourtCard(Graphics g, Card card, RectangleF r, Color ink, Brush brush)
    {
        var frame = new RectangleF(r.X + r.Width * 0.22f, r.Y + r.Height * 0.14f, r.Width * 0.56f, r.Height * 0.72f);
        using (var framePath = RoundedRect(frame, r.Width * 0.04f))
        {
            var tint = card.IsRed ? Color.FromArgb(255, 238, 226) : Color.FromArgb(230, 236, 248);
            using var fill = new LinearGradientBrush(frame, Color.FromArgb(255, 250, 225), tint, LinearGradientMode.Vertical);
            g.FillPath(fill, framePath);
            using var pen = new Pen(ink, Math.Max(1f, r.Width * 0.015f));
            g.DrawPath(pen, framePath);
        }

        // A simple crown-like band across the top of the frame, drawn from a polyline.
        float bandY = frame.Y + frame.Height * 0.12f;
        float w = frame.Width;
        var crown = new[]
        {
            new PointF(frame.X + w * 0.2f, bandY + frame.Height * 0.06f),
            new PointF(frame.X + w * 0.2f, bandY - frame.Height * 0.03f),
            new PointF(frame.X + w * 0.35f, bandY + frame.Height * 0.02f),
            new PointF(frame.X + w * 0.5f, bandY - frame.Height * 0.05f),
            new PointF(frame.X + w * 0.65f, bandY + frame.Height * 0.02f),
            new PointF(frame.X + w * 0.8f, bandY - frame.Height * 0.03f),
            new PointF(frame.X + w * 0.8f, bandY + frame.Height * 0.06f),
        };
        using (var crownBrush = new SolidBrush(Color.FromArgb(220, 214, 160, 40)))
        {
            g.FillPolygon(crownBrush, crown);
        }

        DrawCentered(g, card.RankText, TextFont(r.Height * 0.3f), brush, Center(frame, 0.5f, 0.48f));
        DrawCentered(g, card.SuitSymbol, SymbolFont(r.Height * 0.16f), brush, Center(frame, 0.5f, 0.8f));
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, PointF center)
    {
        var size = g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic);
        g.DrawString(text, font, brush, center.X - size.Width / 2f, center.Y - size.Height / 2f, StringFormat.GenericTypographic);
    }

    private static PointF Center(RectangleF r, float fx, float fy) => new(r.X + r.Width * fx, r.Y + r.Height * fy);

    private static PointF P(float x, float y) => new(x, y);

    private static Font TextFont(float pixels) => GetFont("Segoe UI", pixels, FontStyle.Bold);

    private static Font SymbolFont(float pixels) => GetFont("Segoe UI Symbol", pixels, FontStyle.Regular);

    private static Font GetFont(string family, float pixels, FontStyle style)
    {
        int size = Math.Max(4, (int)Math.Round(pixels));
        var key = (family, size, style);
        if (!FontCache.TryGetValue(key, out var font))
        {
            font = new Font(family, size, style, GraphicsUnit.Pixel);
            FontCache[key] = font;
        }

        return font;
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = Math.Max(1f, radius * 2f);
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
