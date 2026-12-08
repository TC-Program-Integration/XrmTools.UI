# XrmTools.UI

Shared WinForms source kit for the XrmToolBox plugins (currently **Kit 1.4.1**). It is a shared project: plugins compile the `src\` files into their own assembly, so there is no DLL to version.

**Documentation**: [XrmTools.UI documentation](https://tc-program-integration.github.io/docs/tools/plugins/xrmtools-ui/)

- `src\` holds shared UI code. Every `.cs` file under `src\` is compiled automatically through a wildcard in `XrmTools.UI.projitems`, so new files need no project edits.
- `tools\checks\` holds `UiKitChecks`, a console exe with plain asserts. Run it after any change.
- C# language version is 7.3 to match the plugins. Do not use switch expressions, `using var`, nullable reference types or default interface methods.
- See `CONTRIBUTING.md` for branching, review, and cross-plugin testing guidelines.

## Components

One line per component: file, then what it is for.

- `src\Theme.cs`: `Theme`, `ThemeKind` (`System`, `Light`, `Dark`, `Midnight`, `Forest`, `Sand`), `ThemePalette`, and `Severity`; shared fonts, semantic palette colours (`Page`, `Surface`, `Line`, `Ink`, `Disabled`, `DisabledInk`, `Accent`, `AccentHover`, `AccentPressed`, `OnAccent`, `AccentWash`, `Danger`, `AddedInk`, `AddedBack`, `RemovedInk`, `RemovedBack`, `ContextStripBack`, `HeaderBorder`, etc.), `Theme.Apply`, multi-theme switching (`ExplicitThemes`, `Current`, `Palette`, `ResolvedKind`, `Changed`, `KeepInMemory`, `SetTheme`, `LoadSaved`, `CycleTheme`, `DisplayName`, `ForKind`), and styling helpers (`StyleDialog`, `StyleControls`, `StyleButton` with buffered antialiased rounded corners walking ancestor `BackColor` and skipping `FlatButton`, `RoundRect`, `StyleTabs`, `ApplyTitleBar`, `ApplyExplorerTheme`). `LoadSaved` reads `%AppData%\MscrmTools\XrmToolBox\Settings\XrmTools.Theme.txt` and automatically skips automated `*Check*`/`*Test*` hosts. `DarkOverride` (`bool?`) forces dark or light colours while preserving `Midnight`/`Forest` (dark) or `Sand` (light); `null` follows `Theme.Current` (and Windows brightness when `ThemeKind.System`), and `SetTheme` with a non-System theme clears `DarkOverride`.
- `src\NoticeBar.cs`: `NoticeBar`; inline dismissible message bar (`Show`, `ShowError`, `ShowWithDetails`, `Dismiss`, `CurrentText`, `Dismissed`) with compact layout (`Theme.Bold` glyph and `3` px vertical padding) that replaces non-critical MessageBoxes. `ShowWithDetails` adds a `"Details..."` action button that opens the full text in a `TextOutputDialog`.
- `src\NextStepBanner.cs`: `NextStepBanner`; compact top strip (`Theme.Bold` glyph and `3` px vertical padding) that says what to do next, with an optional action link (`ShowStep`, `Clear`). `Text` returns the message shown (empty when cleared) and `Severity` the severity shown (`Info` after `Clear`).
- `src\StatusStripEx.cs`: `StatusStripEx`; status strip with status text and a hidden-by-default progress bar (`StatusText`, `SetStatus`, `SetProgress`).
- `src\StartPage.cs`: `StartPage`; theme-aware (`Theme.Surface`/`Theme.Ink`) start screen with title, intro, numbered steps, recent links and a colour legend (`Title`, `Intro`, `AddStep`, `ClearSteps`, `SetRecent`, `SetLegend`). After a content change, a show or a window creation it scrolls back to the title, unless the user has scrolled since the last content change.
- `src\ToolbarBuilder.cs`: `ToolbarBuilder`; fluent builder for the shared toolbar style (groups, buttons, toggles, drop-downs, menu items, Help, shortcuts).
- `src\ListViewHelpers.cs`: `ListViewHelpers` and `ColumnSpec`; weighted column fitting (`FitColumns`), header click sorting (`EnableSorting`) and double buffering (`EnableDoubleBuffer`).
- `src\TextOutputDialog.cs`: `TextOutputDialog`; theme-styled (`Theme.StyleDialog`) read-only long text dialog with Copy, Save as... and Close.
- `src\CompareForm.cs`: `CompareForm`, `Comparison`, `CompareOptions`, `ExternalCompareTool`, and `PairFormatter`; theme-styled tabbed line-by-line diff window using theme diff tokens, with optional hooks and external compare tool buttons.
- `src\Diff\LineDiff.cs`: `LineDiff`, `DiffLine`, and `DiffKind`; line diff engine (`Compute`) and context trimming (`WithContext`, capped by `MaxComparedLinePairs`) used by the compare form.
- `src\HelpForm.cs`: `HelpForm`; theme-styled searchable help window over topics (`SelectTopic`, live re-render on `Theme.Changed`) with `##` headings, bold text, links, bullets, numbered steps, and `>` muted tips.
- `src\ConfirmListDialog.cs`: `ConfirmListDialog`; theme-styled confirmation dialog that lists every item an action will act on, with an optional warning (`Confirm`).
- `src\InputDialog.cs`: `InputDialog` and `InputBrowse`; theme-styled one-line input with a hint, inline validation and an optional folder or file Browse button (`Ask`).
- `src\EnvironmentPrompt.cs`: `EnvironmentPrompt` and `EnvironmentAnswer`; theme-styled dialogs that ask whether an environment is dev or test (`Ask`, with optional `rememberNote`), and show the production refusal, unknown address and forget-confirmation dialogs. `ConfirmForget(owner, remembered, note)` takes an optional muted line above the buttons, for example "Deletes will be blocked again on these environments." With no answers remembered it still shows the dialog when a note is given (Forget and Cancel), and only says "No answers are remembered yet." when both are empty.
- `src\EnvironmentBadge.cs`: `EnvironmentBadge`; toolstrip label that shows the safety state of the connected environment (`Set`). `ActionPhrase` (default "pushes and publishes") names the guarded action in every tooltip; `BlockedVerb` (default "pushes") sets the production text; `ChangeHint` (default "To change the answer, use Settings › Forget environment answers.") ends the tooltip, and empty leaves it out. Setting any of the three refreshes the current text and tooltip. `Set(name, isDevOrTest, typeLabel)` replaces "dev/test" with a label such as "dev" or "test".

