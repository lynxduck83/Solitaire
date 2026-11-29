namespace Solitaire.Core;

public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades,
}

/// <summary>A single playing card. Rank runs from 1 (Ace) to 13 (King).</summary>
public sealed class Card
{
    public Card(Suit suit, int rank, bool faceUp = false)
    {
        if (rank < 1 || rank > 13)
        {
            throw new ArgumentOutOfRangeException(nameof(rank), "Rank must be between 1 and 13.");
        }

        Suit = suit;
        Rank = rank;
        FaceUp = faceUp;
    }

    public Suit Suit { get; }

    public int Rank { get; }

    public bool FaceUp { get; set; }

    public bool IsRed => Suit is Suit.Diamonds or Suit.Hearts;

    public string RankText => Rank switch
    {
        1 => "A",
        11 => "J",
        12 => "Q",
        13 => "K",
        _ => Rank.ToString(),
    };

    public string SuitSymbol => Suit switch
    {
        Suit.Clubs => "♣",
        Suit.Diamonds => "♦",
        Suit.Hearts => "♥",
        _ => "♠",
    };

    public override string ToString() => $"{RankText}{SuitSymbol}{(FaceUp ? "" : " (down)")}";
}
