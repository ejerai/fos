using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Windows.Threading;
using FOS.Core;
using FOS.Core.Actions;
using Microsoft.Win32;

namespace FOS.App;

public partial class App : System.Windows.Application
{
    private Mutex? _instanceLock;
    private NotifyIcon? _tray;
    private MouseHook? _hook;
    private OverlayWindow? _overlay;
    private SettingsWindow? _settingsWindow;
    private DispatcherTimer? _focusWatch;
    private string? _revealPath;

    private readonly SettingsStore _settings = new();
    private readonly ExplorerReader _reader = new();
    private readonly ActionRegistry _registry = new();
    private IReadOnlyList<IFileAction> _currentActions = Array.Empty<IFileAction>();
    private IReadOnlyList<string> _currentPaths = Array.Empty<string>();
    private IntPtr _targetWindow = IntPtr.Zero;
    private int _clickVersion;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        // only one FOS at a time
        _instanceLock = new Mutex(true, "Local\\FOS.App.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            _instanceLock.Dispose();
            _instanceLock = null;
            Shutdown();
            return;
        }

        ThemeManager.Apply(_settings.Current.Theme);
        SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;

        // log only the error type, never paths
        DispatcherUnhandledException += (_, args) =>
        {
            Log("Unhandled error: " + args.Exception.GetType().Name);
            args.Handled = true;
        };

