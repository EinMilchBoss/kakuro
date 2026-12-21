# Kakuro Solver

A small desktop app that **computes the solution of a Kakuro puzzle**. You type in the clues of a puzzle from a book or
a pamphlet, press **Solve**, and see the solved grid. It also tells you whether the solution is unique, which is a good
way to find typing mistakes.

It is not an aid for solving a puzzle step by step: there is no digit entry in the white cells and there are no hints.

## Using the app

### Run it (Windows)

The Windows build is a single file, `Kakuro.Ui.exe`. It does not need an installer and does not need .NET to be installed.
Copy it anywhere and double-click it.

- It runs on 64-bit Windows 10 (version 1607 or newer) and Windows 11.
- The first start can take a few seconds longer, because the file unpacks some of its parts.
- Windows may show *"Windows protected your PC"*, because the file is not code-signed. Click **More info**, then **Run anyway**.

### Enter a puzzle

1. Choose the number of **rows** and **columns** (5 to 30 each). A new grid starts with a black first row and column.
2. Mark the black cells and type the sums of each black cell: the **down** sum is shown at the bottom left, the **right** sum at the
   top right, like in the printed puzzle.
3. Press **Solve**. The digits appear in the white cells, and a message tells you the outcome.

Entering works with the keyboard, so a whole puzzle can be typed quickly:

| Key | Action |
|---|---|
| Arrow keys, mouse click | Select a cell |
| `B` | Switch the selected cell between black and white |
| Digits | Type the **down** sum of a black cell (1 to 45) |
| `Tab` | Switch between the down sum and the right sum |
| `Enter` | Confirm the sum and go to the next cell (row by row) |
| `Esc` | Cancel the sum that is being typed |
| `Backspace` | Delete the last digit; before typing, delete the whole sum |
| `Ctrl+Enter` | Solve |
| `Ctrl+O` / `Ctrl+S` | Open / save a puzzle file |

On a Mac, use `Cmd` instead of `Ctrl`.

The panel at the bottom lists the **problems** of the puzzle while you type. Cells with an **error** (red) must be fixed before
the puzzle can be solved, for example a sum that can't be reached with that many different digits. White cells that are part
of no sum (orange) are only a **warning**: they stay empty.

### What the result means

| Message | Meaning |
|---|---|
| Solved. The solution is unique. | Exactly one solution exists. |
| Solved, but there is more than one solution | One of them is shown. A real puzzle has exactly one, so check the sums for typing mistakes. |
| There is no solution | The sums contradict each other. Check them for typing mistakes. |

Large puzzles can take a while. **Cancel** stops the search. **Clear solution** removes the digits and keeps the clues.
**New grid** starts over with the default layout.

### Puzzle files

Puzzles can be saved and opened as `.kkr` text files. The format is simple enough to write by hand:

```
# Comments start with '#', blank lines are ignored.
5                  <- the size: one number for a square grid, or "rows,columns", for example 5,8
0,0,0,0            <- one line per black cell: row,column,downSum,rightSum (counted from 0)
0,3,19,0
1,2,11,16          <- a black cell with both sums
2,0,0,10           <- a sum of 0 means that there is no sum in that direction
```

Every position that is not listed is a white cell, so black cells without sums are listed too (`0,0,0,0`).

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The app is developed on macOS and runs on Windows, Linux
and macOS (UI framework: [Avalonia](https://avaloniaui.net)).

```
dotnet build                  # build everything
dotnet test                   # run the tests
dotnet run --project Kakuro.Ui    # start the app
```

### Single-file Windows build

```
dotnet publish Kakuro.Ui -p:PublishProfile=win-x64
```

This works on any operating system. The result is `Kakuro.Ui/bin/Release/net10.0/win-x64/publish/Kakuro.Ui.exe` (about 50 MB).
That one file is all that needs to be given to somebody. The other files in the folder (`.pdb`) are only for debugging.
The settings are in [win-x64.pubxml](Kakuro.Ui/Properties/PublishProfiles/win-x64.pubxml).

### Project structure

| Project | Content |
|---|---|
| `Kakuro/` | The library with all logic: puzzle model, validation, `.kkr` files and the solver. It has no UI code. |
| `Kakuro.Ui/` | The Avalonia app (MVVM). It only uses the public API of the library. |
| `Kakuro.Tests/` | Tests of the library. |
| `Kakuro.Ui.Tests/` | Tests of the view models. |

The library can be used by other programs, too:

```csharp
PuzzleDefinition puzzle = new(5, 5,
[
    new(new(0, 3), 19, null), new(new(0, 4), 21, null),
    // ... all black cells with their down and right sums (null = no sum)
]);

IReadOnlyList<PuzzleIssue> issues = PuzzleValidator.Validate(puzzle);   // check before solving
SolveResult result = KakuroSolver.Solve(puzzle);                        // result.Status, result.IsUnique, result[row, column]
```

[PLAN.md](PLAN.md) describes how the project was planned and built, with the decisions and the progress.
