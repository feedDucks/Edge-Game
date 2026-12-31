# OpenEdge — Repository Map

Compact navigation reference. `features.md` is the spec/roadmap doc (feature matrix, DSL syntax, DB design).

## Layout

```
Edge-Game/
├── OpenEdge.slnx          # Solution: src + tests
├── features.md            # Spec & roadmap
├── structure.md           # This file
├── src/
│   ├── OpenEdge.Core/     # All game logic (referenced by App, Cli, Tests)
│   ├── OpenEdge.App/      # Avalonia desktop GUI
│   └── OpenEdge.Cli/      # import / lint tools
├── tests/
│   └── OpenEdge.Core.Tests/   # xunit tests for Core
├── content/
│   └── lines/Common/
│       ├── Scripts/Base/  # 75 .txt — mini-DSL script lines
│       └── Vocab/Base/    # 81 .txt — @word substitution lines
└── ref/                   # OLD WPF build — read-only reference, do NOT modify
    ├── OpenEdge.sln
    └── src/OpenEdge/      # legacy XAML project, assets, content
```

## Projects

| Project | Target | Role | Key dependencies |
|---|---|---|---|
| `OpenEdge.Core` | net10.0 | All game logic: media library, script DSL, settings/flags, DB | Microsoft.Data.Sqlite + Dapper, Buttplug, Serilog, MS DI/Logging |
| `OpenEdge.App` | net11.0 | Avalonia GUI (MVVM); video via LibVLC | Avalonia 12, CommunityToolkit.Mvvm, SkiaSharp, LibVLCSharp, Serilog |
| `OpenEdge.Cli` | net11.0 | `import` (legacy install → DB) and `lint` (content) | Core only |
| `OpenEdge.Core.Tests` | net11.0 | xunit tests | xunit, FluentAssertions, Verify |

Reference graph: App → Core, Cli → Core, Tests → Core. **Core has no UI dependencies.**

## File index

### `src/OpenEdge.App` (GUI)
- `Program.cs` — entry point; Avalonia bootstrap.
- `App.axaml(.cs)` — app setup; creates `MainWindow` with `MainViewModel` (no DI container yet).
- `ViewLocator.cs` — maps ViewModel type → View type.
- `Services/MediaLibraryService.cs` — media library entry model (`MediaKind`/`MediaEntry`).
- `ViewModels/MainViewModel.cs` — shell; owns `CurrentView` (TODO: settings view).
- `ViewModels/GameViewModel.cs` — main game screen (largest VM).
- `ViewModels/LibraryViewModel.cs` — media library screen.
- `ViewModels/ViewModelBase.cs` — `ObservableObject` base.
- `Views/MainWindow.axaml(.cs)`, `Views/GameView.axaml(.cs)`, `Views/LibraryView.axaml(.cs)` — view code.
- `Assets/` — app icon.

### `src/OpenEdge.Core` (logic — no UI deps)
- `AppPaths.cs` — data locations: `%AppData%/OpenEdge` (override via `OPENEDGE_DATA` env), `openedge.db`, `cache/thumbs`.
- `Content/settings.json` — canonical settings registry (embedded); per-setting `ask`/`parent`.
- `Media/Fingerprint.cs` — content identity: size + SHA-256 of head/tail.
- `Media/MediaIndexer.cs` — scans sources into DB; reports Added/Updated/Missing/Moved.
- `Media/Models.cs` — source include/exclude rules (longest match wins).
- `Media/TagRepository.cs` — tag CRUD + exclusive groups.
- `Media/TagSeeds.cs` — built-in tag definitions.
- `Scripting/Ast.cs` — AST node types for the mini-DSL.
- `Scripting/ScriptParser.cs` — `.txt` → AST with line-level diagnostics.
- `Scripting/TokenClassifier.cs` — classifies DSL tokens (`ISFLAG:`, `SETVAR`, …).
- `Scripting/ScriptLinter.cs` — semantic lint rules (missing labels, unknown commands).
- `Scripting/ContentScanner.cs` — finds `<pack>/(Scripts|Vocab)/(Base|Extend)/name.txt` under a root.
- `State/Db.cs` — SQLite connection (WAL, `foreign_keys=ON`).
- `State/Migrator.cs` — applies `Migrations/*.sql` in order (embedded resources).
- `State/Migrations/001_init.sql` — `settings`, `vars`, `flags`, `ask_queue`.
- `State/Migrations/002_media.sql` — `source`, `folder_rule`, `media`, `media_alias`, `tag`, `media_tag`.
- `State/SettingDefinition.cs` — setting record (key, kind, parent, legacy mapping, queueable ask, aliases).
- `State/SettingsRegistry.cs` — loads registry JSON + DB; setting values, ask queue.
- `State/DataStore.cs` — `FlagStore`, `VarStore` (flag/var DB persistence), `SessionFlags`.
- `State/LegacyImporter.cs` — imports settings/flags/vars/options from an old install dir.

### `src/OpenEdge.Cli` (tools)
- `Program.cs` — `import --from <dir> [--db <path>]` and `lint <content dir>` (see its usage text).

### `tests/OpenEdge.Core.Tests`
- `CoreTests.cs` — parser diagnostics, settings/ask queue, legacy importer mapping.
- `DbTests.cs`, `UnitTest1.cs` — empty placeholders.

## Content system
- `content/lines/Common/Scripts/Base/*.txt` — 75 script lines in the mini-DSL (`SETVAR`, `ISFLAG:`, `GOTO:`, …; syntax in `features.md`).
- `content/lines/Common/Vocab/Base/*.txt` — 81 vocab lines for `@word` substitution (e.g. `@boyfriend`, `@glasses`).
- Layout convention: `<pack>/(Scripts|Vocab)/(Base|Extend)/name.txt`; a pack's `Extend` overrides `Base` for the same file name.
- Validate content with the CLI linter: `dotnet run --project src/OpenEdge.Cli -- lint content`.

## Runtime
- DB: `%AppData%/OpenEdge/openedge.db` (SQLite, WAL); data dir overridable via `OPENEDGE_DATA`.
- Embedded in Core: `State/Migrations/*.sql`, `Content/settings.json` — change them and the build embeds the new version.
- Thumbnail cache: `<data>/cache/thumbs`.

## Commands
```bash
dotnet build OpenEdge.slnx
dotnet test
dotnet run --project src/OpenEdge.App                          # GUI
dotnet run --project src/OpenEdge.Cli -- lint content          # lint content
dotnet run --project src/OpenEdge.Cli -- import --from <old install dir> [--db <path>]
```

## Conventions & gotchas
- `ref/` is the old WPF build kept as reference (XAML, assets, legacy content). **Do not modify.**
- `OpenEdge.Core.csproj` declares folders reserved for planned subsystems (not yet created): `Devices/`, `Audio/`, `Mods/`, `Safety/`, `Session/` — put new code in these names.
- Core targets net10.0 while App/Cli/Tests target net11.0 — don't change Core's target without checking compatibility.
- `features.md` is the source of truth for feature specs and DSL syntax.
