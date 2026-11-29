using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Solitaire.Core;
using Solitaire.Core.Blackjack;

namespace Solitaire;

/// <summary>Paints the Blackjack table: the dealer's hand, the player's hand(s), the bet and messages.</summary>
public sealed class BlackjackTableView : Control
{
    private BlackjackGame? _game;

    public BlackjackTableView()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        DoubleBuffered = true;
        BackColor = Color.FromArgb(14, 96, 60);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BlackjackGame? Game
    {
        get => _game;
        set
        {
            if (_game != null)
            {
                _game.Changed -= Game_Changed;
            }

            _game = value;
            if (_game != null)
            {
                _game.Changed += Game_Changed;
            }

            Invalidate();
        }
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

        PaintFelt(g, bounds);
        if (_game == null)
        {
            return;
        }

        float cardHeight = Math.Min(bounds.Height * 0.27f, bounds.Width / 6.5f * 1.4f);
        float cardWidth = cardHeight / 1.4f;
        float fan = cardWidth * 0.34f;

        using var labelFont = new Font("Segoe UI", Math.Max(9f, cardHeight * 0.1f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var smallFont = new Font("Segoe UI", Math.Max(8f, cardHeight * 0.085f), FontStyle.Regular, GraphicsUnit.Pixel);
        using var white = new SolidBrush(Color.White);
        using var soft = new SolidBrush(Color.FromArgb(190, 255, 255, 255));

        // Dealer.
        float dealerY = bounds.Height * 0.08f;
        var dealer = _game.Dealer;
        string dealerLabel = dealer.Cards.Count == 0 ? "DEALER" : $"DEALER  {dealer.ValueText}";
        DrawCenteredText(g, dealerLabel, labelFont, white, bounds.Width / 2f, dealerY - labelFont.Height * 0.2f);
        PaintHand(g, dealer, bounds.Width / 2f, dealerY + labelFont.Height, cardWidth, cardHeight, fan);

        // House rules printed on the felt.
        float middle = dealerY + labelFont.Height + cardHeight + (bounds.Height * 0.06f);
        using (var feltInk = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
        {
            DrawCenteredText(g, "BLACKJACK PAYS 3 TO 2  •  DEALER STANDS ON ALL 17s", smallFont, feltInk, bounds.Width / 2f, middle);
        }

        // Round result or prompt.
        string? message = _game.Message;
        if (message == null && _game.Phase == BlackjackPhase.Betting)
        {
            message = "Choose your bet, then press Deal.";
        }

        if (_game.ShuffledThisRound && _game.Phase == BlackjackPhase.PlayerTurn)
        {
            message = "The shoe was shuffled.";
        }

        if (message != null)
        {
            DrawPill(g, message, labelFont, bounds.Width / 2f, middle + smallFont.Height * 2f, _game.LastRoundNet);
        }

        // Player hands, side by side.
        float playerY = bounds.Height - cardHeight - labelFont.Height * 4f;
        var hands = _game.PlayerHands;
        if (hands.Count == 0)
        {
            PaintBetSpot(g, bounds.Width / 2f, playerY + cardHeight / 2f, cardWidth, _game.CurrentBet, smallFont);
        }
        else
        {
            float[] widths = hands.Select(h => cardWidth + fan * Math.Max(0, h.Cards.Count - 1)).ToArray();
            float spacing = cardWidth * 0.5f;
            float total = widths.Sum() + spacing * (hands.Count - 1);
            float x = (bounds.Width - total) / 2f;
            for (int i = 0; i < hands.Count; i++)
            {
                var hand = hands[i];
                float center = x + widths[i] / 2f;
                bool active = _game.ActiveHand == hand;
                if (active)
                {
                    var glow = new RectangleF(x - 6, playerY - 6, widths[i] + 12, cardHeight + 12);
                    using var path = Rounded(glow, cardWidth * 0.1f);
                    using var pen = new Pen(Color.FromArgb(240, 255, 215, 64), Math.Max(2f, cardWidth * 0.04f));
                    g.DrawPath(pen, path);
                }

                PaintHand(g, hand, center, playerY, cardWidth, cardHeight, fan);

                string info = $"{hand.ValueText}   •   Bet ${hand.Bet:0.##}{(hand.IsDoubled ? " (doubled)" : "")}";
                DrawCenteredText(g, info, smallFont, active ? white : soft, center, playerY + cardHeight + smallFont.Height * 0.4f);

                if (hand.Result != HandResult.None)
                {
                    PaintResultBadge(g, hand.Result, labelFont, center, playerY + cardHeight * 0.45f);
                }

                x += widths[i] + spacing;
            }
        }

        // Bankroll in the corner.
        using var bankFont = new Font("Segoe UI", Math.Max(10f, cardHeight * 0.11f), FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString($"Bankroll  ${_game.Bankroll:#,0.##}", bankFont, white, bounds.Width * 0.02f, bounds.Height - bankFont.Height * 1.4f);
        if (_game.CanChangeBet)
        {
            var betText = $"Next bet  ${_game.CurrentBet:#,0.##}";
            var size = g.MeasureString(betText, bankFont);
            g.DrawString(betText, bankFont, white, bounds.Width * 0.98f - size.Width, bounds.Height - bankFont.Height * 1.4f);
        }
    }

    private void Game_Changed(object? sender, EventArgs e) => Invalidate();

    private static void PaintFelt(Graphics g, Rectangle bounds)
    {
        using var brush = new LinearGradientBrush(bounds, Color.FromArgb(22, 118, 74), Color.FromArgb(8, 70, 44), LinearGradientMode.Vertical);
        g.FillRectangle(brush, bounds);

        // A wide arc like the edge of a real table.
        float w = bounds.Width * 1.1f;
        var arc = new RectangleF((bounds.Width - w) / 2f, -bounds.Height * 0.9f, w, bounds.Height * 1.55f);
        using var pen = new Pen(Color.FromArgb(45, 255, 230, 160), Math.Max(2f, bounds.Width / 300f));
        g.DrawArc(pen, arc, 20, 140);
    }

    private static void PaintHand(Graphics g, BlackjackHand hand, float centerX, float top, float w, float h, float fan)
    {
        int count = hand.Cards.Count;
        if (count == 0)
        {
            return;
        }

        float width = w + fan * (count - 1);
        float x = centerX - width / 2f;
        for (int i = 0; i < count; i++)
        {
            var rect = new RectangleF(x + i * fan, top, w, h);
            if (i == 0)
            {
                CardRenderer.DrawShadow(g, rect);
            }

            if (hand.Cards[i].FaceUp)
            {
                CardRenderer.DrawFace(g, hand.Cards[i], rect);
            }
            else
            {
                CardRenderer.DrawBack(g, rect);
            }
        }
    }

    private static void PaintBetSpot(Graphics g, float cx, float cy, float cardWidth, decimal bet, Font font)
    {
        float d = cardWidth * 1.1f;
        var circle = new RectangleF(cx - d / 2f, cy - d / 2f, d, d);
        using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255), 2f) { DashStyle = DashStyle.Dash })
        {
            g.DrawEllipse(pen, circle);
        }

        if (bet <= 0)
        {
            using var ink = new SolidBrush(Color.FromArgb(140, 255, 255, 255));
            DrawCenteredText(g, "BET", font, ink, cx, cy - font.Height / 2f);
            return;
        }

        // A small stack of chips, one per "colour" of the amount.
        float chip = d * 0.62f;
        int layers = bet >= 100 ? 3 : bet >= 25 ? 2 : 1;
        for (int i = 0; i < layers; i++)
        {
            var r = new RectangleF(cx - chip / 2f, cy - chip / 2f - i * chip * 0.12f, chip, chip);
            DrawChip(g, r, bet >= 100 && i == layers - 1 ? Color.FromArgb(30, 30, 34) : bet >= 25 && i >= layers - 2 ? Color.FromArgb(30, 130, 70) : Color.FromArgb(190, 30, 40));
        }

        using var white = new SolidBrush(Color.White);
        float topChipY = cy - (layers - 1) * chip * 0.12f;
        DrawCenteredText(g, $"${bet:0.##}", font, white, cx, topChipY - font.Height / 2f);
    }

    private static void DrawChip(Graphics g, RectangleF r, Color color)
    {
        using (var fill = new SolidBrush(color))
        {
            g.FillEllipse(fill, r);
        }

        using var edge = new Pen(Color.White, Math.Max(2f, r.Width * 0.08f)) { DashStyle = DashStyle.Dash };
        var inner = RectangleF.Inflate(r, -r.Width * 0.06f, -r.Width * 0.06f);
        g.DrawEllipse(edge, inner);
        using var rim = new Pen(Color.FromArgb(80, 0, 0, 0), 1f);
        g.DrawEllipse(rim, r);
    }

    private static void PaintResultBadge(Graphics g, HandResult result, Font font, float cx, float cy)
    {
        var (text, color) = result switch
        {
            HandResult.Blackjack => ("BLACKJACK", Color.FromArgb(214, 160, 30)),
            HandResult.Win => ("WIN", Color.FromArgb(40, 150, 80)),
            HandResult.Push => ("PUSH", Color.FromArgb(90, 100, 120)),
            HandResult.Bust => ("BUST", Color.FromArgb(180, 40, 40)),
            _ => ("LOSE", Color.FromArgb(150, 40, 40)),
        };

        var size = g.MeasureString(text, font);
        var rect = new RectangleF(cx - size.Width / 2f - 8, cy - size.Height / 2f - 2, size.Width + 16, size.Height + 4);
        using var path = Rounded(rect, rect.Height / 2f);
        using (var fill = new SolidBrush(Color.FromArgb(230, color)))
        {
            g.FillPath(fill, path);
        }

        using var pen = new Pen(Color.White, 1.5f);
        g.DrawPath(pen, path);
        using var white = new SolidBrush(Color.White);
        g.DrawString(text, font, white, rect.X + 8, rect.Y + 2);
    }

    private static void DrawPill(Graphics g, string text, Font font, float cx, float top, decimal net)
    {
        var size = g.MeasureString(text, font);
        var rect = new RectangleF(cx - size.Width / 2f - 14, top, size.Width + 28, size.Height + 8);
        using var path = Rounded(rect, rect.Height / 2f);
        var color = net > 0 ? Color.FromArgb(200, 20, 90, 40) : net < 0 ? Color.FromArgb(200, 110, 20, 20) : Color.FromArgb(160, 0, 0, 0);
        using (var fill = new SolidBrush(color))
        {
            g.FillPath(fill, path);
        }

        using var white = new SolidBrush(Color.White);
        g.DrawString(text, font, white, rect.X + 14, rect.Y + 4);
    }

    private static void DrawCenteredText(Graphics g, string text, Font font, Brush brush, float cx, float top)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, cx - size.Width / 2f, top);
    }

    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
