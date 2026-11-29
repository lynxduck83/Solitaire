namespace Solitaire.Core;

public static class Deck
{
    /// <summary>Creates a standard 52-card deck, face down, in suit/rank order.</summary>
    public static List<Card> CreateOrdered()
    {
        var cards = new List<Card>(52);
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            for (int rank = 1; rank <= 13; rank++)
            {
                cards.Add(new Card(suit, rank));
            }
        }

        return cards;
    }

    /// <summary>Creates a 52-card deck shuffled with a Fisher-Yates shuffle.</summary>
    public static List<Card> CreateShuffled(Random random)
    {
        var cards = CreateOrdered();
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }

        return cards;
    }
}
