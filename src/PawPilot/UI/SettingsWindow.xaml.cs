using System.Windows;
using System.Windows.Input;
using PawPilot.Models;

namespace PawPilot.UI;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private readonly App _app;
    private bool _loading = true;

    public SettingsWindow(AppSettings settings, App app)
    {
        InitializeComponent();
        _settings = settings;
        _app = app;
        Topmost = settings.Topmost;

        PetList.ItemsSource = PetCatalog.All;
        PetList.SelectedItem = PetCatalog.Find(settings.PetId);

        AutoSwitchToggle.IsOn = settings.AutoSwitch;
        SleepToggle.IsOn = settings.IdleSleep;
        StartupToggle.IsOn = settings.StartWithWindows;
        RadarToggle.IsOn = settings.ShowRadar;
        BubbleToggle.IsOn = settings.ShowBubbles;
        TopmostToggle.IsOn = settings.Topmost;

        if (settings.Scale < 0.93)
        {
            SizeSmall.IsChecked = true;
        }
        else if (settings.Scale > 1.08)
        {
            SizeLarge.IsChecked = true;
        }
        else
        {
            SizeMedium.IsChecked = true;
        }

        _loading = false;
    }

    private void PetList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_loading || PetList.SelectedItem is not PetProfile profile)
        {
            return;
        }

        _app.PetWindow.SetPet(profile);
        _settings.PetId = profile.Id;
        Save();
    }

    private void AutoSwitch_Toggled(object sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.AutoSwitch = AutoSwitchToggle.IsOn;
        Save();
    }

    private void Sleep_Toggled(object sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.IdleSleep = SleepToggle.IsOn;
        _app.PetWindow.ApplySettings();
        Save();
    }

    private void Startup_Toggled(object sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.StartWithWindows = StartupToggle.IsOn;
        SettingsStore.ApplyStartup(_settings.StartWithWindows);
        Save();
    }

    private void Radar_Toggled(object sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.ShowRadar = RadarToggle.IsOn;
        _app.PetWindow.ApplySettings();
        Save();
    }

    private void Bubble_Toggled(object sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.ShowBubbles = BubbleToggle.IsOn;
        _app.PetWindow.ApplySettings();
        Save();
    }

    private void Topmost_Toggled(object sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.Topmost = TopmostToggle.IsOn;
        Topmost = _settings.Topmost;
        _app.PetWindow.ApplySettings();
        Save();
    }

    private void Size_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.Scale = SizeSmall.IsChecked == true ? 0.86 : SizeLarge.IsChecked == true ? 1.18 : 1.0;
        _app.PetWindow.ApplySettings();
        Save();
    }

    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        _app.PetWindow.ResetPosition();
    }

    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        _app.PetWindow.ToggleManualMode();
    }

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        Save();
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Save();
        Close();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(this, "要让小狗先回家吗？", "退出汪控",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            _app.ExitApp();
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // Ignore a drag that ends immediately.
        }
    }

    private void Save()
    {
        SettingsStore.Save(_settings);
    }

    protected override void OnClosed(EventArgs e)
    {
        Save();
        base.OnClosed(e);
    }
}
