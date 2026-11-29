namespace Solitaire.Core.Blackjack;

/// <summary>A dealing shoe holding one or more shuffled decks.</summary>
public sealed class Shoe
{
    private readonly List<Card> _cards = new();
    private readonly Random? _random;
    private readonly int _decks;

    /// <summary>Creates a shoe of <paramref name="decks"/> shuffled decks that reshuffles when it runs low.</summary>
    public Shoe(int decks = 6, Random? random = null)
    {
        if (decks < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(decks));
        }

        _decks = decks;
        _random = random ?? new Random();
        Shuffle();
    }

    private Shoe(IEnumerable<Card> stackedOrder)
    {
        _cards.AddRange(stackedOrder);
        _cards.Reverse(); // the first card given is the first card dealt
    }

    /// <summary>A shoe that deals exactly these cards in this order and never reshuffles. Useful for tests.</summary>
    public static Shoe Stacked(IEnumerable<Card> order) => new(order);

    public int Remaining => _cards.Count;

    /// <summary>True when about a quarter of the shoe is left, so it should be reshuffled before the next round.</summary>
    public bool NeedsShuffle => _random != null && _cards.Count < _decks * 52 / 4;

    public void Shuffle()
    {
        if (_random == null)
        {
            return;
        }

        _cards.Clear();
        for (int d = 0; d < _decks; d++)
        {
            _cards.AddRange(Deck.CreateShuffled(_random));
        }

        // Shuffle the decks together as well.
        for (int i = _cards.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
        }
    }

    public Card Draw(bool faceUp = true)
    {
        if (_cards.Count == 0)
        {
            if (_random == null)
            {
                throw new InvalidOperationException("The stacked shoe is empty.");
            }

            Shuffle();
        }

        var card = _cards[^1];
        _cards.RemoveAt(_cards.Count - 1);
        card.FaceUp = faceUp;
        return card;
    }
}
