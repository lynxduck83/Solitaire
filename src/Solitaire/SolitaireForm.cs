using System.Windows.Forms;
using Solitaire.Core;

namespace Solitaire;

public partial class SolitaireForm : Form
{
    private readonly KlondikeGame _game;
    private int _elapsedSeconds;

    public SolitaireForm()
    {
        InitializeComponent();

        _game = new KlondikeGame(Settings.LoadDrawCount());
        _game.Changed += Game_Changed;
        board.Game = _game;
        UpdateStatus();
    }

    private void StartNewGame()
    {
        clockTimer.Stop();
        _elapsedSeconds = 0;
        _game.NewGame();
    }

    private void Game_Changed(object? sender, EventArgs e)
    {
        // The clock starts with the first move of a game.
        if (_game.Moves > 0 && !_game.IsWon && !clockTimer.Enabled)
        {
            clockTimer.Start();
        }

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        scoreLabel.Text = $"Score: {_game.Score}";
        movesLabel.Text = $"Moves: {_game.Moves}";
        timeLabel.Text = $"Time: {_elapsedSeconds / 60}:{_elapsedSeconds % 60:00}";
    }

    private void SetDrawCount(int drawCount)
    {
        if (_game.DrawCount == drawCount)
        {
            return;
        }

        if (_game.Moves > 0 && !_game.IsWon)
        {
            var answer = MessageBox.Show(
                this,
                "Changing the draw setting starts a new game. Continue?",
                "Solitaire",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }
        }

        _game.DrawCount = drawCount;
        Settings.SaveDrawCount(drawCount);
        StartNewGame();
    }

    private void GameMenu_DropDownOpening(object? sender, EventArgs e)
    {
        undoMenuItem.Enabled = _game.CanUndo;
        autoCompleteMenuItem.Enabled = _game.CanAutoComplete;
        drawOneMenuItem.Checked = _game.DrawCount == 1;
        drawThreeMenuItem.Checked = _game.DrawCount == 3;
    }

    private void NewGameMenuItem_Click(object? sender, EventArgs e) => StartNewGame();

    private void UndoMenuItem_Click(object? sender, EventArgs e) => _game.Undo();

    private void AutoCompleteMenuItem_Click(object? sender, EventArgs e) => board.StartAutoComplete();

    private void DrawOneMenuItem_Click(object? sender, EventArgs e) => SetDrawCount(1);

    private void DrawThreeMenuItem_Click(object? sender, EventArgs e) => SetDrawCount(3);

    private void ExitMenuItem_Click(object? sender, EventArgs e) => Close();

    private void ClockTimer_Tick(object? sender, EventArgs e)
    {
        _elapsedSeconds++;
        UpdateStatus();
    }

    private void Board_GameWon(object? sender, EventArgs e)
    {
        clockTimer.Stop();
        var answer = MessageBox.Show(
            this,
            $"You won!\n\nScore: {_game.Score}\nMoves: {_game.Moves}\nTime: {_elapsedSeconds / 60}:{_elapsedSeconds % 60:00}\n\nPlay again?",
            "Congratulations",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Information);
        if (answer == DialogResult.Yes)
        {
            StartNewGame();
        }
    }

    private void HowToPlayMenuItem_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            this,
            "Goal: move all 52 cards to the four foundations at the top right, building each suit up from Ace to King.\n\n" +
            "• In the seven columns, build down in alternating colors (a red 6 on a black 7).\n" +
            "• You can move a whole face-up run at once. Only a King can go into an empty column.\n" +
            "• Click the deck at the top left to turn over cards. When it runs out, click the empty spot to turn the pile back over.\n" +
            "• Drag cards to move them, or double-click a card to send it to a foundation.\n" +
            "• Once every card is face up, the rest of the game plays itself.\n\n" +
            "Shortcuts: F2 new game, Ctrl+Z undo, F5 auto complete.",
            "How to Play",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void AboutMenuItem_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            this,
            "Solitaire (Klondike)\nA C# Windows Forms game. All cards are drawn in code.",
            "About",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }
}
