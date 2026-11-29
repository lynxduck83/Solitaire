using Solitaire.Core;

namespace Solitaire.Core.Tests;

public class KlondikeGameTests
{
    private static KlondikeGame EmptyGame(int drawCount = 1)
    {
        var game = new KlondikeGame(drawCount, seed: 1);
        game.StockList.Clear();
        game.WasteList.Clear();
        foreach (var f in game.FoundationLists) f.Clear();
        foreach (var t in game.TableauLists) t.Clear();
        return game;
    }

    private static Card Up(Suit suit, int rank) => new(suit, rank, faceUp: true);

    [Fact]
    public void NewGame_DealsStandardLayout()
    {
        var game = new KlondikeGame(seed: 42);

        for (int i = 0; i < KlondikeGame.TableauCount; i++)
        {
            Assert.Equal(i + 1, game.Tableau[i].Count);
            Assert.True(game.Tableau[i][^1].FaceUp);
            Assert.All(game.Tableau[i].Take(i), c => Assert.False(c.FaceUp));
        }

        Assert.Equal(24, game.Stock.Count);
        Assert.Empty(game.Waste);
        Assert.All(game.Foundations, f => Assert.Empty(f));

        var all = game.Stock.Concat(game.Tableau.SelectMany(t => t)).Select(c => (c.Suit, c.Rank)).ToList();
        Assert.Equal(52, all.Distinct().Count());
    }

    [Fact]
    public void SameSeed_DealsSameGame()
    {
        var a = new KlondikeGame(seed: 7);
        var b = new KlondikeGame(seed: 7);
        Assert.Equal(a.Stock.Select(c => c.ToString()), b.Stock.Select(c => c.ToString()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Draw_MovesCardsFromStockToWaste(int drawCount)
    {
        var game = new KlondikeGame(drawCount, seed: 3);
        Assert.True(game.DrawFromStock());
        Assert.Equal(drawCount, game.Waste.Count);
        Assert.Equal(24 - drawCount, game.Stock.Count);
        Assert.All(game.Waste, c => Assert.True(c.FaceUp));
    }

    [Fact]
    public void Draw_WhenStockEmpty_RecyclesWasteInOriginalOrder()
    {
        var game = new KlondikeGame(seed: 5);
        var firstDrawn = game.Stock[^1].ToString().Replace(" (down)", "");
        for (int i = 0; i < 24; i++) game.DrawFromStock();
        Assert.Empty(game.Stock);

        Assert.True(game.DrawFromStock());
        Assert.Equal(24, game.Stock.Count);
        Assert.Empty(game.Waste);
        Assert.All(game.Stock, c => Assert.False(c.FaceUp));

        game.DrawFromStock();
        Assert.Equal(firstDrawn, game.Waste[^1].ToString());
    }

    [Fact]
    public void Draw_WithNothingLeft_ReturnsFalse()
    {
        var game = EmptyGame();
        Assert.False(game.DrawFromStock());
    }

    [Fact]
    public void Foundation_AcceptsAceThenSameSuitAscending()
    {
        var game = EmptyGame();
        game.WasteList.Add(Up(Suit.Hearts, 2));
        Assert.False(game.CanMove(PileId.Waste, 0, PileId.Foundation(0)));

        game.FoundationLists[0].Add(Up(Suit.Hearts, 1));
        Assert.True(game.TryMove(PileId.Waste, 0, PileId.Foundation(0)));

        game.WasteList.Add(Up(Suit.Spades, 3));
        Assert.False(game.CanMove(PileId.Waste, 0, PileId.Foundation(0)));
    }

    [Fact]
    public void Tableau_RequiresAlternatingColorDescending()
    {
        var game = EmptyGame();
        game.TableauLists[0].Add(Up(Suit.Spades, 8));
        game.WasteList.Add(Up(Suit.Hearts, 7));
        game.WasteList.Add(Up(Suit.Clubs, 7));

        Assert.False(game.CanMove(PileId.Waste, 1, PileId.Tableau(0))); // black on black
        game.WasteList.RemoveAt(1);
        Assert.True(game.TryMove(PileId.Waste, 0, PileId.Tableau(0)));
        Assert.Equal(2, game.Tableau[0].Count);
    }

    [Fact]
    public void EmptyTableau_AcceptsOnlyKings()
    {
        var game = EmptyGame();
        game.WasteList.Add(Up(Suit.Hearts, 12));
        Assert.False(game.CanMove(PileId.Waste, 0, PileId.Tableau(0)));
        game.WasteList.Add(Up(Suit.Hearts, 13));
        Assert.True(game.CanMove(PileId.Waste, 1, PileId.Tableau(0)));
    }

    [Fact]
    public void MovingRun_RevealsCardUnderneath()
    {
        var game = EmptyGame();
        game.TableauLists[0].Add(new Card(Suit.Clubs, 2));
        game.TableauLists[0].Add(Up(Suit.Spades, 9));
        game.TableauLists[0].Add(Up(Suit.Diamonds, 8));
        game.TableauLists[1].Add(Up(Suit.Hearts, 10));

        Assert.False(game.CanPickUp(PileId.Tableau(0), 0)); // face down
        Assert.True(game.TryMove(PileId.Tableau(0), 1, PileId.Tableau(1)));
        Assert.Equal(3, game.Tableau[1].Count);
        Assert.True(game.Tableau[0][0].FaceUp);
    }

    [Fact]
    public void OnlyOneCardMayMoveToFoundation()
    {
        var game = EmptyGame();
        game.TableauLists[0].Add(Up(Suit.Spades, 2));
        game.TableauLists[0].Add(Up(Suit.Hearts, 1));
        game.FoundationLists[0].Add(Up(Suit.Spades, 1));
        Assert.False(game.CanMove(PileId.Tableau(0), 0, PileId.Foundation(0)));
    }

    [Fact]
    public void Undo_RestoresPreviousState()
    {
        var game = new KlondikeGame(seed: 11);
        var before = game.Stock.Count;
        game.DrawFromStock();
        Assert.True(game.CanUndo);
        Assert.True(game.Undo());
        Assert.Equal(before, game.Stock.Count);
        Assert.Empty(game.Waste);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void Undo_RestoresFaceDownCard()
    {
        var game = EmptyGame();
        game.TableauLists[0].Add(new Card(Suit.Clubs, 2));
        game.TableauLists[0].Add(Up(Suit.Hearts, 1));
        game.TryMoveToFoundation(PileId.Tableau(0));
        Assert.True(game.Tableau[0][0].FaceUp);

        game.Undo();
        Assert.Equal(2, game.Tableau[0].Count);
        Assert.False(game.Tableau[0][0].FaceUp);
        Assert.Empty(game.Foundations[0]);
    }

    [Fact]
    public void AutoComplete_FinishesAndDetectsWin()
    {
        var game = EmptyGame();
        // Each suit stacked King..Ace in its own column (valid as face-up cards for auto-complete purposes).
        var suits = Enum.GetValues<Suit>();
        for (int s = 0; s < suits.Length; s++)
        {
            for (int rank = 13; rank >= 1; rank--)
            {
                game.TableauLists[s].Add(Up(suits[s], rank));
            }
        }

        Assert.True(game.CanAutoComplete);
        int steps = 0;
        while (game.AutoCompleteStep()) steps++;

        Assert.Equal(52, steps);
        Assert.True(game.IsWon);
        Assert.False(game.CanAutoComplete);
    }
}
