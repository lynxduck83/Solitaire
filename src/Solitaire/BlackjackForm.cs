using System.Drawing;
using System.Windows.Forms;
using Solitaire.Core.Blackjack;

namespace Solitaire;

/// <summary>The Blackjack window: the table, a row of chip and action buttons, and a menu.</summary>
public sealed class BlackjackForm : Form
{
    private readonly BlackjackGame _game;
    private readonly BlackjackTableView _table = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel _buttonBar = new();
    private readonly System.Windows.Forms.Timer _dealerTimer = new() { Interval = 550 };

    private readonly Button _chip5;
    private readonly Button _chip25;
    private readonly Button _chip100;
    private readonly Button _clearBet;
    private readonly Button _deal;
    private readonly Button _hit;
    private readonly Button _stand;
    private readonly Button _double;
    private readonly Button _split;

    public BlackjackForm()
    {
        Text = "Blackjack";
        ClientSize = new Size(1024, 768);
        MinimumSize = new Size(800, 600);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        var bankroll = Settings.LoadBankroll();
        _game = new BlackjackGame(bankroll: bankroll is >= BlackjackGame.MinBet ? bankroll.Value : BlackjackGame.StartingBankroll);
        _game.Changed += Game_Changed;
        _table.Game = _game;

        _buttonBar.Dock = DockStyle.Bottom;
        _buttonBar.AutoSize = true;
        _buttonBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _buttonBar.Padding = new Padding(10, 8, 10, 8);
        _buttonBar.BackColor = Color.FromArgb(40, 26, 18);
        _buttonBar.WrapContents = true;

        _chip5 = AddButton("$5", Color.FromArgb(190, 30, 40), (_, _) => _game.AddToBet(5));
        _chip25 = AddButton("$25", Color.FromArgb(30, 130, 70), (_, _) => _game.AddToBet(25));
        _chip100 = AddButton("$100", Color.FromArgb(30, 30, 34), (_, _) => _game.AddToBet(100));
        _clearBet = AddButton("Clear Bet", Color.FromArgb(90, 80, 70), (_, _) => _game.ClearBet());
        AddSpacer();
        _deal = AddButton("Deal (Enter)", Color.FromArgb(200, 150, 30), (_, _) => _game.Deal());
        _hit = AddButton("Hit (H)", Color.FromArgb(40, 100, 170), (_, _) => _game.Hit());
        _stand = AddButton("Stand (S)", Color.FromArgb(40, 100, 170), (_, _) => _game.Stand());
        _double = AddButton("Double (D)", Color.FromArgb(40, 100, 170), (_, _) => _game.DoubleDown());
        _split = AddButton("Split (P)", Color.FromArgb(40, 100, 170), (_, _) => _game.Split());

        var menu = new MenuStrip();
        var gameMenu = new ToolStripMenuItem("&Game");
        gameMenu.DropDownItems.Add(new ToolStripMenuItem("&Reset Bankroll", null, (_, _) => ConfirmReset()));
        gameMenu.DropDownItems.Add(new ToolStripSeparator());
        gameMenu.DropDownItems.Add(new ToolStripMenuItem("Back to &Main Menu", null, (_, _) => Close()));
        var helpMenu = new ToolStripMenuItem("&Help");
        helpMenu.DropDownItems.Add(new ToolStripMenuItem("&How to Play", null, (_, _) => ShowHelp()) { ShortcutKeys = Keys.F1 });
        menu.Items.Add(gameMenu);
        menu.Items.Add(helpMenu);
        MainMenuStrip = menu;

        _dealerTimer.Tick += DealerTimer_Tick;

        Controls.Add(_table);
        Controls.Add(_buttonBar);
        Controls.Add(menu);

        UpdateButtons();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter:
            case Keys.Space when _game.CanDeal:
                if (_game.CanDeal)
                {
                    _game.Deal();
                    return true;
                }

                break;
            case Keys.H:
                _game.Hit();
                return true;
            case Keys.S:
                _game.Stand();
                return true;
            case Keys.D:
                _game.DoubleDown();
                return true;
            case Keys.P:
                _game.Split();
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _dealerTimer.Stop();
        // If a hand is still in play, it doesn't count: the bankroll saved before it was dealt is kept.
        if (_game.Phase is BlackjackPhase.Betting or BlackjackPhase.RoundOver)
        {
            Settings.SaveBankroll(_game.Bankroll);
        }

        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _dealerTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private Button AddButton(string text, Color color, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(90, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Margin = new Padding(4),
            TabStop = false,
            UseVisualStyleBackColor = false,
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(230, 210, 170);
        button.Click += onClick;
        _buttonBar.Controls.Add(button);
        return button;
    }

    private void AddSpacer() => _buttonBar.Controls.Add(new Label { Width = 24, Height = 1, Margin = new Padding(0) });

    private void Game_Changed(object? sender, EventArgs e)
    {
        UpdateButtons();

        if (_game.Phase == BlackjackPhase.DealerTurn)
        {
            if (!_dealerTimer.Enabled)
            {
                _dealerTimer.Start();
            }
        }
        else
        {
            _dealerTimer.Stop();
        }

        if (_game.Phase == BlackjackPhase.RoundOver)
        {
            Settings.SaveBankroll(_game.Bankroll);
            if (_game.IsBroke)
            {
                BeginInvoke(new Action(OfferResetWhenBroke));
            }
        }
    }

    private void DealerTimer_Tick(object? sender, EventArgs e)
    {
        if (!_game.DealerStep())
        {
            _dealerTimer.Stop();
        }
    }

    private void UpdateButtons()
    {
        bool betting = _game.CanChangeBet;
        _chip5.Enabled = betting && _game.CurrentBet + 5 <= _game.MaxAffordableBet;
        _chip25.Enabled = betting && _game.CurrentBet + 25 <= _game.MaxAffordableBet;
        _chip100.Enabled = betting && _game.CurrentBet + 100 <= _game.MaxAffordableBet;
        _clearBet.Enabled = betting && _game.CurrentBet > 0;
        _deal.Enabled = _game.CanDeal;
        _hit.Enabled = _game.CanHit;
        _stand.Enabled = _game.CanStand;
        _double.Enabled = _game.CanDouble;
        _split.Enabled = _game.CanSplit;
    }

    private void OfferResetWhenBroke()
    {
        if (!_game.IsBroke)
        {
            return;
        }

        var answer = MessageBox.Show(
            this,
            $"You're out of chips. Start again with ${BlackjackGame.StartingBankroll:#,0}?",
            "Blackjack",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Information);
        if (answer == DialogResult.Yes)
        {
            _game.ResetBankroll();
        }
    }

    private void ConfirmReset()
    {
        var answer = MessageBox.Show(
            this,
            $"Reset your bankroll to ${BlackjackGame.StartingBankroll:#,0}? Any hand in progress is lost.",
            "Blackjack",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
        {
            _dealerTimer.Stop();
            _game.ResetBankroll();
        }
    }

    private void ShowHelp()
    {
        MessageBox.Show(
            this,
            "Goal: get closer to 21 than the dealer without going over.\n\n" +
            "• Number cards count their number, face cards count 10, and an Ace counts 1 or 11.\n" +
            "• Pick a bet with the chip buttons and press Deal.\n" +
            "• Hit takes another card. Stand keeps your total.\n" +
            "• Double doubles your bet on your first two cards; you get exactly one more card.\n" +
            "• Split turns a pair into two hands, each with its own bet. Split Aces get one card each.\n" +
            "• The dealer draws until reaching 17 or more.\n\n" +
            "Payouts: a win pays 1 to 1, a blackjack (Ace + 10-value card) pays 3 to 2, a tie is a push.\n\n" +
            $"Table limits: ${BlackjackGame.MinBet:0} to ${BlackjackGame.MaxBet:0}. Your bankroll is saved between games.",
            "How to Play Blackjack",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }
}
