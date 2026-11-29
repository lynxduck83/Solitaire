using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Solitaire.Core;

namespace Solitaire;

/// <summary>
/// The green table. Lays out the piles, paints the cards, and turns mouse input
/// (click, double-click, drag and drop) into moves on a <see cref="KlondikeGame"/>.
/// </summary>
public sealed class BoardView : Control
{
    private const float CardAspect = 1.4f;

    private readonly System.Windows.Forms.Timer _autoCompleteTimer = new() { Interval = 70 };
    private KlondikeGame? _game;

    // Layout, recalculated whenever the size changes.
    private float _cardWidth;
    private float _cardHeight;
    private float _gap;
    private float _left;
    private float _top;
    private float _tableauTop;

    // Mouse state.
    private PileId? _pressPile;
    private int _pressIndex;
    private Point _pressPoint;
    private bool _dragging;
    private PointF _dragOffset;
    private Point _dragPoint;
    private PileId? _dropTarget;

    public BoardView()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        DoubleBuffered = true;
        BackColor = Color.FromArgb(18, 110, 56);
        _autoCompleteTimer.Tick += AutoCompleteTimer_Tick;
    }

    /// <summary>Raised once when every card has reached the foundations.</summary>
    public event EventHandler? GameWon;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KlondikeGame? Game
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

            CancelDrag();
            Invalidate();
        }
    }

    /// <summary>Starts moving every remaining card to the foundations, one at a time.</summary>
    public void StartAutoComplete()
    {
        if (_game?.CanAutoComplete == true)
        {
            CancelDrag();
            _autoCompleteTimer.Start();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _autoCompleteTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        CalculateLayout();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        CalculateLayout();
        PaintFelt(g);
        if (_game == null || _cardWidth <= 0)
        {
            return;
        }

        PaintStock(g);
        PaintWaste(g);
        for (int i = 0; i < KlondikeGame.FoundationCount; i++)
        {
            PaintFoundation(g, i);
        }

        for (int i = 0; i < KlondikeGame.TableauCount; i++)
        {
            PaintTableau(g, i);
        }

        if (_dropTarget.HasValue)
        {
            CardRenderer.DrawHighlight(g, GetDropRect(_dropTarget.Value));
        }

        if (_dragging && _pressPile.HasValue)
        {
            PaintDraggedCards(g);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_game == null || e.Button != MouseButtons.Left || _autoCompleteTimer.Enabled)
        {
            return;
        }

        var hit = HitTest(e.Location);
        if (hit == null)
        {
            return;
        }

        var (pile, index) = hit.Value;
        if (pile.Kind == PileKind.Stock)
        {
            _game.DrawFromStock();
            return;
        }

        if (e.Clicks >= 2)
        {
            // Double-click: send the top card home if it can go.
            CancelDrag();
            if (index == _game.GetPile(pile).Count - 1)
            {
                _game.TryMoveToFoundation(pile);
            }

            return;
        }

        if (_game.CanPickUp(pile, index))
        {
            _pressPile = pile;
            _pressIndex = index;
            _pressPoint = e.Location;
            var rect = GetCardRect(pile, index);
            _dragOffset = new PointF(e.X - rect.X, e.Y - rect.Y);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_pressPile.HasValue)
        {
            return;
        }

        if (!_dragging)
        {
            var dragSize = SystemInformation.DragSize;
            if (Math.Abs(e.X - _pressPoint.X) < dragSize.Width && Math.Abs(e.Y - _pressPoint.Y) < dragSize.Height)
            {
                return;
            }

            _dragging = true;
            Capture = true;
        }

        _dragPoint = e.Location;
        _dropTarget = FindDropTarget();
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_dragging && _pressPile.HasValue && _game != null)
        {
            var from = _pressPile.Value;
            var index = _pressIndex;
            var target = FindDropTarget();
            CancelDrag();
            if (target.HasValue)
            {
                _game.TryMove(from, index, target.Value);
            }
        }
        else
        {
            CancelDrag();
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && _dragging)
        {
            CancelDrag();
        }
    }

    private void Game_Changed(object? sender, EventArgs e)
    {
        CancelDrag();
        Invalidate();

        if (_game == null)
        {
            return;
        }

        if (_game.IsWon)
        {
            _autoCompleteTimer.Stop();
            // Let the final card paint before announcing the win.
            BeginInvoke(new Action(() => GameWon?.Invoke(this, EventArgs.Empty)));
        }
        else if (!_game.CanAutoComplete)
        {
            // e.g. a new game was started, or an undo, while auto complete was running.
            _autoCompleteTimer.Stop();
        }
        else if (!_autoCompleteTimer.Enabled)
        {
            _autoCompleteTimer.Start();
        }
    }

    private void AutoCompleteTimer_Tick(object? sender, EventArgs e)
    {
        if (_game == null || !_game.AutoCompleteStep())
        {
            _autoCompleteTimer.Stop();
        }
    }

    private void CancelDrag()
    {
        bool wasActive = _pressPile.HasValue || _dragging;
        _pressPile = null;
        _dropTarget = null;
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
        }

        if (wasActive)
        {
            Invalidate();
        }
    }

    // ---------------------------------------------------------------- layout

    private void CalculateLayout()
    {
        var size = ClientSize;
        if (size.Width <= 0 || size.Height <= 0)
        {
            _cardWidth = 0;
            return;
        }

        _gap = Math.Max(6f, size.Width / 60f);
        _cardWidth = (size.Width - _gap * 8f) / 7f;
        _cardHeight = _cardWidth * CardAspect;

        // Keep enough height for the top row plus a reasonable tableau.
        float maxHeight = size.Height * 0.3f;
        if (_cardHeight > maxHeight)
        {
            _cardHeight = maxHeight;
            _cardWidth = _cardHeight / CardAspect;
        }

        float rowWidth = _cardWidth * 7f + _gap * 6f;
        _left = (size.Width - rowWidth) / 2f;
        _top = _gap;
        _tableauTop = _top + _cardHeight + _gap * 1.5f;
    }

    private float ColumnX(int column) => _left + column * (_cardWidth + _gap);

    private RectangleF CardAt(float x, float y) => new(x, y, _cardWidth, _cardHeight);

    /// <summary>The rectangle of the bottom card position of a pile.</summary>
    private RectangleF GetPileRect(PileId pile) => pile.Kind switch
    {
        PileKind.Stock => CardAt(ColumnX(0), _top),
        PileKind.Waste => CardAt(ColumnX(1), _top),
        PileKind.Foundation => CardAt(ColumnX(3 + pile.Index), _top),
        _ => CardAt(ColumnX(pile.Index), _tableauTop),
    };

    private RectangleF GetCardRect(PileId pile, int index)
    {
        var baseRect = GetPileRect(pile);
        switch (pile.Kind)
        {
            case PileKind.Waste:
            {
                int count = _game!.Waste.Count;
                int fanned = _game.DrawCount == 3 ? Math.Min(3, count) : 1;
                int position = index - (count - fanned);
                if (position > 0)
                {
                    baseRect.Offset(position * _cardWidth * 0.22f, 0);
                }

                return baseRect;
            }

            case PileKind.Tableau:
            {
                var (down, up) = TableauOffsets(pile.Index);
                var cards = _game!.Tableau[pile.Index];
                float y = baseRect.Y;
                for (int i = 0; i < index && i < cards.Count; i++)
                {
                    y += cards[i].FaceUp ? up : down;
                }

                baseRect.Y = y;
                return baseRect;
            }

            default:
                return baseRect;
        }
    }

    /// <summary>Vertical spacing for face-down and face-up cards, squeezed if a column would run off the bottom.</summary>
    private (float Down, float Up) TableauOffsets(int column)
    {
        float down = _cardHeight * 0.12f;
        float up = _cardHeight * 0.26f;
        var cards = _game!.Tableau[column];
        if (cards.Count <= 1)
        {
            return (down, up);
        }

        float needed = 0;
        for (int i = 0; i < cards.Count - 1; i++)
        {
            needed += cards[i].FaceUp ? up : down;
        }

        float available = ClientSize.Height - _tableauTop - _cardHeight - _gap;
        if (needed > available && available > 0)
        {
            float scale = available / needed;
            down *= scale;
            up *= scale;
        }

        return (down, up);
    }

    /// <summary>Finds which pile and card is under a point. Index is -1 for an empty pile.</summary>
    private (PileId Pile, int Index)? HitTest(Point p)
    {
        if (_game == null)
        {
            return null;
        }

        for (int col = 0; col < KlondikeGame.TableauCount; col++)
        {
            var pile = PileId.Tableau(col);
            var cards = _game.Tableau[col];
            for (int i = cards.Count - 1; i >= 0; i--)
            {
                if (GetCardRect(pile, i).Contains(p))
                {
                    return (pile, i);
                }
            }

            if (cards.Count == 0 && GetPileRect(pile).Contains(p))
            {
                return (pile, -1);
            }
        }

        if (GetPileRect(PileId.Stock).Contains(p))
        {
            return (PileId.Stock, _game.Stock.Count - 1);
        }

        if (_game.Waste.Count > 0 && GetCardRect(PileId.Waste, _game.Waste.Count - 1).Contains(p))
        {
            return (PileId.Waste, _game.Waste.Count - 1);
        }

        for (int i = 0; i < KlondikeGame.FoundationCount; i++)
        {
            var pile = PileId.Foundation(i);
            if (GetPileRect(pile).Contains(p))
            {
                return (pile, _game.Foundations[i].Count - 1);
            }
        }

        return null;
    }

    private RectangleF DraggedRect() => CardAt(_dragPoint.X - _dragOffset.X, _dragPoint.Y - _dragOffset.Y);

    /// <summary>The legal pile that overlaps the dragged card the most.</summary>
    private PileId? FindDropTarget()
    {
        if (_game == null || !_pressPile.HasValue)
        {
            return null;
        }

        var dragged = DraggedRect();
        PileId? best = null;
        float bestArea = 0;

        var candidates = Enumerable.Range(0, KlondikeGame.FoundationCount).Select(PileId.Foundation)
            .Concat(Enumerable.Range(0, KlondikeGame.TableauCount).Select(PileId.Tableau));
        foreach (var pile in candidates)
        {
            if (!_game.CanMove(_pressPile.Value, _pressIndex, pile))
            {
                continue;
            }

            var target = GetDropRect(pile);
            var overlap = RectangleF.Intersect(dragged, target);
            float area = overlap.Width * overlap.Height;
            if (area > bestArea)
            {
                bestArea = area;
                best = pile;
            }
        }

        return best;
    }

    /// <summary>Where a dropped card would land: the top card of the pile, or the empty slot.</summary>
    private RectangleF GetDropRect(PileId pile)
    {
        int count = _game!.GetPile(pile).Count;
        return count == 0 ? GetPileRect(pile) : GetCardRect(pile, count - 1);
    }

    // ---------------------------------------------------------------- painting

    private void PaintFelt(Graphics g)
    {
        var rect = ClientRectangle;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        using var brush = new LinearGradientBrush(rect, Color.FromArgb(28, 128, 66), Color.FromArgb(10, 78, 40), LinearGradientMode.Vertical);
        g.FillRectangle(brush, rect);
    }

    private bool IsBeingDragged(PileId pile, int index) =>
        _dragging && _pressPile == pile && index >= _pressIndex;

    private void PaintStock(Graphics g)
    {
        var rect = GetPileRect(PileId.Stock);
        int count = _game!.Stock.Count;
        if (count == 0)
        {
            // A circular arrow means "click to turn the waste over".
            CardRenderer.DrawPlaceholder(g, rect, _game.Waste.Count > 0 ? "↻" : null);
            return;
        }

        // A little thickness so a full stock looks like a stack.
        int layers = Math.Min(3, (count + 7) / 8);
        for (int i = layers - 1; i > 0; i--)
        {
            var layer = rect;
            layer.Offset(i * 1.5f, i * 1.5f);
            CardRenderer.DrawBack(g, layer);
        }

        CardRenderer.DrawBack(g, rect);
    }

    private void PaintWaste(Graphics g)
    {
        var waste = _game!.Waste;
        if (waste.Count == 0)
        {
            CardRenderer.DrawPlaceholder(g, GetPileRect(PileId.Waste), null);
            return;
        }

        // Draw the card underneath the fanned ones too, so it shows while the top card is dragged.
        int fanned = _game.DrawCount == 3 ? Math.Min(3, waste.Count) : 1;
        int first = Math.Max(0, waste.Count - fanned - 1);
        for (int i = first; i < waste.Count; i++)
        {
            if (!IsBeingDragged(PileId.Waste, i))
            {
                CardRenderer.DrawFace(g, waste[i], GetCardRect(PileId.Waste, i));
            }
        }
    }

    private void PaintFoundation(Graphics g, int index)
    {
        var pile = PileId.Foundation(index);
        var cards = _game!.Foundations[index];
        var rect = GetPileRect(pile);
        CardRenderer.DrawPlaceholder(g, rect, "A");

        for (int i = Math.Max(0, cards.Count - 2); i < cards.Count; i++)
        {
            if (!IsBeingDragged(pile, i))
            {
                CardRenderer.DrawFace(g, cards[i], rect);
            }
        }
    }

    private void PaintTableau(Graphics g, int column)
    {
        var pile = PileId.Tableau(column);
        var cards = _game!.Tableau[column];
        if (cards.Count == 0)
        {
            CardRenderer.DrawPlaceholder(g, GetPileRect(pile), "K");
            return;
        }

        for (int i = 0; i < cards.Count; i++)
        {
            if (IsBeingDragged(pile, i))
            {
                break;
            }

            var rect = GetCardRect(pile, i);
            if (cards[i].FaceUp)
            {
                CardRenderer.DrawFace(g, cards[i], rect);
            }
            else
            {
                CardRenderer.DrawBack(g, rect);
            }
        }
    }

    private void PaintDraggedCards(Graphics g)
    {
        var pile = _pressPile!.Value;
        var cards = _game!.GetPile(pile);
        var origin = DraggedRect();
        var baseRect = GetCardRect(pile, _pressIndex);

        for (int i = _pressIndex; i < cards.Count; i++)
        {
            var rect = GetCardRect(pile, i);
            rect.Offset(origin.X - baseRect.X, origin.Y - baseRect.Y);
            if (i == _pressIndex)
            {
                CardRenderer.DrawShadow(g, rect);
            }

            CardRenderer.DrawFace(g, cards[i], rect);
        }
    }
}
