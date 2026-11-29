#nullable disable

namespace Solitaire
{
    partial class SolitaireForm
    {
        /// <summary>Required designer variable.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Clean up any resources being used.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.menuStrip = new System.Windows.Forms.MenuStrip();
            this.gameMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.newGameMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.undoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.separator1 = new System.Windows.Forms.ToolStripSeparator();
            this.autoCompleteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.separator2 = new System.Windows.Forms.ToolStripSeparator();
            this.drawOneMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.drawThreeMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.separator3 = new System.Windows.Forms.ToolStripSeparator();
            this.exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.howToPlayMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aboutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.scoreLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.movesLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.timeLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.board = new Solitaire.BoardView();
            this.clockTimer = new System.Windows.Forms.Timer(this.components);
            this.menuStrip.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip
            //
            this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.gameMenu,
            this.helpMenu});
            this.menuStrip.Location = new System.Drawing.Point(0, 0);
            this.menuStrip.Name = "menuStrip";
            this.menuStrip.Size = new System.Drawing.Size(1024, 24);
            this.menuStrip.TabIndex = 0;
            //
            // gameMenu
            //
            this.gameMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.newGameMenuItem,
            this.undoMenuItem,
            this.separator1,
            this.autoCompleteMenuItem,
            this.separator2,
            this.drawOneMenuItem,
            this.drawThreeMenuItem,
            this.separator3,
            this.exitMenuItem});
            this.gameMenu.Name = "gameMenu";
            this.gameMenu.Text = "&Game";
            this.gameMenu.DropDownOpening += new System.EventHandler(this.GameMenu_DropDownOpening);
            //
            // newGameMenuItem
            //
            this.newGameMenuItem.Name = "newGameMenuItem";
            this.newGameMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F2;
            this.newGameMenuItem.Text = "&New Game";
            this.newGameMenuItem.Click += new System.EventHandler(this.NewGameMenuItem_Click);
            //
            // undoMenuItem
            //
            this.undoMenuItem.Name = "undoMenuItem";
            this.undoMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z)));
            this.undoMenuItem.Text = "&Undo";
            this.undoMenuItem.Click += new System.EventHandler(this.UndoMenuItem_Click);
            //
            // autoCompleteMenuItem
            //
            this.autoCompleteMenuItem.Name = "autoCompleteMenuItem";
            this.autoCompleteMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F5;
            this.autoCompleteMenuItem.Text = "&Auto Complete";
            this.autoCompleteMenuItem.Click += new System.EventHandler(this.AutoCompleteMenuItem_Click);
            //
            // drawOneMenuItem
            //
            this.drawOneMenuItem.Name = "drawOneMenuItem";
            this.drawOneMenuItem.Text = "Draw &One";
            this.drawOneMenuItem.Click += new System.EventHandler(this.DrawOneMenuItem_Click);
            //
            // drawThreeMenuItem
            //
            this.drawThreeMenuItem.Name = "drawThreeMenuItem";
            this.drawThreeMenuItem.Text = "Draw &Three";
            this.drawThreeMenuItem.Click += new System.EventHandler(this.DrawThreeMenuItem_Click);
            //
            // exitMenuItem
            //
            this.exitMenuItem.Name = "exitMenuItem";
            this.exitMenuItem.Text = "Back to &Main Menu";
            this.exitMenuItem.Click += new System.EventHandler(this.ExitMenuItem_Click);
            //
            // helpMenu
            //
            this.helpMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.howToPlayMenuItem,
            this.aboutMenuItem});
            this.helpMenu.Name = "helpMenu";
            this.helpMenu.Text = "&Help";
            //
            // howToPlayMenuItem
            //
            this.howToPlayMenuItem.Name = "howToPlayMenuItem";
            this.howToPlayMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F1;
            this.howToPlayMenuItem.Text = "&How to Play";
            this.howToPlayMenuItem.Click += new System.EventHandler(this.HowToPlayMenuItem_Click);
            //
            // aboutMenuItem
            //
            this.aboutMenuItem.Name = "aboutMenuItem";
            this.aboutMenuItem.Text = "&About";
            this.aboutMenuItem.Click += new System.EventHandler(this.AboutMenuItem_Click);
            //
            // statusStrip
            //
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.scoreLabel,
            this.movesLabel,
            this.timeLabel});
            this.statusStrip.Location = new System.Drawing.Point(0, 746);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(1024, 22);
            this.statusStrip.TabIndex = 2;
            //
            // scoreLabel
            //
            this.scoreLabel.Name = "scoreLabel";
            this.scoreLabel.Text = "Score: 0";
            //
            // movesLabel
            //
            this.movesLabel.Name = "movesLabel";
            this.movesLabel.Text = "Moves: 0";
            //
            // timeLabel
            //
            this.timeLabel.Name = "timeLabel";
            this.timeLabel.Spring = true;
            this.timeLabel.Text = "Time: 0:00";
            this.timeLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // board
            //
            this.board.Dock = System.Windows.Forms.DockStyle.Fill;
            this.board.Location = new System.Drawing.Point(0, 24);
            this.board.Name = "board";
            this.board.Size = new System.Drawing.Size(1024, 722);
            this.board.TabIndex = 1;
            this.board.GameWon += new System.EventHandler(this.Board_GameWon);
            //
            // clockTimer
            //
            this.clockTimer.Interval = 1000;
            this.clockTimer.Tick += new System.EventHandler(this.ClockTimer_Tick);
            //
            // SolitaireForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1024, 768);
            this.Controls.Add(this.board);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.menuStrip);
            this.MainMenuStrip = this.menuStrip;
            this.MinimumSize = new System.Drawing.Size(640, 480);
            this.Name = "SolitaireForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Solitaire";
            this.menuStrip.ResumeLayout(false);
            this.menuStrip.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem gameMenu;
        private System.Windows.Forms.ToolStripMenuItem newGameMenuItem;
        private System.Windows.Forms.ToolStripMenuItem undoMenuItem;
        private System.Windows.Forms.ToolStripSeparator separator1;
        private System.Windows.Forms.ToolStripMenuItem autoCompleteMenuItem;
        private System.Windows.Forms.ToolStripSeparator separator2;
        private System.Windows.Forms.ToolStripMenuItem drawOneMenuItem;
        private System.Windows.Forms.ToolStripMenuItem drawThreeMenuItem;
        private System.Windows.Forms.ToolStripSeparator separator3;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpMenu;
        private System.Windows.Forms.ToolStripMenuItem howToPlayMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aboutMenuItem;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel scoreLabel;
        private System.Windows.Forms.ToolStripStatusLabel movesLabel;
        private System.Windows.Forms.ToolStripStatusLabel timeLabel;
        private Solitaire.BoardView board;
        private System.Windows.Forms.Timer clockTimer;
    }
}
