# Card Games: Solitaire and Blackjack

Two card games for Windows, written in C# with Windows Forms (.NET 8).
When the app starts, a title screen lets you pick **Solitaire** or **Blackjack** by clicking its picture
(or pressing 1 or 2). Closing a game, or choosing **Game > Back to Main Menu**, returns to the title screen.
Every card is drawn in code with GDI+, so there are no image files.

## Solitaire features

- Standard Klondike rules: seven tableau columns, four foundations, stock and waste
- Draw One or Draw Three (remembered between runs)
- Drag and drop single cards or whole face-up runs, with a highlight on the pile you can drop on
- Double-click a card to send it to a foundation
- Unlimited undo (Ctrl+Z)
- Score, move count and timer in the status bar
- Auto complete once every card is face up (starts by itself, or press F5)
- Win detection with a "play again" prompt
- Resizable window; cards scale to fit

## Blackjack features

- One player against the dealer, with a 6-deck shoe that reshuffles when it runs low
- Bet with $5, $25 and $100 chips (table limits $5 to $500), starting bankroll $1,000
- Hit, Stand, Double Down and Split (up to four hands; split Aces get one card each)
- Dealer peeks for blackjack and stands on all 17s; blackjack pays 3 to 2
- The dealer's cards are drawn one at a time so you can follow along
- Your bankroll is saved between games, and you're offered a fresh $1,000 if you run out
- Keyboard: Enter deal, H hit, S stand, D double, P split

## Run it in Visual Studio

1. Install **Visual Studio 2022** (17.8 or newer) with the **.NET desktop development** workload.
   The free Community edition is fine.
2. Clone the repository (or in Visual Studio: **File > Clone Repository**, then paste
   `https://github.com/lynxduck83/Solitaire`).
3. Open `Solitaire.sln`.
4. Make sure **Solitaire** is the startup project (right-click it in Solution Explorer >
   **Set as Startup Project** if it isn't bold).
5. Press **F5** to build and play.

## Run it from the command line

With the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installed on Windows:

```
dotnet run --project src/Solitaire
```

Run the unit tests with `dotnet test`.

## How to play Solitaire

Move all 52 cards to the four foundations at the top right, building each suit up from Ace to King.

- In the tableau, build down in alternating colors (a red 6 on a black 7). Any face-up run can be moved together.
- Only a King (or a run starting with a King) can go into an empty column.
- Click the deck to turn cards over. When it runs out, click the empty spot to turn the waste back over.

Shortcuts: **F2** new game, **Ctrl+Z** undo, **F5** auto complete, **F1** help.

## Project layout

| Project | What it is |
| --- | --- |
| `src/Solitaire.Core` | Game rules and state with no UI code, so they can be unit tested: `Card`, `Deck`, `KlondikeGame`, and `Blackjack/` (`BlackjackGame`, `BlackjackHand`, `Shoe`). |
| `src/Solitaire` | The Windows Forms app: `TitleForm` (game picker), `SolitaireForm` + `BoardView`, `BlackjackForm` + `BlackjackTableView`, and `CardRenderer` (draws the cards for both games). |
| `tests/Solitaire.Core.Tests` | xUnit tests for both games' rules. |

## Solitaire scoring

| Action | Points |
| --- | --- |
| Waste to tableau | +5 |
| Waste or tableau to foundation | +10 |
| Turn over a tableau card | +5 |
| Foundation back to tableau | -15 |
| Turn the waste over (Draw One only) | -100 |