## Build and check

Build, then run `tools\checks\bin\Release\net48\UiKitChecks.exe`. Every static `*Checks` class with `public static void Run()` (`BannerChecks`, `DialogChecks`, `EnvironmentChecks`, `StartPageChecks`, `ThemeChecks`, `ToolbarChecks`) is discovered and run:

```
dotnet build tools\checks\UiKitChecks.csproj -c Release
tools\checks\bin\Release\net48\UiKitChecks.exe
```

Expected last line: `UI kit checks passed`.

## Plain-language UI guidelines

- Buttons start with a verb and say what they act on ("Choose repo folder", "Push ticked (3)"). Use "..." only when a dialog opens.
- Every action control or toolbar item has a tooltip saying what it does and, if disabled, why.
- Safety-relevant state (production environment, deletes allowed) is always visible on the main screen, never only in a menu.
- Keep the main flow clearly numbered (such as a guided 4-step header stepper or numbered toolbar `1 · 2 · 3`).
- Errors that do not need a decision go to an inline notice bar, not a MessageBox. Use modal dialogs only for confirmations with consequences.
- Use `Theme` semantic palette tokens (`Page`, `Surface`, `Line`, `Ink`, `Muted`, `Accent`, etc.) — no hardcoded `Color.FromArgb` in plugins. Subscribe custom screens to `Theme.Changed` and call `Theme.StyleDialog(this)` on plugin dialogs.
- Lay out with Dock, Anchor and TableLayoutPanel. Avoid fixed pixel heights for text.

