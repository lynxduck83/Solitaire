namespace Solitaire.Core.Blackjack;

public enum BlackjackPhase
{
    /// <summary>Choosing a bet before the cards are dealt.</summary>
    Betting,

    /// <summary>The player is acting on their hand(s).</summary>
    PlayerTurn,

    /// <summary>The dealer is drawing. Call <see cref="BlackjackGame.DealerStep"/> until the round ends.</summary>
    DealerTurn,

    /// <summary>Hands are settled. Change the bet or deal again.</summary>
    RoundOver,
}

/// <summary>
/// The rules and money for a game of Blackjack against the dealer.
/// House rules: 6-deck shoe, dealer stands on all 17s, dealer peeks for blackjack,
/// blackjack pays 3 to 2, double on any first two cards (also after a split),
/// split pairs of equal value up to four hands, split Aces get one card each.
/// </summary>
public sealed class BlackjackGame
{
    public const decimal StartingBankroll = 1000m;
    public const decimal MinBet = 5m;
    public const decimal MaxBet = 500m;
    public const int MaxHands = 4;

    private readonly Shoe _shoe;
    private readonly List<BlackjackHand> _hands = new();

    public BlackjackGame(Shoe? shoe = null, decimal bankroll = StartingBankroll)
    {
        _shoe = shoe ?? new Shoe();
        Bankroll = bankroll;
        CurrentBet = Math.Min(25m, MaxAffordableBet);
    }

    public BlackjackPhase Phase { get; private set; } = BlackjackPhase.Betting;

    /// <summary>Money not currently on the table.</summary>
    public decimal Bankroll { get; private set; }

    /// <summary>The bet that the next deal will use.</summary>
    public decimal CurrentBet { get; private set; }

    public BlackjackHand Dealer { get; private set; } = new();

    public IReadOnlyList<BlackjackHand> PlayerHands => _hands;

    public int ActiveHandIndex { get; private set; }

    public BlackjackHand? ActiveHand =>
        Phase == BlackjackPhase.PlayerTurn && ActiveHandIndex < _hands.Count ? _hands[ActiveHandIndex] : null;

    /// <summary>How much the last finished round won (positive) or lost (negative).</summary>
    public decimal LastRoundNet { get; private set; }

    /// <summary>A sentence describing how the last round ended, or null while one is in progress.</summary>
    public string? Message { get; private set; }

    /// <summary>True if the shoe was reshuffled for the current round.</summary>
    public bool ShuffledThisRound { get; private set; }

    public bool IsBroke => Phase is BlackjackPhase.Betting or BlackjackPhase.RoundOver && Bankroll < MinBet;

    public bool CanChangeBet => Phase is BlackjackPhase.Betting or BlackjackPhase.RoundOver;

    public bool CanDeal => CanChangeBet && CurrentBet >= MinBet && CurrentBet <= MaxAffordableBet;

    public bool CanHit => ActiveHand != null;

    public bool CanStand => ActiveHand != null;

    public bool CanDouble => ActiveHand is { } hand && hand.Cards.Count == 2 && Bankroll >= hand.Bet;

    public bool CanSplit =>
        ActiveHand is { } hand
        && hand.Cards.Count == 2
        && BlackjackHand.CardValue(hand.Cards[0]) == BlackjackHand.CardValue(hand.Cards[1])
        && _hands.Count < MaxHands
        && Bankroll >= hand.Bet;

    public decimal MaxAffordableBet => Math.Min(MaxBet, Bankroll);

    public event EventHandler? Changed;

    /// <summary>Adds chips to the next bet, up to the table maximum and what the player can afford.</summary>
    public bool AddToBet(decimal amount)
    {
        if (!CanChangeBet || amount <= 0)
        {
            return false;
        }

        var newBet = Math.Min(CurrentBet + amount, MaxAffordableBet);
        if (newBet == CurrentBet)
        {
            return false;
        }

        CurrentBet = newBet;
        OnChanged();
        return true;
    }

