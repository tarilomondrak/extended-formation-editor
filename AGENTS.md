# Extended Formation Editor

Read [README.md](README.md) for supported features and installation. Before changing how the
editor interacts with Sea Power, read [docs/architecture.md](docs/architecture.md).

## Build and verification

Run from the repository root with the .NET 10 SDK. The plugin targets `netstandard2.1`;
the NUnit tests target `net10.0` and do not require a game installation.

```powershell
dotnet format whitespace ExtendedFormationEditor.slnx --no-restore --verify-no-changes
dotnet test tests -c Release
```

Omit `--verify-no-changes` to apply formatting from `.editorconfig`. Target the solution
rather than filtering by folder name: a filter that matches no files can pass silently.

For integration changes, also run the packaging script on Windows with Sea Power and
BepInEx 5 installed:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

The script discovers the game through Steam or accepts `-GamePath`. It runs the tests,
builds the plugin and prepares `artifacts/<version>/ExtendedFormationEditor/` without
installing it. Keep the version in `src/Plugin.cs` in sync with the project file.

- Keep game files, dependencies, local reference material and build outputs out of Git.
- Never install the plugin or modify a game installation as part of a build or test run.
- Distinguish automated test results from in-game observations. The tests do not exercise
  Harmony patches, Noesis events or Sea Power's navigation.

## Changelog

- Record player-visible changes in `CHANGELOG.md` under `## Unreleased` in the same commit
  as the change. Omit internal refactoring that does not affect players.
- Start each bullet with `**Added:**`, `**Changed:**`, `**Fixed:**` or `**Removed:**`.
  Keel skips category headings and reads each physical line separately, so keep each entry
  on one line. Put the most important change first.
- For an approved release, move the entries under `## X.Y.Z - YYYY-MM-DD`, newest first.
  Leave `## Unreleased` at the top without a version number so Keel skips it.
- Package the complete changelog beside the DLL. Reuse the release entries for GitHub and
  Steam Workshop notes, which Keel prefers over the bundled file for Workshop installs.

## Project structure

Use file-scoped namespaces matching the directory structure:

| Directory | Namespace | Responsibility |
| --- | --- | --- |
| `src/` | `ExtendedFormationEditor` | Plugin entry point and lifecycle |
| `src/Core/` | `ExtendedFormationEditor.Core` | Geometry and formation values |
| `src/Core/Editing/` | `ExtendedFormationEditor.Core.Editing` | Drafts and station previews |
| `src/Core/Generators/` | `ExtendedFormationEditor.Core.Generators` | Formation layouts and parameters |
| `src/Core/Plot/` | `ExtendedFormationEditor.Core.Plot` | Projection, scale, snapping and drag calculations |
| `src/UI/` | `ExtendedFormationEditor.UI` | Panel composition, styling and field navigation |
| `src/UI/Generators/` | `ExtendedFormationEditor.UI.Generators` | Pattern selection and parameter fields |
| `src/UI/Plot/` | `ExtendedFormationEditor.UI.Plot` | Plot rendering and interaction |
| `src/UI/Stations/` | `ExtendedFormationEditor.UI.Stations` | Station list and numeric controls |
| `src/Live/` | `ExtendedFormationEditor.Live` | Live session, validation and station orders |
| `src/Live/Patches/` | `ExtendedFormationEditor.Live.Patches` | Menu and camera Harmony patches |
| `src/Live/UI/` | `ExtendedFormationEditor.Live.UI` | Live window, header and footer |
| `src/Campaign/` | `ExtendedFormationEditor.Campaign` | Campaign ownership and completed edits |
| `src/Campaign/Patches/` | `ExtendedFormationEditor.Campaign.Patches` | Deployment view hook |
| `src/Campaign/UI/` | `ExtendedFormationEditor.Campaign.UI` | Campaign window content |
| `tests/` | `ExtendedFormationEditor.Tests` | Standalone NUnit tests |

Both projects compile `src/Core/` directly. Keep it independent of Unity, Noesis, Sea Power,
Harmony and BepInEx. Preserve single-DLL deployment and avoid a hard dependency on Keel.

## Integration rules

- Keep Harmony patches narrow and reversible. Leave native menu commands alone when the
  target or menu structure is unsupported. Never infer the target from map selection.
- Keep previews local. Revalidate the formation, leader and affected stations before issuing
  orders. Only Apply may issue live orders or rename a live formation.
- Only completed, valid, changed campaign edits may update the native deployment model.
  Revalidate ownership and roster before writing. Notify Sea Power once per batch; never
  write campaign save files directly or save from preview, refresh or teardown callbacks.
- Keep live station orders separate from mission editing. Leave navigation, collision
  avoidance and save handling to Sea Power.
- Keep snapping in drag calculations, not numeric input or shared game methods. Preserve
  full coordinate precision until display. Test north wraparound, rounding boundaries,
  unit conversions and heading changes when modifying geometry.
- Update the architecture guide when changing integration points or order semantics.

## Code readability and maintainability

All code must be written for human comprehension.

Prioritise clarity, simplicity and maintainability over brevity,
cleverness and premature optimisation.

### Methods

- Each method should have a single, clearly identifiable responsibility.
- Aim for methods of 5–20 lines.
- Reconsider methods exceeding 30 lines.
- Extract meaningful operations into descriptively named methods.
- Keep methods at a consistent level of abstraction.
- Prefer early returns over deeply nested conditional statements.
- Avoid more than two levels of nesting where practical.
- Avoid extracting methods that merely obscure trivial operations.

### Naming

- Use descriptive names for variables, methods and classes.
- Avoid abbreviations unless they are established domain terminology.
- Include units in variable names where relevant.
- Prefer names that communicate intent rather than implementation.
- Avoid generic names such as data, temp, result and handler when
  more meaningful names are available.

### Formatting and whitespace

- Use blank lines to separate logical steps within methods.
- Group related statements together.
- Add a blank line before a return following a block of calculations.
- Avoid multiple statements on a single line.
- Use braces for conditional statements and loops.
- Prefer a maximum line length of 100 characters.
- Break long method calls and expressions across multiple lines.
- Avoid dense LINQ expressions and nested ternary operators.

### Comments and documentation

- Explain why code exists when the reasoning is not immediately obvious.
- Document non-obvious behaviour of Sea Power and Unity.
- Document assumptions about decompiled game code.
- Explain coordinate transformations, mathematical formulas,
  measurement units and reference frames.
- Explain Harmony patches, including why the particular method
  is being patched and what behaviour is expected.
- Add XML documentation to public APIs and important domain concepts.
- Avoid comments that merely repeat what the code does.
- Keep comments up to date when modifying existing code.

### Architecture

- Separate domain logic from Unity and Sea Power integration.
- Keep mathematical calculations independent of game state.
- Keep Harmony patches thin and delegate to application logic.
- Prefer small, cohesive classes with clear responsibilities.
- Prefer composition over inheritance.
- Avoid unnecessary abstractions and speculative extensibility.
- Prefer explicit dependencies over hidden global state.
- Use immutable data structures where practical.

### Before completing a task

Review all newly written and modified code for readability.

Specifically check for:
- Long methods that can be meaningfully decomposed.
- Missing whitespace between logical operations.
- Unclear or overly abbreviated names.
- Unexplained mathematical calculations.
- Unexplained game-specific behaviour.
- Unnecessary complexity or duplication.

Perform a readability refactoring pass before reporting completion.
Run the formatter and existing tests after refactoring.
