using System.Drawing;
using System.Windows.Forms;

namespace PawPilot.UI;

public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private bool _hintShown;

    public TrayIcon()
    {
        var menu = new ContextMenuStrip
        {
            Font = new Font("Microsoft YaHei UI", 9f),
            ShowImageMargin = false
        };

        var show = new ToolStripMenuItem("显示汪控");
        show.Click += (_, _) => App.CurrentApp?.ShowMain();
        var settings = new ToolStripMenuItem("打开设置…");
        settings.Click += (_, _) => App.CurrentApp?.OpenSettings();
        var toggle = new ToolStripMenuItem("切换键鼠 / 手柄");
        toggle.Click += (_, _) => App.CurrentApp?.ToggleMode();
        var exit = new ToolStripMenuItem("退出汪控");
        exit.Click += (_, _) => App.CurrentApp?.ExitApp();

        menu.Items.Add(show);
        menu.Items.Add(settings);
        menu.Items.Add(toggle);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exit);

        _icon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "汪控 PawPilot · 键鼠与手柄小伙伴",
            ContextMenuStrip = menu,
            Visible = true
        };

        _icon.DoubleClick += (_, _) => App.CurrentApp?.ShowMain();
    }

    public void ShowHiddenHint()
    {
        if (_hintShown)
        {
            return;
        }

        _hintShown = true;
        _icon.BalloonTipTitle = "汪控还在陪着你";
        _icon.BalloonTipText = "双击托盘里的狗爪图标，就能把我叫回来。";
        _icon.BalloonTipIcon = ToolTipIcon.None;
        _icon.ShowBalloonTip(2200);
    }

    private static Icon LoadIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(path))
            {
                var icon = Icon.ExtractAssociatedIcon(path);
                if (icon is not null)
                {
                    return icon;
                }
            }
        }
        catch
        {
            // Fall through to the system icon.
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