    public void ClearBet()
    {
        if (CanChangeBet && CurrentBet != 0)
        {
            CurrentBet = 0;
            OnChanged();
        }
    }

    /// <summary>Starts over with a fresh bankroll.</summary>
    public void ResetBankroll()
    {
        _hands.Clear();
        Dealer = new BlackjackHand();
        Bankroll = StartingBankroll;
        CurrentBet = 25m;
        Phase = BlackjackPhase.Betting;
        Message = null;
        LastRoundNet = 0;
        OnChanged();
    }

    /// <summary>Takes the bet and deals two cards each. The dealer's second card is face down.</summary>
    public bool Deal()
    {
        if (!CanDeal)
        {
            return false;
        }

        ShuffledThisRound = _shoe.NeedsShuffle;
        if (ShuffledThisRound)
        {
            _shoe.Shuffle();
        }

        _hands.Clear();
        Dealer = new BlackjackHand();
        Message = null;
        LastRoundNet = 0;
        ActiveHandIndex = 0;

        var hand = new BlackjackHand { Bet = CurrentBet };
        Bankroll -= CurrentBet;
        _hands.Add(hand);

        hand.Add(_shoe.Draw());
        Dealer.Add(_shoe.Draw());
        hand.Add(_shoe.Draw());
        Dealer.Add(_shoe.Draw(faceUp: false));

        Phase = BlackjackPhase.PlayerTurn;

        // The dealer checks for blackjack straight away when showing an Ace or a ten.
        if (DealerHasBlackjack() || hand.IsBlackjack)
        {
            RevealHoleCard();
            Settle();
        }
        else
        {
            OnChanged();
        }

        return true;
    }

    public bool Hit()
    {
        var hand = ActiveHand;
        if (hand == null)
        {
            return false;
        }

        hand.Add(_shoe.Draw());
        if (hand.Value >= 21)
        {
            hand.IsFinished = true;
            Advance();
        }
        else
        {
            OnChanged();
        }

        return true;
    }

    public bool Stand()
    {
        var hand = ActiveHand;
        if (hand == null)
        {
            return false;
        }

        hand.IsFinished = true;
        Advance();
        return true;
    }

    /// <summary>Doubles the bet, takes exactly one more card, and stands.</summary>
    public bool DoubleDown()
    {
        if (!CanDouble)
        {
            return false;
        }

        var hand = ActiveHand!;
        Bankroll -= hand.Bet;
        hand.Bet *= 2;
        hand.IsDoubled = true;
        hand.Add(_shoe.Draw());
        hand.IsFinished = true;
        Advance();
        return true;
    }

    /// <summary>Splits a pair into two hands, each with the original bet.</summary>
    public bool Split()
    {
        if (!CanSplit)
        {
            return false;
        }

        var hand = ActiveHand!;
        bool aces = hand.Cards[0].Rank == 1;
        var second = new BlackjackHand { Bet = hand.Bet, IsFromSplit = true };
        Bankroll -= hand.Bet;
        hand.IsFromSplit = true;
        second.Add(hand.RemoveSecond());
        _hands.Insert(ActiveHandIndex + 1, second);

        hand.Add(_shoe.Draw());
        second.Add(_shoe.Draw());

        if (aces)
        {
            // Split Aces get one card each and no more.
            hand.IsFinished = true;
            second.IsFinished = true;
        }
        else
        {
            if (hand.Value == 21)
            {
                hand.IsFinished = true;
            }

            if (second.Value == 21)
            {
                second.IsFinished = true;
            }
        }

        if (hand.IsFinished)
        {
            Advance();
        }
        else
        {
            OnChanged();
        }

        return true;
    }

    /// <summary>
    /// During the dealer's turn, draws one card (returns true) or, once the dealer is done,
    /// settles the round (returns false). The UI calls this on a timer so the draws are visible.
    /// </summary>
    public bool DealerStep()
    {
        if (Phase != BlackjackPhase.DealerTurn)
        {
            return false;
        }

        if (Dealer.Value < 17)
        {
            Dealer.Add(_shoe.Draw());
            OnChanged();
            return true;
        }

        Settle();
        return false;
    }

