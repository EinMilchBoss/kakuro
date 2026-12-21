# Kakuro Solver – Implementation Plan

This document is the single source of truth for turning this repository into
a **Kakuro solver library** plus a **Windows-friendly desktop UI**. It is written
so that a fresh session (human or AI) can pick it up without any other context.

## 0. How to use this document

- Work through the phases **in order**. Every step has a checkbox and a
  "Done when" criterion. Tick the box (`- [x]`) in the same commit that
  completes the step.
- Keep the build and tests green after **every** step (`dotnet build`,
  `dotnet test`, see [section 6](#6-conventions-and-commands)).
- Prefer one commit per step. Commit messages in this repo are short
  imperative sentences ending with a period, e.g. `Add rectangular grid support.`
- If a decision in here turns out to be wrong, change the plan first, then the
  code, and note it in the [status log](#9-status-log).
- Signatures in code blocks are **sketches**. Adjust names and details if
  something fits the code better, but keep the intent.

## 1. Goal

A person has a Kakuro puzzle from a quiz pamphlet or book and wants to verify /
solve it on their **Windows** machine. The app must make this quick:

1. Pick the grid size (rows × columns).
2. Mark black cells and type the clue sums (down / right).
3. Press **Solve** and see the solved puzzle.

Requirements:

- **No big installation** for end users: a single self-contained `.exe`
  (no .NET install, no installer).
- All business logic lives in the **`Kakuro` class library**. The UI is a thin
  layer on top (`Kakuro.Ui`).
- There is **no CLI**. End users never use it, so it gets removed.
- The app **only computes and shows the solution**. It is not an aid for solving a puzzle interactively: no digit entry in
  white cells, no hints, no checking of the user's own digits.

## 2. Decisions (already made, do not re-discuss)

| Topic | Decision |
|---|---|
| UI framework | **Avalonia 12** (latest stable on NuGet: `12.2.2`), desktop only. Reason: cross-platform, so it can be developed and run on the maintainer's **macOS** machine while shipping to Windows. WPF/WinForms were rejected because they can't run on macOS. MAUI/Uno are too heavy. Blazor WASM may become a second front-end later, but is out of scope. |
| UI pattern | **MVVM** with **CommunityToolkit.Mvvm** (`8.4.x`). View models must not depend on Avalonia types so they stay unit-testable. |
| Target framework | **`net10.0`** (LTS) for every project. Avalonia 12 supports it. |
| Grid shape | **Rectangular** grids (`rows × columns`) are supported everywhere, not only square ones. |
| CLI | **Removed entirely** (no `Program.cs`, no console printing, no `Print()` methods). |
| Distribution | Self-contained, single-file `win-x64` publish. Windows 10 (1607+) / 11. |
| Dev machine | macOS. Installed SDKs: .NET 10.0.405 and 11.0.101 (both build `net10.0`). |

## 3. Current state (baseline before this plan)

### 3.1 Repository layout

```
Kakuro/                 console app (OutputType Exe, net11.0) – will become the library
  Constraint.cs         a "run" of white cells with a sum + its possible digit sets
  Grid.cs               tile matrix + constraints; Grid.FromSetTiles(dimensions, setTiles)
  GridConversionResult.cs  success flag + list of problem strings
  GridConverter.cs      parses a .kkr FILE PATH into a Grid and validates it
  IPrintable.cs         console printing (to be removed)
  Possibilities.cs      9-bit set of digits 1..9
  PossibilitiesCalculator.cs  class is named `PossiblitiesCalculator` (typo is pre-existing)
  Program.cs            console entry point (to be removed)
  SetTile.cs / VarTile.cs / Tile.cs
  Solver.cs             constraint propagation + iterative backtracking
  kakuro.csproj         NOTE: lowercase file name on disk
Kakuro.Tests/           xUnit tests (19 tests, all passing at baseline), net11.0
  GridConverterTests.cs, SolverTests.cs
  TestData/PuzzleFile/*.kkr, TestData/Solver/*.kkr   (copied to output dir)
test.kkr                sample input of the console app (to be removed)
.vscode/tasks.json      builds Kakuro/Kakuro.csproj
.vscode/launch.json     "Debug Kakuro" launch config (already points at net10.0)
```

There is **no solution file** and **no README** yet.

### 3.2 Terminology and traps

- **Black cell / clue cell** = `SetTile` (has `DownSum` and `RightSum`; `null` means "no clue", the file format uses `0`).
  A `SetTile` with both sums `0` is a plain black cell.
- **White cell / fill-in cell** = `VarTile` (holds `Possibilities`; `Value` is non-null when exactly one digit is left).
- **Run / constraint** = `Constraint(sum, varTiles)`: consecutive white cells to the right of
  (or below) a clue cell, ending at a black cell or the grid border. Digits in a run are unique and add up to `sum`.
- Coordinates: `y` = row, `x` = column, both 0-based. `grid[y, x]` indexer.
- **Argument-order trap (fixed in step 2.2 follow-up):** the `.kkr` clue line is `y,x,downSum,rightSum`, but the constructor
  used to be `SetTile(x, y, rightSum, downSum)`. It is now `SetTile(row, column, downSum, rightSum)`.
- Every position **not** listed in a `.kkr` file is a white cell. Black cells without
  clues must be listed explicitly (`0,0,0,0`).
- `Solver` mutates the `VarTile`s of the `Grid` it was given and returns only `bool`
  (`true` = every white cell inside a run has a value, `false` = no solution).
  White cells that belong to **no** run are never filled (they are not in `_varTiles`).
- The "no digit repeats in a run" rule is only enforced for runs that have a clue.
- Run detection is implemented twice today: `Grid.CreateConstraint` and
  `GridConverter.CountVarTiles`. Avoid keeping two copies after the refactor.
- All dimension logic assumes a square grid (`Grid.Dimensions`, `GridConverter` bounds checks,
  `Grid.CreateConstraint` limit).

### 3.3 Current `.kkr` file format (v1)

```
# comments start with '#', blank lines and surrounding whitespace are ignored
5                     <- first non-ignorable line: grid dimension (integer >= 5)
0,0,0,0               <- y,x,downSum,rightSum  (one line per black cell)
0,3,19,0
1,2,11,16
```

Current validation (must keep working; existing tests assert these, including line numbers):

- dimension line missing / not an integer / `< 5`
- clue line does not have exactly 4 integers
- position outside the grid
- duplicate position (message mentions both line numbers)
- a clue with **no** white cells to fill
- a sum that cannot be reached with N different digits 1–9 (this also covers runs longer than 9 cells)
- problems carry the prefix `Line N: ` (1-based file line)

## 4. Target architecture

### 4.1 Projects

```
Kakuro.slnx                    (created with `dotnet new sln -n Kakuro`; .NET 10 SDK defaults to .slnx)
Kakuro/                        class library, net10.0, NO UI/console/file-dialog concerns
Kakuro.Tests/                  xUnit tests for the library, net10.0
Kakuro.Ui/                     Avalonia desktop app (WinExe), net10.0, references Kakuro
Kakuro.Ui.Tests/               xUnit tests for the view models, net10.0 (created in phase 4)
```

### 4.2 Public API of the library (sketch)

The UI talks to the library only through this surface. Everything else becomes
`internal` (`Grid`, `Tile`, `SetTile`, `VarTile`, `Possibilities`, `Constraint`,
`PossiblitiesCalculator`, the old `Solver`). Tests use the public API; only add
`InternalsVisibleTo("Kakuro.Tests")` if a test truly needs internals.

```csharp
namespace Kakuro;

public static class PuzzleLimits { public const int MinSize = 5; public const int MaxSize = 30; } // per axis

// A cell of the grid, 0-based.
public readonly record struct Position(int Row, int Column);

// A black cell. A sum of null means "no clue in that direction" (only the .kkr file format uses 0 for that).
public sealed record Clue(Position Position, int? DownSum, int? RightSum);   // e.g. new Clue(new(0, 1), 14, null)

public sealed record PuzzleDefinition(int Rows, int Columns, IReadOnlyList<Clue> Clues);
// Every cell that is not a Clue is a white cell.

public enum IssueSeverity { Error, Warning }
public enum ClueDirection { Down, Right }
public sealed record PuzzleIssue(
    IssueSeverity Severity, string Message, Position? Position = null, ClueDirection? Direction = null);

public static class PuzzleValidator
{
    public static IReadOnlyList<PuzzleIssue> Validate(PuzzleDefinition puzzle);
}

public sealed record PuzzleParseResult(PuzzleDefinition? Puzzle, IReadOnlyList<string> Problems)
{ public bool IsSuccess => Puzzle is not null && Problems.Count == 0; }

public static class PuzzleFile            // replaces GridConverter / GridConversionResult
{
    public static PuzzleParseResult Parse(string text);     // text, not a path: UI file pickers give streams
    public static string Serialize(PuzzleDefinition puzzle);
}

public enum SolveStatus { Solved, NoSolution }

public sealed class SolveResult
{
    public SolveStatus Status { get; }
    public bool? IsUnique { get; }           // null when uniqueness was not checked
    public int Rows { get; }
    public int Columns { get; }
    public int? this[int row, int column] { get; }   // null for black cells, uncovered white cells and NoSolution
}

public sealed record SolveOptions(bool CheckUniqueness = true);

public static class KakuroSolver
{
    // Throws ArgumentException if the puzzle has validation ERRORS (callers validate first),
    // throws OperationCanceledException when cancelled.
    public static SolveResult Solve(
        PuzzleDefinition puzzle, SolveOptions? options = null, CancellationToken cancellationToken = default);
}
```

### 4.3 File format v2 (backward compatible)

Only the size line changes:

```
5          <- square: 5 rows, 5 columns   (old files keep working)
5,8        <- rectangular: ROWS,COLUMNS    (same y,x order as the clue lines)
```

- Min 5 and max 30 per axis (`PuzzleLimits`); the old minimum of 5 stays.
- `Serialize` always writes `ROWS,COLUMNS`, then every black cell (including plain
  ones) as `y,x,downSum,rightSum`, sorted by row then column.
- Clue lines and comments are unchanged.

### 4.4 Validation rules (`PuzzleValidator`)

Errors (block solving; same rules as today plus geometry):

1. Rows/Columns outside `PuzzleLimits`.
2. Clue outside the grid.
3. Two clues at the same position.
4. A sum with no white cells to fill (`"The right sum 5 has no tiles to fill."`).
5. A sum that can't be reached with N different digits 1–9.

Warning (does **not** block solving or parsing):

6. A white cell that is part of **no** run (neither a right nor a down clue covers it). It would stay empty,
   and is almost always a forgotten black cell. This must be a warning, because existing test fixtures
   such as `trailing-newline.kkr` (one black cell, 24 white cells) must still parse successfully.

`PuzzleFile.Parse` keeps its own syntax checks and duplicate-position message (it knows line numbers),
then maps validator issues back to lines via `(Row, Column) → line number` and prefixes `Line N: `.
Problems are ordered by line number. Warnings are not reported as parse problems.

## 5. Phases

### Phase 1 – Restructure repository (no behaviour change)

- [x] **1.1 Fix csproj file name casing.** `git mv Kakuro/kakuro.csproj Kakuro/Kakuro.tmp.csproj && git mv Kakuro/Kakuro.tmp.csproj Kakuro/Kakuro.csproj`
  (two steps because macOS is case-insensitive). *Done when:* `git ls-files` shows `Kakuro/Kakuro.csproj` and the build works.
- [x] **1.2 Target `net10.0`.** In `Kakuro/Kakuro.csproj` and `Kakuro.Tests/Kakuro.Tests.csproj` set `<TargetFramework>net10.0</TargetFramework>`.
  Remove `<OutputType>Exe</OutputType>` from the library. *Done when:* `dotnet test Kakuro.Tests/Kakuro.Tests.csproj` passes (19 tests).
- [x] **1.3 Remove CLI code.** Delete `Kakuro/Program.cs`, `Kakuro/IPrintable.cs`, root `test.kkr`
  (it duplicates `TestData/Solver/5x5-unique.kkr`). Remove every `Print()` method and the
  `: IPrintable` base from `Tile`, `SetTile`, `VarTile`, `Constraint`, `Possibilities`, and any
  `using System.Text;` that becomes unused. *Done when:* build + tests pass and `grep -rn "Print\|IPrintable\|Console\." Kakuro` finds nothing.
- [x] **1.4 Add the solution file.** `dotnet new sln -n Kakuro` then `dotnet sln add Kakuro/Kakuro.csproj Kakuro.Tests/Kakuro.Tests.csproj`.
  *Done when:* `dotnet build` and `dotnet test` at the repo root work.
- [x] **1.5 Update VS Code config.** `.vscode/tasks.json`: build the solution instead of the single csproj (add a `test` task).
  `.vscode/launch.json`: remove the "Debug Kakuro" config (a library can't be launched; Phase 3 adds a UI config).
  *Done when:* the default build task works.

### Phase 2 – Make the library UI-ready (rectangular, structured API, immutable results)

Do these in order; keep tests green. Rewrite the existing tests to the new API as you go,
**preserving what they assert** (including line numbers in messages).

- [x] **2.1 Rectangular grids in the internals.** `Grid.Dimensions` → `Rows` + `Columns`;
  `Grid.CreateConstraint` limit: right runs use `Columns - x`, down runs use `Rows - y`;
  `GridConverter` bounds checks and `CountVarTiles` use rows/columns.
  Support the v2 size line (`N` or `ROWS,COLUMNS`, see 4.3), update its error message, and add `PuzzleLimits`.
  Tests: new fixtures in `TestData/PuzzleFile/` (e.g. `rectangular-size.kkr`, `rectangular-out-of-range.kkr` where
  a position valid for the longer axis is rejected for the shorter one, `size-too-large.kkr`) and a rectangular solver
  fixture (e.g. 5 rows × 7 columns; build it by choosing a filled solution, deriving the clues, and asserting
  `AssertAllConstraintsHold` rather than an exact grid).
  *Done when:* all old tests pass (with `Dimensions` assertions adapted) and the new rectangular tests pass.
- [x] **2.2 `PuzzleDefinition`, `Clue`, `PuzzleValidator`.** Implement the types from 4.2 and the rules from 4.4.
  Build the `Grid` from a validated `PuzzleDefinition` (e.g. `Grid.FromPuzzle`) so run detection exists **once**;
  the validator should reuse it rather than re-implementing `CountVarTiles`.
  Re-point the file parser (now `PuzzleFile.Parse(string text)`, replacing `GridConverter` + `GridConversionResult`) to
  produce a `PuzzleDefinition` and use the validator, keeping the `Line N: ` messages (see 4.4).
  Tests: validator tests built from `PuzzleDefinition`s directly (each rule 1–6, including that rule 6 is a warning);
  the existing `GridConverterTests` become `PuzzleFileTests` (read fixture text with `File.ReadAllText`).
  *Done when:* all converter/parse expectations still hold and validator tests pass.
- [x] **2.3 `PuzzleFile.Serialize`.** Implement the v2 writer (see 4.3). Test: round trip
  `Parse(Serialize(p))` equals `p` for a square and a rectangular puzzle (compare rows, columns and clues).
  *Done when:* round-trip tests pass.
- [x] **2.4 `KakuroSolver` façade + `SolveResult`.** Wrap the existing `Solver`: validate (throw `ArgumentException`
  on errors), build the grid, solve, copy values into an immutable `SolveResult`. The façade never exposes `Grid`/`VarTile`.
  Rewrite `SolverTests` to go through `PuzzleFile.Parse` → `KakuroSolver.Solve` → `result[row, column]`
  (the expected `int?[,]` in the current `Solve_UniquePuzzle_FindsTheOnlySolution` stays valid).
  *Done when:* the three existing solver scenarios (unique, several solutions, unsolvable) pass through the public API.
- [x] **2.5 Cancellation.** Pass the `CancellationToken` into the solver; call `ThrowIfCancellationRequested()` in
  the guess loop and once per propagation pass. Test with an already-cancelled token
  (`Assert.Throws<OperationCanceledException>`).
  *Done when:* the test passes and normal solves are unaffected.
- [x] **2.6 Uniqueness check.** With `SolveOptions.CheckUniqueness` (default `true`): after the first solution, keep
  backtracking (treat the found solution as a failure) until a second solution is found or the search space is exhausted.
  `IsUnique = false` as soon as a second one exists. When the option is off, `IsUnique` is `null`.
  Tests: `5x5-unique.kkr` → `IsUnique == true`; `5x5-full-block.kkr` → `false`; option off → `null`.
  Timing on a large puzzle is **not** measured here (do not generate random puzzles for it, that takes hours): check it with a real
  large puzzle when the UI exists (phase 5) and let the UI default to off if it is slow.
  *Done when:* tests pass.
- [x] **2.7 Lock down the public surface.** Make everything not listed in 4.2 `internal`
  (`Grid`, `Tile`, `SetTile`, `VarTile`, `Possibilities`, `Constraint`, `PossiblitiesCalculator`, old `Solver`).
  Fix tests that still touch internals by going through the public API.
  *Done when:* the build and all tests pass with no public type outside 4.2 (check with `dotnet build` and a quick review).

### Phase 3 – UI project skeleton

- [x] **3.1 Create the Avalonia app.** Install templates: `dotnet new install Avalonia.Templates`; check the names with
  `dotnet new list avalonia`; create the MVVM template named `Kakuro.Ui` in `Kakuro.Ui/` (desktop only; no mobile/browser heads).
  Set `<TargetFramework>net10.0</TargetFramework>`, keep nullable + implicit usings, add a `ProjectReference` to `../Kakuro/Kakuro.csproj`,
  add the project to `Kakuro.slnx`. Make sure `CommunityToolkit.Mvvm` is referenced (add it if the template does not) and that
  compiled bindings are on (`<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>`, `x:DataType` on views).
  *Done when:* `dotnet run --project Kakuro.Ui` opens a window on macOS and `dotnet build` of the whole solution passes.
- [x] **3.2 VS Code launch config.** Add a launch configuration for `Kakuro.Ui` (`coreclr`, program `Kakuro.Ui/bin/Debug/net10.0/Kakuro.Ui.dll`)
  and a `dotnet build` pre-launch task. *Done when:* F5 starts the app.
- [x] **3.3 Prove the library link.** Temporarily show something from the library in the main window (e.g. solve the
  5×5 sample from section 7 on button click) to prove the reference works; replace it in phase 4/5.
  *Done when:* the sample solution is visible in the window.

### Phase 4 – Grid editor

Create `Kakuro.Ui.Tests` (xUnit, `net10.0`, references `Kakuro.Ui` and `Kakuro`) at the start of this phase and add it to the solution.
Put logic in view models so it can be tested without a UI. File dialogs and other UI services go behind small interfaces
(e.g. `IFilePickerService`) implemented in the view layer.

- [x] **4.1 View models.**
  - `CellViewModel`: `Row`, `Column`, `IsBlack`, `DownSum` (`int?`), `RightSum` (`int?`), `Value` (`int?`, solution digit),
    `HasError`, `ErrorMessage`, `IsSelected`.
  - `MainViewModel`: `Rows`, `Columns` (bounded by `PuzzleLimits`), `Cells` (flat `ObservableCollection<CellViewModel>`, row-major),
    `SelectedCell`, plus methods to build a `PuzzleDefinition` from the cells and to load a `PuzzleDefinition` into the cells.
  - New grid: row 0 and column 0 are black (standard Kakuro), everything else white. Resizing keeps existing cells that still fit,
    new cells are white, and any displayed solution is cleared.
  - Any edit of a clue or cell type clears a displayed solution.
  *Done when:* view-model tests cover resize behaviour, building the `PuzzleDefinition` and clearing the solution on edit.
- [x] **4.2 Grid rendering.** `ItemsControl` with a `UniformGrid` panel (`Columns` bound to `MainViewModel.Columns`) inside a
  `ScrollViewer`; fixed square cells (≈ 44 px). White cell: light background, shows `Value` if solved.
  Black cell: dark background, diagonal line, down sum bottom-left, right sum top-right (standard Kakuro notation).
  Selected cell has a visible border. Error cells have a red border/tooltip.
  *Done when:* resizing from 5×5 to 12×20 shows the right grid and scrolls when large.
- [x] **4.3 Fast entry.** Top bar: NumericUpDown for rows and columns (`PuzzleLimits.MinSize..MaxSize`).
  Keyboard: arrow keys move the selection; `B` toggles black ↔ white; on a black cell, typing a digit starts editing the **down**
  sum, `Tab` switches to the **right** sum, `Enter` commits and moves one cell to the right, `Esc` cancels. Mouse: click selects.
  Sums accept empty or 1–45. This is the key usability feature, so test it manually with the sample puzzle (typing a whole
  5×5 should take well under a minute).
  *Done when:* the 5×5 sample from section 7 can be entered with the keyboard only.
- [x] **4.4 Live validation.** After every change run `PuzzleValidator.Validate`; mark the affected cells (clue cell for clue
  issues, the white cell for rule 6) and show a collapsible list "N problems" with the messages. Errors disable **Solve**;
  warnings don't. *Done when:* a clue without white cells, an unreachable sum and an uncovered white cell are each flagged on the right cell.

### Phase 5 – Solving

- [x] **5.1 Solve command.** Async command (`CommunityToolkit.Mvvm` `[RelayCommand(IncludeCancelCommand = true)]`) that runs
  `KakuroSolver.Solve` in `Task.Run` with a `CancellationToken`, shows a busy indicator and a **Cancel** button, and disables editing while running.
  *Done when:* the UI stays responsive during a long solve and cancel works.
- [x] **5.2 Show the result.** Write `SolveResult` values into the cells. Status line messages:
  solved + unique / solved but **multiple solutions** exist (the puzzle is probably mistyped or badly designed) /
  **no solution** (check your clues) / cancelled. *Done when:* each of the four outcomes shows a clear message.
- [x] **5.3 Clean-up commands.** "Clear solution" (keeps clues) and "New grid" (reset to the default layout, with a confirmation
  if the user entered something). *Done when:* both work and are covered by view-model tests.

### Phase 6 – Persistence and polish

- [x] **6.1 Open / Save `.kkr`.** Toolbar buttons + `Ctrl+O` / `Ctrl+S` using Avalonia's `StorageProvider` through an interface.
  Open uses `PuzzleFile.Parse` and shows the parse problems (with line numbers) in a dialog on failure; Save uses `PuzzleFile.Serialize`.
  *Done when:* the fixtures in `Kakuro.Tests/TestData/Solver/` open and solve, and a saved file reopens identically.
- [x] **6.2 "Check my entries" — dropped.** The maintainer decided the app only computes the result; it is not a tool for solving
  the puzzle interactively, so there is no digit entry in white cells and no checking of the user's own digits. Do not add it.
- [x] **6.3 Polish.** Window title ("Kakuro Solver"), app icon, minimum window size, sensible default window size,
  keyboard shortcut for Solve, friendly error message if the solver throws unexpectedly.

### Phase 7 – Packaging and CI

- [x] **7.1 Publish command.** Verify locally (works from macOS):
  `dotnet publish Kakuro.Ui -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`
  and put the settings into the `.csproj` (or a publish profile) so the command is short. Do **not** enable trimming at first
  (Avalonia + trimming needs extra care); evaluate `EnableCompressionInSingleFile`/trimming only if the size matters.
  *Done when:* a single `Kakuro.Ui.exe` is produced.
- [x] **7.2 Test on real Windows — out of scope** (decided by the maintainer). Not part of this project's plan; do not add it.
- [x] **7.3 CI and release workflow — out of scope** (decided by the maintainer). No GitHub Actions workflows and no release
  automation; the `.exe` is built locally with the command from 7.1. Do not add it.
- [x] **7.4 README.** Short `README.md`: what it is, download + run on Windows (incl. SmartScreen note), how to enter a puzzle,
  the `.kkr` format (section 4.3), how to build/test/publish. *Done when:* a new user can follow it without help.

## 6. Conventions and commands

- C#: file-scoped namespaces, primary constructors where already used, collection expressions (`[]`), nullable enabled,
  implicit usings. Comments explain the *why* in plain English and are sparse (see `Solver.cs` for the existing style).
- Documentation comments describe what a type or method does and what it expects. They never mention who calls or uses it
  (the caller knows the callee, not the other way around).
- Naming: coordinates are always `Row, Column` in that order (parameters, properties, tuples, `Position`); sums are always
  `DownSum, RightSum`. Nullable optional arguments go last with a `null` default.
- Tests: xUnit 2.9.3, `[Fact]`/`[Theory]`, `// Arrange` `// Act` `// Assert` blocks, names like
  `Method_Scenario_Expectation`. `.kkr` fixtures live in `Kakuro.Tests/TestData/<Area>/` and are copied to the output directory
  (`<None Include="TestData\**\*.kkr" CopyToOutputDirectory="PreserveNewest" />`).
  Add tests for new behaviour only; don't duplicate cases.
- Commands (run from the repo root):
  - `dotnet build`
  - `dotnet test` (baseline before this plan: **19 passed**, output language is German on the maintainer's machine)
  - `dotnet run --project Kakuro.Ui`
- Never commit build output (`bin/`, `obj/` are already ignored via `.gitignore`).

## 7. Manual test puzzle (5×5, unique solution)

File `Kakuro.Tests/TestData/Solver/5x5-unique.kkr`. Row/column 0-based. `↓` = down sum, `→` = right sum, `■` = plain black cell,
`.` = white cell.

```
        c0     c1     c2        c3      c4
r0      ■      ■      ■         ↓19     ↓21
r1      ■      ↓13    ↓11 →16   .       .
r2      →10    .      .         .       .
r3      →21    .      .         .       .
r4      →17    .      .         ■       ■
```

Expected solution (`-` = black cell):

```
- - - - -
- - - 7 9
- 1 2 3 4
- 3 1 9 8
- 9 8 - -
```

## 8. Risks and open points

- **Solver speed on large puzzles.** Large grids (e.g. 20×30) may take long with plain backtracking, and the uniqueness check
  explores more of the search tree. That's why cancellation (2.5) exists and why `CheckUniqueness` is optional.
  Measure in 2.6; if needed, improve the solver later (not part of this plan).
- **Avalonia 12 template details** may differ from older docs (project layout, package names). Verify with
  `dotnet new list avalonia` and the official docs at <https://docs.avaloniaui.net> instead of assuming Avalonia 11 behaviour.
- **Single-file + Avalonia native libraries:** needs `IncludeNativeLibrariesForSelfExtract=true`; the first start extracts
  native files, so first launch may be slightly slower.
- **Unsigned exe:** Windows SmartScreen will warn. Code signing is out of scope.
- **Pre-existing typo** `PossiblitiesCalculator` is intentionally left alone unless the class is touched anyway.

## 9. Status log

Append a line per finished step or notable decision (date, step id, note).

- 2026-12-20 – Plan created. Baseline: 19 tests passing on `net11.0`; no solution file; no CI; no README.
- 2026-12-20 – Phase 1 done (steps 1.1–1.5): csproj renamed to `Kakuro.csproj`, both projects on `net10.0`, CLI removed, `Kakuro.slnx` added, VS Code tasks updated (`launch.json` now has no configurations until phase 3). `dotnet build`/`dotnet test` at the root: 19 passed.
- 2026-12-20 – Step 2.1 done: `Grid` has `Rows`/`Columns`, `GridConverter` accepts `N` or `ROWS,COLUMNS` (5–30 per axis, `PuzzleLimits`), rectangular fixtures + tests added (`rectangular-*.kkr`, `size-*.kkr`). 26 tests passing. `GridConverter.TryParseSize` is the place to adapt when step 2.2 moves parsing into `PuzzleFile`.
- 2026-12-20 – Step 2.2 done: added `PuzzleDefinition`/`Clue`/`PuzzleIssue`, `PuzzleValidator` (rules 1–6), `PuzzleFile.Parse(string)` (replaces `GridConverter`/`GridConversionResult`), shared run detection in `Runs` (used by `Grid.FromPuzzle` and the validator). `GridConverterTests` → `PuzzleFileTests`, fixtures moved to `TestData/PuzzleFile/`, new `PuzzleValidatorTests`. 37 tests passing. Types are still `public`; step 2.7 locks them down. `Serialize` comes in 2.3.
- 2026-12-20 – Follow-up to 2.2: added `Position` (`readonly record struct`) and `Clue.Position`; `PuzzleIssue` is now `(Severity, Message, Position? = null, Direction? = null)`; `Runs.Find` returns `List<Position>`; `Tile`/`SetTile`/`VarTile`/`Grid` use `Row, Column` (properties `Row`/`Column` instead of `X`/`Y`) and `SetTile` takes `(row, column, downSum, rightSum)`. 37 tests passing.
- 2026-12-20 – Tooling note: after renaming `kakuro.csproj` (via `Kakuro.tmp.csproj`) the C# Dev Kit workspace stopped loading the `Kakuro` project (see `C# Dev Kit.log`: "Failed to sync solution for delete of Kakuro.tmp.csproj"), which showed up as false red squiggles in the test project. Fix: "Developer: Reload Window" in VS Code. The CLI build/tests were never affected.
- 2026-12-20 – `Clue` is now `Clue(Position Position, int DownSum, int RightSum)` (no convenience constructor; call sites use `new(new(row, column), downSum, rightSum)`); there are no separate `Row`/`Column` properties (single source of truth for the location). 37 tests passing.
- 2026-12-20 – Step 2.3 done: `PuzzleFile.Serialize` writes `ROWS,COLUMNS` and all clues (sorted by row, column, invariant culture, `\n` line ends, no validation). Tests: exact output and parse → serialize → parse round trip for `5x5-unique`, `rectangular-5x7`, `rectangular-7x5`. 41 tests passing.
- 2026-12-20 – Step 2.4 done: `KakuroSolver.Solve(PuzzleDefinition)` (validates, throws `ArgumentException` on errors, builds the `Grid`, runs the old `Solver`) returns the immutable `SolveResult` (`Status`, `Rows`, `Columns`, indexer). `SolverTests` now only use the public API (`PuzzleFile.Parse` → `KakuroSolver.Solve` → `result[row, column]`). `SolveOptions`/cancellation come in 2.5/2.6. 42 tests passing.
- 2026-12-20 – Step 2.5 done: `Solver.Solve(CancellationToken)` checks the token once per guess-loop iteration and once per propagation pass; `KakuroSolver.Solve(puzzle, cancellationToken = default)` throws `OperationCanceledException`. Test with an already-cancelled token. Step 2.6 inserts `SolveOptions? options` before the token (as in section 4.2), so callers passing a token positionally must be adapted then. 43 tests passing.
- 2026-12-20 – Step 2.6 done: `Solver.Solve(maxSolutions, token)` counts up to N solutions (backtracking continues after a found solution; the tiles hold the first one afterwards). `KakuroSolver.Solve(puzzle, SolveOptions? options = null, CancellationToken = default)`; `SolveOptions(CheckUniqueness = true)`; `SolveResult.IsUnique` (`null` if unchecked or no solution). Tests cover unique, several solutions, unchanged first solution, option off, no solution. 48 tests passing. **Not done:** timing on a large puzzle (the plan asked for it). Generating random 10–25 sized puzzles took far too long and was abandoned on request; instead measure with a real puzzle in phase 5 and decide there whether the UI defaults the uniqueness check to off.
- 2026-12-20 – Step 2.7 done: `Grid`, `Tile`, `SetTile`, `VarTile`, `Possibilities`, `Constraint`, `PossiblitiesCalculator` and `Solver` are `internal`; the tests only use the public API (no `InternalsVisibleTo`). 48 tests passing. **Phase 2 is complete.** Working rule from the maintainer: make all file changes with the edit/create tools so they are visible as diffs in the IDE (no scripted rewrites with sed/python).
- 2026-12-20 – Phase 3 done (3.1–3.3): `Kakuro.Ui` created with `dotnet new avalonia.mvvm -f net10.0 -m CommunityToolkit` (Avalonia 12.2.2, `Avalonia.Themes.Fluent2`, CommunityToolkit.Mvvm 8.4.2, `AvaloniaUI.DiagnosticsSupport` in Debug only), `ProjectReference` to `Kakuro`, compiled bindings on, added to `Kakuro.slnx`; launch config "Debug Kakuro.Ui" added. Template notes: it uses C# partial properties (`[ObservableProperty] public partial string X { get; set; }`), a reflection-based `ViewLocator` (not trim-friendly, see phase 7) and has no `ImplicitUsings`. `MainWindow` has a temporary "Solve sample" button + `MainViewModel.SolveSample` that solves the 5×5 sample; phase 4/5 replace it. Build: 0 warnings; 48 tests passing; the app starts without errors (the click on the button was **not** verified visually by the assistant).
- 2026-12-20 – Step 4.1 done: new project `Kakuro.Ui.Tests` (xUnit, references `Kakuro` and `Kakuro.Ui`, in `Kakuro.slnx`); `ImplicitUsings` enabled in `Kakuro.Ui`. `CellViewModel(row, column, isBlack, downSum, rightSum)` with observable `IsBlack`/`DownSum`/`RightSum`/`Value`/`IsSelected` (sums are kept when a cell becomes white). `MainViewModel`: `Rows`/`Columns` (setters call `Resize`, clamped to `PuzzleLimits`, the bound control is re-notified even if the size is unchanged), `Cells` (`IReadOnlyList`, replaced as a whole on resize/load instead of an `ObservableCollection`, so the view reacts to the `Cells` notification), `SelectedCell`, `ToPuzzle()`, `Load(PuzzleDefinition)`, `ClearSolution()`. Editing `IsBlack`/`DownSum`/`RightSum` and resizing clear the solution; setting `Value` does not. Deviation from the 4.1 text: `HasError`/`ErrorMessage` are added in step 4.4 where they are used. The temporary `Result`/`SolveSample` stay in `MainViewModel` until step 4.2 replaces the window. 15 new tests, 63 in total passing.
- 2026-12-21 – `Clue.DownSum`/`Clue.RightSum` are now `int?` (`null` = no clue) instead of `0`; `0` only exists in the `.kkr` file format: `PuzzleFile.Parse` maps `0` to `null`, `Serialize` writes `null` as `0`. A `0` passed through the API is a validation error ("can't be reached"). `SetTile` takes `int?` sums too. The UI mapping (`?? 0`, `ToSum`) is gone. New tests: `Parse_SumOfZero_MeansNoSum` and a zero-sum case in `PuzzleValidatorTests`. 65 tests passing (50 library + 15 UI).
- 2026-12-21 – Step 4.2 done: `Views/CellView.axaml` (44×44 `UserControl`; styles `Border.cell`, `.black`, `.selected`, bound with `Classes.black="{Binding IsBlack}"`; white cell shows `Value`, black cell shows the diagonal line, `RightSum` top right and `DownSum` bottom left) and `Views/MainWindow.axaml` (title "Kakuro Solver", 900×700; top bar with `NumericUpDown` for rows/columns bound to `Rows`/`Columns` with `MinSize`/`MaxSize` from the view model; `ScrollViewer` > `ItemsControl` with `UniformGrid Columns="{Binding Columns, x:DataType=vm:MainViewModel}"` and an explicit `DataTemplate` for `CellView`, so the reflection-based `ViewLocator` is not used for cells). The temporary "Solve sample" code was removed from `MainViewModel`. Moved forward from 4.3: the rows/columns spin boxes. **Not** yet done (still 4.3): click/keyboard selection (selection is only displayed), `HasError` styling (4.4). Verified by rendering the window offscreen with `Avalonia.Headless` + Skia in a throwaway console project outside the repo (5×5 sample with a selected cell and a digit, then 12×20 which scrolls horizontally); `screencapture` is not permitted in this environment, so this is how to check UI changes visually: `AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })`, show the window, `CaptureRenderedFrame()` and save a PNG.
- 2026-12-21 – Step 4.3 done: keyboard and mouse entry. `CellViewModel` got an edit buffer (`BeginEdit(direction)`, `AppendDigit`, `RemoveLastDigit`, `CommitEdit`, `CancelEdit`, `EditingDirection`, `EditText`, `IsEditing*`) and the display texts `DownSumText`/`RightSumText` (typed digits while editing, `_` for an empty buffer); digits that would give a sum outside 1–45 are ignored (so a sum never starts with 0). `MainViewModel` got the key-level methods `MoveSelection(rowDelta, columnDelta)` (clamped, selects the first cell if nothing is selected), `ToggleSelectedCell` (B), `TypeDigit` (on a black cell; starts the down sum), `RemoveDigit` (Backspace/Delete: last digit while editing, otherwise clears both sums of a black cell), `EditNextSum` (Tab: starts the right sum; after the right sum it ends editing; on a white cell nothing), `Confirm` (Enter: commits and selects the next cell in reading order, **wrapping to the next row**, stays on the last cell) and `CancelEdit` (Esc). Selecting another cell commits a pending edit. `MainWindow.axaml.cs` only maps keys to these methods (tunnelled `KeyDown`, ignored while a `TextBox` such as the size boxes has the focus and when modifier keys are pressed; digits also from the numpad), selects the clicked cell (`PointerPressed` on the `ItemsControl`, then focuses the scroll area) and scrolls the selected cell into view (the cell size 44 is duplicated in `CellView.axaml` and `MainWindow.axaml.cs`). The edited sum is highlighted (yellow, underlined); a hint line lists the keys. Tests: `CellViewModelTests`, `QuickEntryTests` (including a keys-only entry of the whole 5×5 sample that is then solved uniquely). Additionally verified in a throwaway headless project with real key and mouse events sent to the window (`KeyPressQwerty`, `MouseDown`): the sample entered with the keyboard produced exactly the sample puzzle, which solved uniquely; a click selected the right cell. 90 tests passing (50 library + 40 UI).
- 2026-12-21 – Step 4.4 done (**Phase 4 complete**): `MainViewModel.Validate()` runs `PuzzleValidator.Validate(ToPuzzle())` in the constructor, after `Resize`/`Load` and whenever a **committed** `IsBlack`/`DownSum`/`RightSum` changes (not while digits are being typed). It sets `HasError`/`HasWarning`/`IssueMessage` on the affected `CellViewModel`s (errors at the clue cell, the uncovered-tile warning at the white cell; a cell with an error does not also show a warning) and exposes `Problems` (texts such as "Error in row 2, column 5: …", **rows/columns counted from 1** for the user), `ErrorCount`, `WarningCount`, `HasErrors`, `CanSolve` (= no errors; warnings don't block) and `ProblemsSummary` ("No problems", "1 error", "2 errors, 8 warnings"). `CellView`: black cell with an error has a dark red background, an uncovered white tile an orange background, tooltip with the messages (`ToolTip.Tip`); the blue selection border stays visible. `MainWindow`: collapsed `Expander` above the key hint with the summary (red when there are errors) and the scrollable list. The validator's warning text no longer contains coordinates ("The tile is not part of any sum and will stay empty."), because `PuzzleIssue.Position` carries them. The Solve button itself comes in step 5.1; it must bind to `CanSolve`. Tests: `ValidationTests` (new grid = 16 warnings, valid sample = no problems, no tiles / unreachable sum / uncovered tile, 1-based texts, resize, validation only on confirm). Verified visually offscreen (warnings, errors, expanded list). 98 tests passing (50 library + 48 UI).
- 2026-12-21 – Follow-up to 4.3 (maintainer feedback): `Tab` now **cycles** between the sums of the selected black cell (down → right → down …; without an edit in progress it starts with the right sum, which is the shortcut for right-only clues; `Enter`/`Esc`/arrows end editing). To make cycling safe, an edit that was begun but not typed into **keeps** the sum (`CellViewModel.HasTypedDigits`; the previous sum stays visible, highlighted); the first digit replaces the sum, `Backspace` before typing removes the whole sum, so it behaves like selected text. Before this change an untouched edit emptied the sum on confirm. Hint line updated. 102 tests passing (50 library + 52 UI).
- 2026-12-21 – Step 5.1 done: `MainViewModel.SolveAsync(CancellationToken)` with `[RelayCommand(CanExecute = nameof(CanSolve), IncludeCancelCommand = true)]` (generates `SolveCommand` and `SolveCancelCommand`; `Validate()` calls `SolveCommand.NotifyCanExecuteChanged()`). It first commits a sum that is being typed (which can make the puzzle invalid; then nothing is solved), clears the old solution, sets `IsSolving`, runs the solver in `Task.Run` and writes the digits of the `SolveResult` into the white cells (`ShowSolution`); `OperationCanceledException` is swallowed (puzzle stays unsolved), `IsSolving` is reset in `finally`. While `IsSolving`, `Resize`, `Load`, `ToggleSelectedCell`, `TypeDigit`, `RemoveDigit` and `EditNextSum` do nothing (selection and cancelling still work) and the command can't run twice (`AsyncRelayCommand` default). Testing seam: `MainViewModel(Func<PuzzleDefinition, CancellationToken, SolveResult> solve)`; the parameterless constructor (needed by `App` and the designer) uses `KakuroSolver.Solve(puzzle, cancellationToken: …)` with the default options, i.e. the uniqueness check is **on**. Window: toolbar got a **Solve** button (hidden while solving, disabled via `CanExecute` when there are errors), a **Cancel** button and an indeterminate `ProgressBar` (both only while solving); the size boxes are disabled while solving. Status messages (unique / several solutions / no solution / cancelled) are step 5.2 — currently a "no solution" simply leaves the cells empty. Tests: `SolveCommandTests` (solution shown, no solution, blocked edits during a solve, cancel, `CanExecute` follows errors, typed invalid sum prevents solving, solving again). Verified offscreen: busy state and solved state. Not measured: solve time of large puzzles (still open from step 2.6, check with a real large puzzle before deciding whether the uniqueness check should default to off). 109 tests passing (50 library + 59 UI).
- 2026-12-21 – Step 5.2 done: status line. `StatusKind` enum (`None`, `Info`, `Success`, `Warning`, `Error`; own file) and `MainViewModel.StatusMessage`/`StatusKind` (+ `HasStatus`, `IsStatusSuccess`/`IsStatusWarning`/`IsStatusError` for styling). Messages: "Solving…" (info), "Solved. The solution is unique." (success), "Solved, but there is more than one solution and only one of them is shown. Check the sums for typing mistakes." (warning; the shown solution is the first one found), "There is no solution. Check the sums for typing mistakes." (error; cells stay empty), "Solving was cancelled." (info), "The puzzle has errors and can't be solved. See the problems below." (error; when a sum that was still being typed made the puzzle invalid). `ClearSolution()` now also removes the status, so every edit, resize and `Load` hides a stale message. `MainWindow`: text line under the toolbar, only visible when there is a message, coloured green/orange/red (`TextBlock.success/.warning/.error` styles). Tests: `SolveStatusTests` (each outcome, "Solving…", errors, status removed by edit/resize/load). Verified offscreen (warning and error rendering). 118 tests passing (50 library + 68 UI).
- 2026-12-21 – Step 5.3 done (**Phase 5 complete**): `ClearSolutionCommand` (the existing public `ClearSolution()` is now also a `[RelayCommand]`; removes digits and the status, keeps the clues) and `NewGridCommand` (`NewGridAsync`: replaces all cells with the default layout — first row/column black, no sums — **keeping the current rows/columns**; clears selection, solution and status). Both are disabled while solving (`IsSolving` has `[NotifyCanExecuteChangedFor]`). Confirmation: if `HasEnteredData` (any cell whose black/white state differs from the default layout, or any sum; digits of a solution and the size do not count) and a `DialogService` is set, the user is asked "Discard the black cells and sums you entered?"; "No" changes nothing; without a `DialogService` (tests, designer) nothing is asked. A sum being typed is discarded. New abstraction `Kakuro.Ui.Services.IDialogService` (`Task<bool> ConfirmAsync(title, message)`; the view model only knows the interface), implemented by `Services/DialogService` (shows `Views/ConfirmDialog`, a small modal window with Yes (Enter) / No (Esc) via `ShowDialog<bool>(owner)`); `MainWindow` sets `viewModel.DialogService = new DialogService(this)` when the data context is set. Toolbar: "Clear solution" and "New grid" buttons next to Solve. Tests: `GridCommandsTests` with a fake `IDialogService`. Verified offscreen with the real dialog through the real service. Reuse `IDialogService`/`DialogService` for further dialogs (e.g. showing parse problems in step 6.1); file pickers are a separate service. 126 tests passing (50 library + 76 UI).
- 2026-12-21 – Step 6.1 done: open and save. `Services/IFilePickerService` (`OpenAsync() → TextFile?` (name + text; null = cancelled), `SaveAsync(suggestedName, text) → string?` (saved file name; null = cancelled); it deals in text so the view model never sees Avalonia storage types; IO failures are `IOException`/`UnauthorizedAccessException`) implemented by `Services/FilePickerService` (Avalonia `StorageProvider`, filter `*.kkr` + all files, UTF-8 without BOM, `SetLength(0)` before writing because an existing file can be longer). `IDialogService` got `ShowMessageAsync(title, message)` (`Views/MessageDialog`: scrollable text + OK; used for parse problems and IO errors). `MainViewModel`: `FilePickerService` and `FileName` (name of the last opened/saved file, shown nowhere yet; suggested for the next save, default `puzzle.kkr`), commands `OpenCommand` (picks, parses with `PuzzleFile.Parse`; on problems shows all of them with their line numbers and changes nothing; only after a valid parse asks to discard entered data; `Load`s; disabled while solving) and `SaveCommand` (confirms a sum being typed, writes `PuzzleFile.Serialize(ToPuzzle())`, **also for puzzles with problems** so work in progress can be saved), `New grid` forgets `FileName`; shared helper `ConfirmDiscardAsync`. Window: "Open…" and "Save…" buttons and shortcuts `Ctrl+O`/`Ctrl+S` and `Cmd+O`/`Cmd+S` (`Window.KeyBindings`). Tests: `FileCommandsTests` with `FakeFilePickerService` (shared fakes in `Fakes.cs`), including a save → new grid → open round trip and all solver fixtures (`Kakuro.Ui.Tests.csproj` links `Kakuro.Tests/TestData/Solver/*.kkr`) opened and solved with the expected status. Verified offscreen: toolbar, problems dialog, and that Ctrl+O/Ctrl+S reach the commands. **Not verified by the assistant:** the real system file dialogs of `FilePickerService` (they can't be run offscreen) — try Open/Save by hand, including overwriting a longer existing file. 144 tests passing (50 library + 94 UI).
- 2026-12-21 – Step 6.2 **dropped** on request: the app only computes the result and is not an interactive solving aid (also written into section 1). Step 6.3 done (**Phase 6 complete**): own app icon `Kakuro.Ui/Assets/kakuro.ico` (a dark clue cell with diagonal, a white 9 and a yellow 7; multi-size, generated once with Pillow; the template's `avalonia-logo.ico` was removed) used by the three windows and as `<ApplicationIcon>` of the executable; window title `MainViewModel.WindowTitle` ("Kakuro Solver" or "<file> – Kakuro Solver"); shortcut `Ctrl+Enter` / `Cmd+Enter` for Solve (listed in the key hint line); an unexpected exception of the solver becomes the error status "Solving failed unexpectedly: …" instead of crashing (`IsSolving` is reset, Solve stays usable). Minimum/default window size were already set in 4.2. Tests: unexpected solver failure, window title. Verified offscreen: title, icon loaded, Ctrl+Enter solves. 146 tests passing (50 library + 96 UI).
- 2026-12-21 – Steps 7.1 and 7.4 done. 7.1: the settings are in the publish profile `Kakuro.Ui/Properties/PublishProfiles/win-x64.pubxml` (Release, `win-x64`, `net10.0`, `SelfContained`, `PublishSingleFile`, `IncludeNativeLibrariesForSelfExtract`, `EnableCompressionInSingleFile`, trimming off), **not** in the csproj, so normal builds stay platform independent. Command: `dotnet publish Kakuro.Ui -p:PublishProfile=win-x64` → `Kakuro.Ui/bin/Release/net10.0/win-x64/publish/Kakuro.Ui.exe` (≈ 50 MB, `file` says "PE32+ executable (GUI) x86-64, for MS Windows"; built on macOS). Only that `.exe` is to be shipped (the `.pdb` files next to it, one is 84 MB, are not needed). `.gitignore` ignores `*.pubxml`, so an exception line for this profile was added. ReadyToRun and trimming were not tried. 7.4: `README.md` (purpose, running the Windows build incl. the SmartScreen note, entering puzzles with the key table, meaning of the messages, `.kkr` format, building/testing/publishing, project structure, library usage example). The README has **no download link** yet, because there is no release (7.3). **Open:** 7.2 (run the `.exe` on a Windows machine without .NET — only the maintainer can do that; also try Open/Save with the real file dialogs there) and 7.3 (CI + release workflow; then add the download link to the README). 146 tests passing.
- 2026-12-21 – Steps 7.2 and 7.3 declared **out of scope** by the maintainer. **All steps of the plan are done or dropped.** What the assistant could not verify (the real file dialogs of `FilePickerService`, running the `.exe` on Windows, solve time of a large real puzzle and thus whether the uniqueness check should default to off) is left to the maintainer's own use.
