namespace Solitaire.Core.Blackjack;

public enum HandResult
{
    None,
    Win,
    Blackjack,
    Push,
    Lose,
    Bust,
}

/// <summary>A hand of cards. The player can hold several after splitting; the dealer holds one.</summary>
public sealed class BlackjackHand
{
    private readonly List<Card> _cards = new();

    public IReadOnlyList<Card> Cards => _cards;

    public decimal Bet { get; internal set; }

    public bool IsDoubled { get; internal set; }

    public bool IsFinished { get; internal set; }

    /// <summary>True for hands made by splitting. A split hand's 21 is not a blackjack.</summary>
    public bool IsFromSplit { get; internal set; }

    public HandResult Result { get; internal set; }

    /// <summary>The best total that does not bust, counting Aces as 11 where possible (face-up cards only).</summary>
    public int Value => Evaluate().Total;

    /// <summary>True when an Ace is being counted as 11.</summary>
    public bool IsSoft => Evaluate().Soft;

    public bool IsBust => Value > 21;

    public bool IsBlackjack => !IsFromSplit && _cards.Count == 2 && Value == 21;

    /// <summary>A short label such as "17" or "soft 17".</summary>
    public string ValueText => IsBlackjack ? "Blackjack" : IsSoft ? $"soft {Value}" : Value.ToString();

    public static int CardValue(Card card) => card.Rank switch
    {
        1 => 1,
        >= 10 => 10,
        _ => card.Rank,
    };

    internal void Add(Card card) => _cards.Add(card);

    internal Card RemoveSecond()
    {
        var card = _cards[1];
        _cards.RemoveAt(1);
        return card;
    }

    private (int Total, bool Soft) Evaluate()
    {
        int total = 0;
        bool hasAce = false;
        foreach (var card in _cards)
        {
            if (!card.FaceUp)
            {
                continue;
            }

            total += CardValue(card);
            hasAce |= card.Rank == 1;
        }

        if (hasAce && total + 10 <= 21)
        {
            return (total + 10, true);
        }

        return (total, false);
    }
}
