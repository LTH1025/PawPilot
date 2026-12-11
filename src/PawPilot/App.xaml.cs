using System.IO;
using System.Windows;
using System.Windows.Threading;
using PawPilot.Input;
using PawPilot.Models;
using PawPilot.UI;

namespace PawPilot;

public partial class App : Application
{
    private const string MutexName = "PawPilot.SingleInstance.6A4E0F34";

    private Mutex? _mutex;
    private InputHub? _hub;
    private KeyboardHook? _keyboardHook;
    private MouseHook? _mouseHook;
    private GamepadMonitor? _gamepad;
    private RawInputListener? _rawInput;
    private TrayIcon? _tray;
    private SettingsWindow? _settingsWindow;
    private bool _exiting;

    public static App? CurrentApp { get; private set; }

    public MainWindow PetWindow { get; private set; } = null!;
    public AppSettings Settings { get; private set; } = null!;
    public bool DemoMode { get; private set; }
    public bool PreviewMode { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CurrentApp = this;

        _mutex = new Mutex(true, MutexName, out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("汪控已经在运行啦，看看右下角的托盘图标。", "汪控 PawPilot",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogError(args.ExceptionObject as Exception);

        PreviewMode = e.Args.Any(a => string.Equals(a, "--preview", StringComparison.OrdinalIgnoreCase));
        DemoMode = PreviewMode ||
                   e.Args.Any(a => string.Equals(a, "--demo", StringComparison.OrdinalIgnoreCase));
        Settings = SettingsStore.Load();
        _hub = new InputHub();
        _gamepad = new GamepadMonitor(_hub, Settings.GamepadDeadzone);
        PetWindow = new MainWindow(_hub, _gamepad, Settings, DemoMode, PreviewMode);

        try
        {
            _keyboardHook = new KeyboardHook(_hub);
            _mouseHook = new MouseHook(_hub);
        }
        catch (Exception ex)
        {
            PetWindow.HooksAvailable = false;
            LogError(ex);
        }

        _tray = new TrayIcon();
        PetWindow.Show();

        try
        {
            _rawInput = new RawInputListener(_hub, PetWindow);
            PetWindow.HooksAvailable = _rawInput.IsRegistered ||
                                       (_keyboardHook?.IsInstalled ?? false) ||
                                       (_mouseHook?.IsInstalled ?? false);
        }
        catch (Exception ex)
        {
            PetWindow.HooksAvailable = (_keyboardHook?.IsInstalled ?? false) ||
                                       (_mouseHook?.IsInstalled ?? false);
            LogError(ex);
        }

        if (!PetWindow.HooksAvailable)
        {
            Dispatcher.BeginInvoke(() => PetWindow.ShowToast("键鼠监听未启动"), DispatcherPriority.ApplicationIdle);
        }

        if (DemoMode && !PreviewMode)
        {
            Dispatcher.BeginInvoke(() => PetWindow.ShowToast("演示模式"), DispatcherPriority.ApplicationIdle);
        }
    }

    public void OpenSettings()
    {
        if (!PetWindow.IsVisible)
        {
            PetWindow.ShowFromTray();
        }

        if (_settingsWindow is { IsVisible: true })
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(Settings, this);
        _settingsWindow.Owner = PetWindow;
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    public void ShowMain()
    {
        PetWindow.ShowFromTray();
    }

    public void ToggleMode()
    {
        PetWindow.ToggleManualMode();
    }

    public void NotifyHidden()
    {
        _tray?.ShowHiddenHint();
    }

    public void ExitApp()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        try
        {
            _settingsWindow?.Close();
        }
        catch
        {
            // Ignore.
        }

        PetWindow.AllowClose = true;
        PetWindow.Close();
        _tray?.Dispose();
        _tray = null;
        _rawInput?.Dispose();
        _keyboardHook?.Dispose();
        _mouseHook?.Dispose();
        _gamepad?.Dispose();
        _hub?.Dispose();
        SettingsStore.Save(Settings);
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _rawInput?.Dispose();
        _keyboardHook?.Dispose();
        _mouseHook?.Dispose();
        _gamepad?.Dispose();
        _hub?.Dispose();
        try
        {
            _mutex?.ReleaseMutex();
        }
        catch
        {
            // The mutex may not be owned if a second instance exited immediately.
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogError(e.Exception);
        e.Handled = true;
        PetWindow?.ShowToast("刚刚打了个小喷嚏");
    }

    private static void LogError(Exception? exception)
    {
        if (exception is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(SettingsStore.FolderPath);
            File.AppendAllText(
                Path.Combine(SettingsStore.FolderPath, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}\r\n\r\n");
        }
        catch
        {
            // Logging must never take down the pet.
        }
    }
}