    /// <summary>Runs the dealer's whole turn at once.</summary>
    public void PlayDealerToEnd()
    {
        while (DealerStep())
        {
        }
    }

    private void Advance()
    {
        int next = _hands.FindIndex(h => !h.IsFinished);
        if (next >= 0)
        {
            ActiveHandIndex = next;
            OnChanged();
            return;
        }

        RevealHoleCard();
        if (_hands.All(h => h.IsBust))
        {
            // Nothing left to beat, so the dealer does not draw.
            Settle();
            return;
        }

        Phase = BlackjackPhase.DealerTurn;
        OnChanged();
    }

    private bool DealerHasBlackjack()
    {
        var cards = Dealer.Cards;
        if (cards.Count != 2)
        {
            return false;
        }

        int a = BlackjackHand.CardValue(cards[0]);
        int b = BlackjackHand.CardValue(cards[1]);
        return (a == 1 && b == 10) || (a == 10 && b == 1);
    }

    private void RevealHoleCard()
    {
        foreach (var card in Dealer.Cards)
        {
            card.FaceUp = true;
        }
    }

    private void Settle()
    {
        bool dealerBlackjack = Dealer.IsBlackjack;
        int dealerValue = Dealer.Value;
        decimal totalBet = 0;
        decimal returned = 0;

        foreach (var hand in _hands)
        {
            totalBet += hand.Bet;
            if (hand.IsBust)
            {
                hand.Result = HandResult.Bust;
            }
            else if (hand.IsBlackjack && !dealerBlackjack)
            {
                hand.Result = HandResult.Blackjack;
                returned += hand.Bet + hand.Bet * 1.5m;
            }
            else if (dealerBlackjack)
            {
                hand.Result = hand.IsBlackjack ? HandResult.Push : HandResult.Lose;
                returned += hand.IsBlackjack ? hand.Bet : 0;
            }
            else if (Dealer.IsBust || hand.Value > dealerValue)
            {
                hand.Result = HandResult.Win;
                returned += hand.Bet * 2;
            }
            else if (hand.Value == dealerValue)
            {
                hand.Result = HandResult.Push;
                returned += hand.Bet;
            }
            else
            {
                hand.Result = HandResult.Lose;
            }

            hand.IsFinished = true;
        }

        Bankroll += returned;
        LastRoundNet = returned - totalBet;
        Message = BuildMessage(dealerBlackjack);

        Phase = BlackjackPhase.RoundOver;
        ActiveHandIndex = 0;

        // Offer the same bet again if it is still affordable.
        decimal lastBet = _hands.Count > 0 ? _hands[0].Bet / (_hands[0].IsDoubled ? 2 : 1) : CurrentBet;
        CurrentBet = Math.Min(lastBet, MaxAffordableBet);
        OnChanged();
    }

    private string BuildMessage(bool dealerBlackjack)
    {
        string net = LastRoundNet switch
        {
            > 0 => $"You win ${LastRoundNet:0.##}.",
            < 0 => $"You lose ${-LastRoundNet:0.##}.",
            _ => "Push. Your bet is returned.",
        };

        if (_hands.Count == 1)
        {
            var hand = _hands[0];
            string reason = hand.Result switch
            {
                HandResult.Blackjack => "Blackjack!",
                HandResult.Bust => "Bust.",
                _ when dealerBlackjack => "Dealer has blackjack.",
                _ when Dealer.IsBust => "Dealer busts.",
                HandResult.Win => $"{hand.Value} beats {Dealer.Value}.",
                HandResult.Lose => $"Dealer's {Dealer.Value} beats {hand.Value}.",
                _ => $"Both have {hand.Value}.",
            };
            return LastRoundNet == 0 && hand.Result == HandResult.Push ? $"{reason} Push." : $"{reason} {net}";
        }

        return net;
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
