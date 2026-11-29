using Solitaire.Core;
using Solitaire.Core.Blackjack;

namespace Solitaire.Core.Tests;

public class BlackjackGameTests
{
    private static Card C(int rank, Suit suit = Suit.Spades) => new(suit, rank);

    /// <summary>Cards are dealt player, dealer, player, dealer (hole), then in order for hits.</summary>
    private static BlackjackGame Game(decimal bet, params Card[] order)
    {
        var game = new BlackjackGame(Shoe.Stacked(order));
        game.ClearBet();
        game.AddToBet(bet);
        return game;
    }

    [Fact]
    public void HandValue_CountsAcesAsElevenWhenSafe()
    {
        var game = Game(10, C(1), C(9), C(6), C(7), C(5));
        game.Deal();
        var hand = game.PlayerHands[0];
        Assert.Equal(17, hand.Value);
        Assert.True(hand.IsSoft);

        game.Hit(); // + 5 -> A,6,5 = 12 (hard)
        Assert.Equal(12, hand.Value);
        Assert.False(hand.IsSoft);
    }

    [Fact]
    public void DealerHoleCard_IsHiddenUntilDealerTurn()
    {
        var game = Game(10, C(10), C(9), C(8), C(7));
        game.Deal();
        Assert.False(game.Dealer.Cards[1].FaceUp);
        Assert.Equal(9, game.Dealer.Value);
        game.Stand();
        Assert.True(game.Dealer.Cards[1].FaceUp);
        Assert.Equal(BlackjackPhase.DealerTurn, game.Phase);
    }

    [Fact]
    public void Deal_TakesBetFromBankroll()
    {
        var game = Game(100, C(10), C(9), C(8), C(7));
        game.Deal();
        Assert.Equal(900, game.Bankroll);
    }

    [Fact]
    public void PlayerWin_PaysEvenMoney()
    {
        // Player 10+9 = 19, dealer 10+7 = 17 stands.
        var game = Game(100, C(10), C(10), C(9), C(7));
        game.Deal();
        game.Stand();
        game.PlayDealerToEnd();
        Assert.Equal(BlackjackPhase.RoundOver, game.Phase);
        Assert.Equal(HandResult.Win, game.PlayerHands[0].Result);
        Assert.Equal(1100, game.Bankroll);
        Assert.Equal(100, game.LastRoundNet);
    }

    [Fact]
    public void PlayerBlackjack_PaysThreeToTwo()
    {
        var game = Game(100, C(1), C(10), C(13), C(7));
        game.Deal();
        Assert.Equal(BlackjackPhase.RoundOver, game.Phase);
        Assert.Equal(HandResult.Blackjack, game.PlayerHands[0].Result);
        Assert.Equal(1150, game.Bankroll);
    }

    [Fact]
    public void DealerBlackjack_EndsRoundImmediately()
    {
        var game = Game(100, C(10), C(1), C(9), C(12));
        game.Deal();
        Assert.Equal(BlackjackPhase.RoundOver, game.Phase);
        Assert.Equal(HandResult.Lose, game.PlayerHands[0].Result);
        Assert.Equal(900, game.Bankroll);
    }

    [Fact]
    public void BothBlackjack_IsPush()
    {
        var game = Game(100, C(1), C(1, Suit.Hearts), C(10), C(13));
        game.Deal();
        Assert.Equal(HandResult.Push, game.PlayerHands[0].Result);
        Assert.Equal(1000, game.Bankroll);
    }

    [Fact]
    public void Bust_LosesWithoutDealerDrawing()
    {
        var game = Game(50, C(10), C(6), C(6), C(10), C(9));
        game.Deal();
        game.Hit(); // 25
        Assert.Equal(BlackjackPhase.RoundOver, game.Phase);
        Assert.Equal(HandResult.Bust, game.PlayerHands[0].Result);
        Assert.Equal(2, game.Dealer.Cards.Count);
        Assert.Equal(950, game.Bankroll);
    }

    [Fact]
    public void Dealer_DrawsToSeventeenAndCanBust()
    {
        // Player 10+8 = 18. Dealer 10+6 = 16, draws 9 -> 25 bust.
        var game = Game(10, C(10), C(10), C(8), C(6), C(9));
        game.Deal();
        game.Stand();
        Assert.True(game.DealerStep());   // draws
        Assert.False(game.DealerStep());  // settles
        Assert.True(game.Dealer.IsBust);
        Assert.Equal(HandResult.Win, game.PlayerHands[0].Result);
    }

    [Fact]
    public void Dealer_StandsOnSoftSeventeen()
    {
        var game = Game(10, C(10), C(1), C(8), C(6));
        game.Deal();
        game.Stand();
        game.PlayDealerToEnd();
        Assert.Equal(2, game.Dealer.Cards.Count);
        Assert.Equal(17, game.Dealer.Value);
        Assert.Equal(HandResult.Win, game.PlayerHands[0].Result);
    }