        // order here is the order of the balls on the ring
        _registry.Register(new CompressImageAction(() => _settings.Goal));
        _registry.Register(new CompressOfficeAction(() => _settings.Goal));
        _registry.Register(new CompressPdfAction(() => _settings.Goal));
        _registry.Register(new CompressCsvAction(() => _settings.Goal));
        _registry.Register(new VideoCompressAction(() => _settings.Goal));
        _registry.Register(new ConvertImageAction("png"));
        _registry.Register(new ConvertImageAction("jpg"));
        _registry.Register(new ConvertImageAction("webp"));
        _registry.Register(new ImageToPdfAction());
        _registry.Register(new RemoveMetadataAction());
        _registry.Register(new WatermarkAction(() => _settings.WatermarkText));
        _registry.Register(new PdfToWordAction());
        _registry.Register(new WordToPdfAction());
        _registry.Register(new XlsxToCsvAction());
        _registry.Register(new CsvToPdfAction());
        _registry.Register(new ConvertVideoAction("mp4"));
        _registry.Register(new MergePdfAction());
        _registry.Register(new SplitPdfAction());
        _registry.Register(new ExtractPdfPagesAction(AskPageRange));
        _registry.Register(new CopyPathAction());
        _registry.Register(new OpenFolderAction());

        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings", null, (_, _) => OpenSettings(false));
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _tray = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "FOS",
            Visible = true,
            ContextMenuStrip = menu
        };
        _tray.DoubleClick += (_, _) => OpenSettings(false);
        _tray.BalloonTipClicked += (_, _) => RevealResult();

        VideoCompressAction.ProgressChanged += percent => Dispatcher.InvokeAsync(() =>
        {
            if (_tray != null) _tray.Text = percent >= 100 ? "FOS" : $"FOS: video {percent}%";
        });

        _overlay = new OverlayWindow();
        _overlay.ItemClicked += RunAction;
        _overlay.StyleProvider = () => _settings.Current.RadialStyle;

        _hook = new MouseHook();

        // alt + click only in Explorer or inside the FOS ring
        _hook.AltClickFilter = (x, y) =>
            (_overlay is { IsVisible: true } && _overlay.ContainsScreenPoint(x, y))
            || ExplorerSelection.IsExplorerAt(x, y);

        _hook.LeftClick += (x, y) => Dispatcher.InvokeAsync(() =>
        {
            if (_overlay is { IsVisible: true } && !_overlay.ContainsScreenPoint(x, y))
            {
                _overlay.HideOverlay();
            }
        });
        _hook.AltClick += (x, y) => Dispatcher.InvokeAsync(() => OnAltClick(x, y));
        _hook.Start();

        // close the ring when Explorer loses focus
        _focusWatch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _focusWatch.Tick += (_, _) =>
        {
            if (_overlay is { IsVisible: true }
                && _targetWindow != IntPtr.Zero
                && ExplorerSelection.GetForegroundRoot() != _targetWindow)
            {
                _overlay.HideOverlay();
            }
        };
        _focusWatch.Start();

        if (_settings.IsFirstRun)
        {
            ShowVideoPrompt();
            OpenSettings(true);
        }
    }

    // follows Windows when the theme is set to System
    private void OnSystemPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General) return;

        Dispatcher.InvokeAsync(() =>
        {
            if (_settings.Current.Theme == ThemeModes.System) ThemeManager.Apply(ThemeModes.System);
        });
    }

    // a one-time question: video tools are optional and only downloaded when the person agrees
    private void ShowVideoPrompt()
    {
        if (_settings.Current.VideoPromptShown || VideoTools.IsInstalled) return;

        _settings.Update(s => s.VideoPromptShown = true);
        new VideoToolsDialog().ShowDialog();
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            var info = GetResourceStream(new Uri("pack://application:,,,/Assets/fos.ico"));
            if (info != null) return new Icon(info.Stream, SystemInformation.SmallIconSize);
        }
        catch { /* use the default icon */ }

        return SystemIcons.Application;
    }

    // asks which pages to keep, returns null when cancelled
    private string? AskPageRange(int pageCount) =>
        Dispatcher.Invoke(() =>
        {
            var dialog = new PageRangeDialog(pageCount);
            return dialog.ShowDialog() == true ? dialog.RangeText : null;
        });

    private void OpenSettings(bool firstRun)
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.Activate();
            return;
        }

        if (firstRun) _settings.Update(s => s.FirstRunDone = true);

        _settingsWindow = new SettingsWindow(_settings, firstRun);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    // click on a file inside a multi-selection: use the early read
    private static string[] Choose(string[] early, string[] late)
    {
        if (late.Length == 0) return early;

        bool lateInsideEarly = late.All(p => early.Contains(p, StringComparer.OrdinalIgnoreCase));
        return early.Length > late.Length && lateInsideEarly ? early : late;
    }

    private async void OnAltClick(int x, int y)
    {
        int version = ++_clickVersion;

        _overlay?.HideOverlay();
        var target = ExplorerSelection.GetRootWindowAt(x, y);

        // early read, before Explorer collapses the selection
        var earlyTask = _reader.ReadAsync(target);

        _targetWindow = IntPtr.Zero;
        _currentActions = Array.Empty<IFileAction>();
        _currentPaths = Array.Empty<string>();
        _overlay?.ShowAt(x, y);

        await Task.Delay(150);
        if (version != _clickVersion) return;

        var lateTask = _reader.ReadAsync(target);
        var early = await earlyTask;
        var late = await lateTask;
        if (version != _clickVersion) return;

        var paths = Choose(early.Paths, late.Paths);

        // log counts and timings only
        Log($"Alt+Click at {x},{y}: early read {early.Paths.Length} items ({early.Ms} ms), " +
            $"late read {late.Paths.Length} items ({late.Ms} ms), used {paths.Length}");

        if (paths.Length == 0)
        {
            _overlay?.HideOverlay();
            return;
        }

        _targetWindow = target;
        _currentPaths = paths;
        _currentActions = _registry.GetFor(paths);
        _overlay?.SetFile(paths[0], paths.Length);
        _overlay?.SetItems(_currentActions.Select(a => a.Label).ToList());
    }

    private async void RunAction(int index)
    {
        if (index < 0 || index >= _currentActions.Count) return;

        var action = _currentActions[index];
        var paths = _currentPaths;
        Log($"Action run: {action.Label} ({paths.Count} items)");

        // remember what is in the folder so the new file can be found afterwards
        var folder = Path.GetDirectoryName(paths[0]) ?? "";
        var before = NewFiles.Snapshot(folder);
        _revealPath = null;

        try
        {
            var run = action.RunAsync(paths);

            // slow actions get a short "working" notice
            if (await Task.WhenAny(run, Task.Delay(800)) != run)
                _tray?.ShowBalloonTip(1000, "FOS", "Working…", ToolTipIcon.Info);

            var result = await run;

            if (result.Success) _revealPath = NewFiles.FirstNew(folder, before);

            var text = _revealPath == null ? result.Message : result.Message + "\nClick to show it in Explorer";
            _tray?.ShowBalloonTip(1500, "FOS", text,
                result.Success ? ToolTipIcon.Info : ToolTipIcon.Warning);
        }
        catch (Exception ex)
        {
            _tray?.ShowBalloonTip(2000, "FOS", "Failed: " + ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            if (_tray != null) _tray.Text = "FOS";
        }
    }

    private void RevealResult()
    {
        if (_revealPath == null) return;

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_revealPath}\"")
            {
                UseShellExecute = true
            });
        }
        catch { /* explorer could not start, ignore */ }
    }

    private static void Log(string text)
    {
        File.AppendAllText(
            Path.Combine(Path.GetTempPath(), "fos.log"),
            $"{DateTime.Now:HH:mm:ss} {text}{Environment.NewLine}");
    }

    private void ExitApp()
    {
        _focusWatch?.Stop();
        _hook?.Dispose();
        _reader.Dispose();
        _overlay?.Close();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        Shutdown();
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
        _hook?.Dispose();
        _tray?.Dispose();

        if (_instanceLock != null)
        {
            try { _instanceLock.ReleaseMutex(); }
            catch (ApplicationException) { /* not the owner */ }
            _instanceLock.Dispose();
        }

        base.OnExit(e);
    }
}
