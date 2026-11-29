using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Solitaire.Core;

namespace Solitaire;

/// <summary>
/// The first screen: pick a game by clicking its picture. The chosen game opens in its own
/// window, and this screen comes back when that window is closed.
/// </summary>
public sealed class TitleForm : Form
{
    private readonly GameTile _solitaireTile;
    private readonly GameTile _blackjackTile;
    private readonly Button _exitButton;

    public TitleForm()
    {
        Text = "Card Games";
        ClientSize = new Size(1024, 700);
        MinimumSize = new Size(720, 520);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        KeyPreview = true;

        _solitaireTile = new GameTile("Solitaire", "Classic Klondike  •  press 1", DrawSolitaireArt);
        _solitaireTile.Click += (_, _) => Launch(new SolitaireForm());

        _blackjackTile = new GameTile("Blackjack", "Beat the dealer to 21  •  press 2", DrawBlackjackArt);
        _blackjackTile.Click += (_, _) => Launch(new BlackjackForm());

        _exitButton = new Button
        {
            Text = "Exit",
            Size = new Size(120, 38),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(40, 0, 0, 0),
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
        };
        _exitButton.FlatAppearance.BorderColor = Color.FromArgb(200, 255, 255, 255);
        _exitButton.Click += (_, _) => Close();

        Controls.Add(_solitaireTile);
        Controls.Add(_blackjackTile);
        Controls.Add(_exitButton);
        LayoutTiles();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutTiles();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.D1:
            case Keys.NumPad1:
                Launch(new SolitaireForm());
                return true;
            case Keys.D2:
            case Keys.NumPad2:
                Launch(new BlackjackForm());
                return true;
            case Keys.Escape:
                Close();
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        var bounds = ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        using (var felt = new LinearGradientBrush(bounds, Color.FromArgb(26, 120, 70), Color.FromArgb(6, 56, 34), LinearGradientMode.Vertical))
        {
            g.FillRectangle(felt, bounds);
        }

        float titleSize = Math.Max(28f, bounds.Height * 0.09f);
        using var titleFont = new Font("Segoe UI", titleSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var subFont = new Font("Segoe UI", Math.Max(13f, titleSize * 0.3f), FontStyle.Regular, GraphicsUnit.Pixel);

        const string title = "CARD GAMES";
        var size = g.MeasureString(title, titleFont);
        float x = (bounds.Width - size.Width) / 2f;
        float y = bounds.Height * 0.07f;
        using (var shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
        {
            g.DrawString(title, titleFont, shadow, x + 3, y + 4);
        }

        using (var gold = new LinearGradientBrush(new RectangleF(x, y, size.Width, size.Height), Color.FromArgb(255, 236, 170), Color.FromArgb(214, 160, 40), LinearGradientMode.Vertical))
        {
            g.DrawString(title, titleFont, gold, x, y);
        }

        const string subtitle = "Choose a game to play";
        var subSize = g.MeasureString(subtitle, subFont);
        using var white = new SolidBrush(Color.FromArgb(220, 255, 255, 255));
        g.DrawString(subtitle, subFont, white, (bounds.Width - subSize.Width) / 2f, y + size.Height);
    }

    private void LayoutTiles()
    {
        if (_solitaireTile == null)
        {
            return;
        }

        var c = ClientSize;
        int gap = Math.Max(24, c.Width / 20);
        int tileWidth = Math.Min(380, (c.Width - gap * 3) / 2);
        int tileHeight = Math.Min((int)(tileWidth * 1.05), (int)(c.Height * 0.58));
        int top = (int)(c.Height * 0.27);
        int left = (c.Width - tileWidth * 2 - gap) / 2;

        _solitaireTile.SetBounds(left, top, tileWidth, tileHeight);
        _blackjackTile.SetBounds(left + tileWidth + gap, top, tileWidth, tileHeight);
        _exitButton.Location = new Point((c.Width - _exitButton.Width) / 2, Math.Min(c.Height - _exitButton.Height - 16, top + tileHeight + 24));
    }

    private void Launch(Form game)
    {
        Hide();
        game.FormClosed += (_, _) =>
        {
            Show();
            Activate();
            game.Dispose();
        };
        game.Show();
    }

    private static void DrawSolitaireArt(Graphics g, RectangleF area)
    {
        // A mini tableau: four columns cascading down, plus an Ace on a foundation.
        float w = area.Width / 5.2f;
        float h = w * 1.4f;
        float gap = (area.Width - w * 4) / 5f;
        float down = h * 0.13f;
        float up = h * 0.28f;
        var columns = new[]
        {
            (Down: 0, Up: new[] { new Card(Suit.Spades, 13, true), new Card(Suit.Hearts, 12, true) }),
            (Down: 1, Up: new[] { new Card(Suit.Clubs, 9, true), new Card(Suit.Diamonds, 8, true) }),
            (Down: 2, Up: new[] { new Card(Suit.Hearts, 7, true), new Card(Suit.Spades, 6, true), new Card(Suit.Diamonds, 5, true) }),
            (Down: 3, Up: new[] { new Card(Suit.Clubs, 1, true) }),
        };

        for (int col = 0; col < columns.Length; col++)
        {
            float x = area.X + gap + col * (w + gap);
            float y = area.Y + area.Height * 0.05f;
            for (int i = 0; i < columns[col].Down; i++)
            {
                CardRenderer.DrawBack(g, new RectangleF(x, y, w, h));
                y += down;
            }

            foreach (var card in columns[col].Up)
            {
                CardRenderer.DrawFace(g, card, new RectangleF(x, y, w, h));
                y += up;
            }
        }
    }

    private static void DrawBlackjackArt(Graphics g, RectangleF area)
    {
        // An Ace and a King, slightly turned, over a stack of chips.
        float h = area.Height * 0.72f;
        float w = h / 1.4f;
        if (w * 1.7f > area.Width)
        {
            w = area.Width / 1.7f;
            h = w * 1.4f;
        }

        float cx = area.X + area.Width / 2f;
        float cy = area.Y + area.Height * 0.45f;
        DrawTurnedCard(g, new Card(Suit.Spades, 1, true), cx - w * 0.3f, cy, w, h, -10f);
        DrawTurnedCard(g, new Card(Suit.Hearts, 13, true), cx + w * 0.3f, cy, w, h, 10f);

        float chip = w * 0.45f;
        var colors = new[] { Color.FromArgb(190, 30, 40), Color.FromArgb(30, 130, 70), Color.FromArgb(30, 30, 34) };
        for (int i = 0; i < colors.Length; i++)
        {
            var r = new RectangleF(area.Right - chip * 1.25f, area.Bottom - chip * 1.15f - i * chip * 0.16f, chip, chip * 0.82f);
            using var fill = new SolidBrush(colors[i]);
            g.FillEllipse(fill, r);
            using var pen = new Pen(Color.White, Math.Max(2f, chip * 0.07f)) { DashStyle = DashStyle.Dash };
            g.DrawEllipse(pen, RectangleF.Inflate(r, -chip * 0.06f, -chip * 0.06f));
        }
    }

    private static void DrawTurnedCard(Graphics g, Card card, float cx, float cy, float w, float h, float angle)
    {
        var state = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(angle);
        var rect = new RectangleF(-w / 2f, -h / 2f, w, h);
        CardRenderer.DrawShadow(g, rect);
        CardRenderer.DrawFace(g, card, rect);
        g.Restore(state);
    }

    /// <summary>A clickable panel showing a picture of a game, its name and a short description.</summary>
    private sealed class GameTile : Control
    {
        private readonly string _title;
        private readonly string _subtitle;
        private readonly Action<Graphics, RectangleF> _drawArt;
        private bool _hover;

        public GameTile(string title, string subtitle, Action<Graphics, RectangleF> drawArt)
        {
            _title = title;
            _subtitle = subtitle;
            _drawArt = drawArt;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            AccessibleName = title;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            var r = new RectangleF(3, 3, Width - 7, Height - 7);
            using var path = RoundedRect(r, 18);
            using (var fill = new SolidBrush(_hover ? Color.FromArgb(90, 0, 0, 0) : Color.FromArgb(55, 0, 0, 0)))
            {
                g.FillPath(fill, path);
            }

            using (var pen = new Pen(_hover ? Color.FromArgb(255, 230, 160) : Color.FromArgb(150, 255, 255, 255), _hover ? 4f : 2f))
            {
                g.DrawPath(pen, path);
            }

            float textArea = Math.Max(60f, Height * 0.22f);
            var art = new RectangleF(r.X + 16, r.Y + 16, r.Width - 32, r.Height - textArea - 24);
            var clip = g.Save();
            g.SetClip(path);
            _drawArt(g, art);
            g.Restore(clip);

            using var titleFont = new Font("Segoe UI", Math.Max(18f, textArea * 0.38f), FontStyle.Bold, GraphicsUnit.Pixel);
            using var subFont = new Font("Segoe UI", Math.Max(11f, textArea * 0.2f), FontStyle.Regular, GraphicsUnit.Pixel);
            using var white = new SolidBrush(Color.White);
            using var soft = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
            float ty = r.Bottom - textArea;
            var ts = g.MeasureString(_title, titleFont);
            g.DrawString(_title, titleFont, white, r.X + (r.Width - ts.Width) / 2f, ty);
            var ss = g.MeasureString(_subtitle, subFont);
            g.DrawString(_subtitle, subFont, soft, r.X + (r.Width - ss.Width) / 2f, ty + ts.Height * 0.95f);
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
