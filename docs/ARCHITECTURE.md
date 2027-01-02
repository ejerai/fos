# FOS architecture

FOS is a tray application. Hold **Alt** and click in File Explorer, and a radial menu offers the actions
that fit the selected files. Everything runs locally.

## Layers

```mermaid
flowchart TB
    subgraph App["FOS.App  (Windows only: WPF, Win32, COM)"]
        Shell["Shell: mouse hook, Explorer reader, startup"]
        Ui["Ui: overlay, settings, dialogs, radial styles"]
        Theme["Theme: light and dark dictionaries"]
        Media["Media: Windows video encoder"]
    end
    subgraph Core["FOS.Core  (pure logic, no UI, unit tested)"]
        Registry["ActionRegistry + IFileAction"]
        Actions["Actions: compress, convert, PDF, Office, CSV, video"]
        Engines["Engines: images, Office zip, PDF, table PDF, FFmpeg"]
        Settings["Settings: SettingsStore (JSON)"]
    end
    Tests["FOS.Tests"] --> Core
    App --> Core
    Shell --> Registry
    Registry --> Actions --> Engines
```

| Project | Rule |
|---|---|
| `FOS.Core` | No WPF, no Windows-only UI code. Everything here has unit tests. New features start here. |
| `FOS.App` | Thin. It reads the selection, shows the menu, runs an action and shows the result. |
| `FOS.Tests` | xUnit. Runs on every push (GitHub Actions, Windows). |

## What happens on Alt + click

1. `MouseHook` sees Alt + left click and masks the Alt key so Explorer does not open its menu.
2. `ExplorerReader` reads the selected paths twice (early and after 150 ms) so multi-selection is not lost.
3. `ActionRegistry.GetFor(paths)` asks every `IFileAction.CanHandle(paths)` and keeps up to six.
4. `OverlayWindow` draws the balls with `RadialVisuals` in the style chosen in Settings.
5. A click runs `IFileAction.RunAsync(paths)`. The result is a message, shown as a notification.
6. `NewFiles` finds the file that was created, so clicking the notification shows it in Explorer.

## Adding an action (four steps)

1. Create `FOS.Core/Actions/MyAction.cs` implementing `IFileAction` (`Label`, `CanHandle`, `RunAsync`).
2. Put the real work in an engine class next to it, with unit tests in `FOS.Tests`.
3. Register it in `App.xaml.cs` (order = order of the balls).
4. Add a color for its label in `RadialVisuals.AccentFor` if it needs one.

## Settings

`%APPDATA%\FOS\settings.json`, read and written by `SettingsStore`. Unknown or missing values fall back to
defaults, so an old or hand-edited file never breaks the app. `Version` allows a future migration.

| Key | Values |
|---|---|
| `Theme` | `system`, `light`, `dark` |
| `RadialStyle` | `balls`, `outline`, `glass` |
| `UseSizeLimit`, `TargetPercent`, `MaxSizeKb` | compression goal |
| `WatermarkText` | text for the Watermark action |
| `VideoPromptShown`, `FirstRunDone` | one-time prompts |

## Theme and radial styles

- `Theme/Dark.xaml` and `Theme/Light.xaml` define the same brush names. `ThemeManager.Apply` swaps the
  dictionary and every window follows, because all colors are `DynamicResource`.
- A radial style is one branch in `RadialVisuals.Create`. To add a style, add its name to `RadialStyles`,
  a branch in `Create`, and a preview card in the Settings window.

## Optional tools (not bundled)

| Tool | Used for | How it is found |
|---|---|---|
| FFmpeg | Video compression and MKV to MP4 | `ToolLocator`: app `tools` folder, `%LOCALAPPDATA%\FOS\tools`, PATH, winget |
| Microsoft Word / LibreOffice | Word and PDF conversion | COM / separate process |

FFmpeg is installed once, only when the person agrees (first-run prompt or Settings, Video tools).
This is the only time FOS uses the network, and only to run `winget`.

## Principles that keep maintenance low

- Few dependencies: SkiaSharp and PDFsharp (pinned to 6.2.4, later versions are AGPL).
- Heavy or licensed programs stay outside the app and are optional.
- Logic in Core with tests, UI kept thin.
- One settings file, tolerant when reading.
- CI on every push, releases built from a tag by CI.
- Log only counts and timings, never file names or paths.