    [Fact]
    public void Push_ReturnsBet()
    {
        var game = Game(10, C(10), C(10), C(8), C(8));
        game.Deal();
        game.Stand();
        game.PlayDealerToEnd();
        Assert.Equal(HandResult.Push, game.PlayerHands[0].Result);
        Assert.Equal(1000, game.Bankroll);
    }

    [Fact]
    public void DoubleDown_DoublesBetAndTakesOneCard()
    {
        // Player 6+5 = 11, doubles and gets 10 = 21. Dealer 10+7.
        var game = Game(100, C(6), C(10), C(5), C(7), C(10));
        game.Deal();
        Assert.True(game.CanDouble);
        game.DoubleDown();
        Assert.Equal(3, game.PlayerHands[0].Cards.Count);
        Assert.Equal(200, game.PlayerHands[0].Bet);
        game.PlayDealerToEnd();
        Assert.Equal(1200, game.Bankroll);
        Assert.Equal(100, game.CurrentBet); // rebet uses the original bet
    }

    [Fact]
    public void Split_PlaysTwoHands()
    {
        // Player 8,8 vs dealer 10,7. Split: hand1 gets 3 (11), hand2 gets 10 (18).
        // Hand1 hits 10 -> 21 (auto stand). Hand2 stands.
        var game = Game(50, C(8), C(10), C(8, Suit.Hearts), C(7), C(3), C(10), C(10, Suit.Hearts));
        game.Deal();
        Assert.True(game.CanSplit);
        game.Split();
        Assert.Equal(2, game.PlayerHands.Count);
        Assert.Equal(900, game.Bankroll);
        Assert.Equal(0, game.ActiveHandIndex);

        game.Hit();
        Assert.Equal(1, game.ActiveHandIndex);
        game.Stand();
        game.PlayDealerToEnd();

        Assert.Equal(HandResult.Win, game.PlayerHands[0].Result);
        Assert.Equal(HandResult.Win, game.PlayerHands[1].Result);
        Assert.Equal(1100, game.Bankroll);
    }

    [Fact]
    public void SplitAces_GetOneCardEachAndTwentyOneIsNotBlackjack()
    {
        var game = Game(10, C(1), C(10), C(1, Suit.Hearts), C(8), C(13), C(5));
        game.Deal();
        game.Split();
        Assert.Equal(BlackjackPhase.DealerTurn, game.Phase);
        Assert.False(game.PlayerHands[0].IsBlackjack);
        game.PlayDealerToEnd();
        Assert.Equal(HandResult.Win, game.PlayerHands[0].Result);  // 21 vs 18, paid 1:1
        Assert.Equal(HandResult.Lose, game.PlayerHands[1].Result); // 16 vs 18
        Assert.Equal(1000, game.Bankroll);
    }

    [Fact]
    public void Bet_IsLimitedByBankrollAndTableMax()
    {
        var game = new BlackjackGame(Shoe.Stacked(Array.Empty<Card>()), bankroll: 120);
        game.ClearBet();
        game.AddToBet(100);
        game.AddToBet(100);
        Assert.Equal(120, game.CurrentBet);

        var rich = new BlackjackGame(Shoe.Stacked(Array.Empty<Card>()), bankroll: 5000);
        rich.AddToBet(10000);
        Assert.Equal(BlackjackGame.MaxBet, rich.CurrentBet);
    }

    [Fact]
    public void CannotDealWithoutMinimumBet()
    {
        var game = Game(0, C(10), C(10), C(8), C(8));
        Assert.False(game.CanDeal);
        Assert.False(game.Deal());
    }

    [Fact]
    public void RunningOutOfMoney_IsBroke()
    {
        var game = new BlackjackGame(Shoe.Stacked(new[] { C(10), C(10), C(6), C(10), C(10) }), bankroll: 5);
        game.Deal();
        game.Hit();
        Assert.True(game.IsBroke);
        game.ResetBankroll();
        Assert.Equal(BlackjackGame.StartingBankroll, game.Bankroll);
        Assert.False(game.IsBroke);
    }

    [Fact]
    public void RealShoe_PlaysManyRoundsWithoutErrors()
    {
        var game = new BlackjackGame(new Shoe(6, new Random(123)));
        var random = new Random(9);
        for (int round = 0; round < 500; round++)
        {
            if (game.IsBroke) game.ResetBankroll();
            if (game.CurrentBet < BlackjackGame.MinBet) game.AddToBet(10);
            Assert.True(game.Deal());
            while (game.Phase == BlackjackPhase.PlayerTurn)
            {
                if (game.CanSplit && random.Next(2) == 0) game.Split();
                else if (game.CanDouble && random.Next(4) == 0) game.DoubleDown();
                else if (game.ActiveHand!.Value < 17) game.Hit();
                else game.Stand();
            }

            game.PlayDealerToEnd();
            Assert.Equal(BlackjackPhase.RoundOver, game.Phase);
            Assert.All(game.PlayerHands, h => Assert.NotEqual(HandResult.None, h.Result));
            Assert.True(game.Bankroll >= 0);
        }
    }
}