## Consuming the kit from a plugin

Add this to the plugin's `.csproj` (works for both SDK-style and legacy `.csproj` files). It uses `external\XrmTools.UI` when the plugin has a git submodule or copy there, and otherwise the sibling `XrmTools.UI` folder:

```xml
<PropertyGroup>
  <XrmToolsUIDir Condition="'$(XrmToolsUIDir)' == '' And Exists('$(MSBuildProjectDirectory)\..\..\external\XrmTools.UI\XrmTools.UI.projitems')">$(MSBuildProjectDirectory)\..\..\external\XrmTools.UI\</XrmToolsUIDir>
  <XrmToolsUIDir Condition="'$(XrmToolsUIDir)' == ''">$(MSBuildProjectDirectory)\..\..\..\XrmTools.UI\</XrmToolsUIDir>
</PropertyGroup>
<Import Project="$(XrmToolsUIDir)XrmTools.UI.projitems" Label="Shared" />
```

Set `XrmToolsUIDir` on the command line to override both paths. Call `Theme.LoadSaved()` at startup to restore the shared theme preference, hook `Theme.Changed` on live views, and call `Theme.StyleDialog(this)` on custom dialogs (`Theme.StyleButton` skips custom `FlatButton` subclasses).

## Changelog

### Kit 1.4.1 (`v1.4.1`)

- Theme.StyleButton: paints antialiased rounded corners with buffered graphics and walks ancestor BackColor for clean corners (skipping custom FlatButton controls).

### Kit 1.4.0 (`v1.4.0`)

- Theme: added multi-theme palette system (`ThemeKind.System`, `Light`, `Dark`, `Midnight`, `Forest`, `Sand`), `ThemePalette`, `ExplicitThemes`, `Current`, `Palette`, `ResolvedKind`, `Changed`, `KeepInMemory`, `SetTheme`, `LoadSaved` (persisted to `XrmTools.Theme.txt`, auto-skipped in `*Check*`/`*Test*` hosts), `CycleTheme`, `DisplayName`, `ForKind`, and semantic colour properties (`Page`, `Surface`, `Line`, `Ink`, `Accent*`, `Danger`, `Added*`, `Removed*`, etc.).
- Theme: added `StyleDialog`, `StyleControls`, `StyleButton`, `RoundRect`, `StyleTabs`, `ApplyTitleBar`, and `ApplyExplorerTheme` for dark-mode and live multi-theme dialog styling.
- Updated `StartPage`, `TextOutputDialog`, `CompareForm`, `HelpForm` (also live `Theme.Changed` re-render), `ConfirmListDialog`, `InputDialog`, and `EnvironmentPrompt` to use the active theme palette.

### Kit 1.3.0 (`v1.3.0`)

- NextStepBanner & NoticeBar: slimmer compact layout (`Theme.Bold` glyph and `3` px vertical padding).
- Theme: added `ContextStripBack` and `HeaderBorder` colour tokens.

### Kit 1.2 (`v1.2.0`)

- EnvironmentBadge: ActionPhrase (default "pushes and publishes") used in every tooltip, in place of the hardcoded "pushes and publishes".
- EnvironmentBadge: BlockedVerb, ChangeHint and ActionPhrase refresh the current text and tooltip when set; no longer wait for the next Set.
- EnvironmentPrompt.ConfirmForget: with no answers remembered but a note given, shows the dialog with "No environment answers are remembered.", the note, and Forget and Cancel buttons. Both empty keeps "No answers are remembered yet.".

### Kit 1.1

- EnvironmentBadge: BlockedVerb, ChangeHint and Set(name, isDevOrTest, typeLabel).
- EnvironmentPrompt.ConfirmForget: optional note line.
- NextStepBanner: Text and Severity getters.
- Theme: DarkOverride.
- StartPage: scrolls back to the title after content changes, shows and window creation, unless the user has scrolled.
- NoticeBar: ShowWithDetails.
- Removed unused usings (IDE0005).

## License

Licensed under the [MIT License](LICENSE).
