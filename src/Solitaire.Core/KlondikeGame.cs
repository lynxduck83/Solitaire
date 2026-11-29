namespace Solitaire.Core;

/// <summary>
/// The complete rules and state of a game of Klondike solitaire.
/// This class knows nothing about the user interface, so it can be tested on its own.
/// </summary>
public sealed class KlondikeGame
{
    public const int TableauCount = 7;
    public const int FoundationCount = 4;

    private readonly List<Card> _stock = new();
    private readonly List<Card> _waste = new();
    private readonly List<Card>[] _foundations;
    private readonly List<Card>[] _tableau;
    private readonly Stack<Snapshot> _undo = new();
    private int _drawCount;

    public KlondikeGame(int drawCount = 1, int? seed = null)
    {
        _foundations = Enumerable.Range(0, FoundationCount).Select(_ => new List<Card>()).ToArray();
        _tableau = Enumerable.Range(0, TableauCount).Select(_ => new List<Card>()).ToArray();
        DrawCount = drawCount;
        NewGame(seed);
    }

    /// <summary>How many cards are turned from the stock at a time: 1 or 3.</summary>
    public int DrawCount
    {
        get => _drawCount;
        set
        {
            if (value != 1 && value != 3)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Draw count must be 1 or 3.");
            }

            _drawCount = value;
        }
    }

    public int Moves { get; private set; }

    public int Score { get; private set; }

    public IReadOnlyList<Card> Stock => _stock;

    public IReadOnlyList<Card> Waste => _waste;

    public IReadOnlyList<IReadOnlyList<Card>> Foundations => _foundations;

    public IReadOnlyList<IReadOnlyList<Card>> Tableau => _tableau;

    public bool CanUndo => _undo.Count > 0;

    public bool IsWon => _foundations.All(f => f.Count == 13);

    /// <summary>True once every remaining card is face up and nothing is left in the stock or waste.</summary>
    public bool CanAutoComplete =>
        !IsWon && _stock.Count == 0 && _waste.Count == 0 && _tableau.All(p => p.All(c => c.FaceUp));

    /// <summary>Raised after any change to the game state.</summary>
    public event EventHandler? Changed;

    // Internal access for unit tests.
    internal List<Card> StockList => _stock;

    internal List<Card> WasteList => _waste;

    internal List<Card>[] FoundationLists => _foundations;

    internal List<Card>[] TableauLists => _tableau;

    public IReadOnlyList<Card> GetPile(PileId pile) => GetList(pile);

    /// <summary>Shuffles and deals a fresh game.</summary>
    public void NewGame(int? seed = null)
    {
        var random = seed.HasValue ? new Random(seed.Value) : new Random();
        var deck = Deck.CreateShuffled(random);

        _stock.Clear();
        _waste.Clear();
        foreach (var f in _foundations)
        {
            f.Clear();
        }

        foreach (var t in _tableau)
        {
            t.Clear();
        }

        // Deal like a person would: one card to each column per pass, starting one column further right each pass.
        int next = 0;
        for (int row = 0; row < TableauCount; row++)
        {
            for (int col = row; col < TableauCount; col++)
            {
                var card = deck[next++];
                card.FaceUp = col == row;
                _tableau[col].Add(card);
            }
        }

        for (; next < deck.Count; next++)
        {
            deck[next].FaceUp = false;
            _stock.Add(deck[next]);
        }

        Moves = 0;
        Score = 0;
        _undo.Clear();
        OnChanged();
    }

    /// <summary>
    /// Turns cards from the stock to the waste, or turns the waste back over when the stock is empty.
    /// Returns false if both are empty.
    /// </summary>
    public bool DrawFromStock()
    {
        if (_stock.Count == 0 && _waste.Count == 0)
        {
            return false;
        }

        SaveUndo();
        if (_stock.Count == 0)
        {
            // Turn the waste over: the first card that was drawn becomes the top of the stock again.
            for (int i = _waste.Count - 1; i >= 0; i--)
            {
                _waste[i].FaceUp = false;
                _stock.Add(_waste[i]);
            }

            _waste.Clear();
            if (DrawCount == 1)
            {
                AddScore(-100);
            }
        }
        else
        {
            int count = Math.Min(DrawCount, _stock.Count);
            for (int i = 0; i < count; i++)
            {
                var card = _stock[^1];
                _stock.RemoveAt(_stock.Count - 1);
                card.FaceUp = true;
                _waste.Add(card);
            }
        }

        Moves++;
        OnChanged();
        return true;
    }

    /// <summary>Whether the card at <paramref name="index"/> (and everything on top of it) can be picked up.</summary>
    public bool CanPickUp(PileId from, int index)
    {
        var pile = GetList(from);
        if (index < 0 || index >= pile.Count || !pile[index].FaceUp)
        {
            return false;
        }

        switch (from.Kind)
        {
            case PileKind.Waste:
            case PileKind.Foundation:
                return index == pile.Count - 1;
            case PileKind.Tableau:
                for (int i = index; i < pile.Count - 1; i++)
                {
                    if (!FitsOnTableau(pile[i + 1], pile[i]))
                    {
                        return false;
                    }
                }

                return true;
            default:
                return false;
        }
    }

    /// <summary>Whether a run starting with <paramref name="card"/> and <paramref name="count"/> cards long can go on <paramref name="to"/>.</summary>
    public bool CanDrop(Card card, int count, PileId to)
    {
        var target = GetList(to);
        switch (to.Kind)
        {
            case PileKind.Foundation:
                if (count != 1)
                {
                    return false;
                }

                return target.Count == 0
                    ? card.Rank == 1
                    : target[^1].Suit == card.Suit && target[^1].Rank + 1 == card.Rank;
            case PileKind.Tableau:
                return target.Count == 0
                    ? card.Rank == 13
                    : target[^1].FaceUp && FitsOnTableau(card, target[^1]);
            default:
                return false;
        }
    }

    public bool CanMove(PileId from, int index, PileId to)
    {
        if (from == to || !CanPickUp(from, index))
        {
            return false;
        }

        var pile = GetList(from);
        return CanDrop(pile[index], pile.Count - index, to);
    }

    /// <summary>Moves the card at <paramref name="index"/> and everything above it onto another pile.</summary>
    public bool TryMove(PileId from, int index, PileId to)
    {
        if (!CanMove(from, index, to))
        {
            return false;
        }

        SaveUndo();
        var source = GetList(from);
        var moving = source.GetRange(index, source.Count - index);
        source.RemoveRange(index, moving.Count);
        GetList(to).AddRange(moving);

        AddScore((from.Kind, to.Kind) switch
        {
            (PileKind.Waste, PileKind.Tableau) => 5,
            (PileKind.Waste, PileKind.Foundation) => 10,
            (PileKind.Tableau, PileKind.Foundation) => 10,
            (PileKind.Foundation, PileKind.Tableau) => -15,
            _ => 0,
        });

        // Reveal the card that was underneath.
        if (from.Kind == PileKind.Tableau && source.Count > 0 && !source[^1].FaceUp)
        {
            source[^1].FaceUp = true;
            AddScore(5);
        }

        Moves++;
        OnChanged();
        return true;
    }

    /// <summary>Finds a foundation that will accept the top card of <paramref name="from"/>, if any.</summary>
    public PileId? FindFoundationFor(PileId from)
    {
        var pile = GetList(from);
        if (pile.Count == 0 || from.Kind == PileKind.Foundation)
        {
            return null;
        }

        for (int i = 0; i < FoundationCount; i++)
        {
            if (CanMove(from, pile.Count - 1, PileId.Foundation(i)))
            {
                return PileId.Foundation(i);
            }
        }

        return null;
    }

    /// <summary>Sends the top card of <paramref name="from"/> to a foundation if it can go. Used for double-click.</summary>
    public bool TryMoveToFoundation(PileId from)
    {
        var target = FindFoundationFor(from);
        return target.HasValue && TryMove(from, GetList(from).Count - 1, target.Value);
    }

    /// <summary>
    /// Plays one card to a foundation, preferring the lowest rank. Returns false when nothing can move.
    /// Call repeatedly (for example from a timer) to finish a game.
    /// </summary>
    public bool AutoCompleteStep()
    {
        PileId? best = null;
        int bestRank = int.MaxValue;
        var sources = Enumerable.Range(0, TableauCount).Select(PileId.Tableau).Prepend(PileId.Waste);
        foreach (var source in sources)
        {
            var pile = GetList(source);
            if (pile.Count > 0 && pile[^1].Rank < bestRank && FindFoundationFor(source).HasValue)
            {
                best = source;
                bestRank = pile[^1].Rank;
            }
        }

        return best.HasValue && TryMoveToFoundation(best.Value);
    }

    public bool Undo()
    {
        if (_undo.Count == 0)
        {
            return false;
        }

        var snapshot = _undo.Pop();
        Restore(_stock, snapshot.Stock);
        Restore(_waste, snapshot.Waste);
        for (int i = 0; i < FoundationCount; i++)
        {
            Restore(_foundations[i], snapshot.Foundations[i]);
        }

        for (int i = 0; i < TableauCount; i++)
        {
            Restore(_tableau[i], snapshot.Tableau[i]);
        }

        Moves = snapshot.Moves + 1; // undoing still counts as a move
        Score = snapshot.Score;
        OnChanged();
        return true;
    }

    private static bool FitsOnTableau(Card card, Card onto) =>
        card.IsRed != onto.IsRed && onto.Rank == card.Rank + 1;

    private List<Card> GetList(PileId pile) => pile.Kind switch
    {
        PileKind.Stock => _stock,
        PileKind.Waste => _waste,
        PileKind.Foundation => _foundations[pile.Index],
        PileKind.Tableau => _tableau[pile.Index],
        _ => throw new ArgumentOutOfRangeException(nameof(pile)),
    };

    private void AddScore(int amount) => Score = Math.Max(0, Score + amount);

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private void SaveUndo()
    {
        _undo.Push(new Snapshot(
            Capture(_stock),
            Capture(_waste),
            _foundations.Select(Capture).ToArray(),
            _tableau.Select(Capture).ToArray(),
            Moves,
            Score));
    }

    private static CardState[] Capture(List<Card> pile) =>
        pile.Select(c => new CardState(c.Suit, c.Rank, c.FaceUp)).ToArray();

    private static void Restore(List<Card> pile, CardState[] states)
    {
        pile.Clear();
        pile.AddRange(states.Select(s => new Card(s.Suit, s.Rank, s.FaceUp)));
    }

    private readonly record struct CardState(Suit Suit, int Rank, bool FaceUp);

    private sealed record Snapshot(
        CardState[] Stock,
        CardState[] Waste,
        CardState[][] Foundations,
        CardState[][] Tableau,
        int Moves,
        int Score);
}
