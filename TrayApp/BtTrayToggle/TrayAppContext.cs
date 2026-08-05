namespace BtTrayToggle;

public class TrayAppContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly DeviceConfig _config;

    public TrayAppContext()
    {
        _config = DeviceConfig.Load();
        _trayIcon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Shield,
            Text = "블루투스 기기 토글",
            Visible = true,
        };
        _trayIcon.DoubleClick += (_, _) => OpenManage();

        RebuildMenu();
    }

    private void RebuildMenu()
    {
        var menu = new ContextMenuStrip();

        if (_config.Devices.Count == 0)
        {
            menu.Items.Add("등록된 기기가 없습니다").Enabled = false;
        } else {
            foreach (var dev in _config.Devices)
            {
                var found = PnpToggler.FindByMac(dev.Mac);
                var exists = found.Count > 0;
                var isOn = exists && found.Exists(d => d.IsOk);
                var label = exists
                    ? $"{(isOn ? "●" : "○")}  {dev.Name}"
                    : $"⚠  {dev.Name} (찾을 수 없음)";

                var item = new ToolStripMenuItem(label) { Enabled = exists };
                item.Click += (_, _) => ToggleDevice(dev);
                menu.Items.Add(item);
            }
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("새로고침", null, (_, _) => RebuildMenu());
        menu.Items.Add("기기 관리...", null, (_, _) => OpenManage());
        menu.Items.Add(new ToolStripSeparator());

        var autoStart = new ToolStripMenuItem("Windows 시작 시 자동 실행") {
            CheckOnClick = true,
            Checked = AutoStart.IsEnabled(),
        };
        autoStart.Click += (_, _) => AutoStart.SetEnabled(autoStart.Checked);
        menu.Items.Add(autoStart);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("종료", null, (_, _) => ExitApp());

        _trayIcon.ContextMenuStrip = menu;
    }

    private void ToggleDevice(DeviceEntry dev)
    {
        ToggleResult? result;
        try
        {
            result = PnpToggler.Toggle(dev.Mac);
        } catch (Exception ex) {
            ShowBalloon("블루투스 토글 실패", $"'{dev.Name}': {ex.Message}", ToolTipIcon.Error);
            return;
        }

        if (result == null)
        {
            ShowBalloon("블루투스 토글 실패", $"'{dev.Name}' 에 해당하는 장치를 찾을 수 없습니다.", ToolTipIcon.Error);
        } else if (result.Ok > 0) {
            var verb = result.TurnedOn ? "켰습니다" : "껐습니다";
            ShowBalloon("블루투스 토글 완료", $"'{result.Name}' {verb} (노드 {result.Ok}개 처리, {result.Fail}개 건너뜀)", ToolTipIcon.Info);
        } else {
            ShowBalloon("블루투스 토글 실패", $"'{dev.Name}' 처리에 실패했습니다. 관리자 권한/장치 상태를 확인하세요.", ToolTipIcon.Error);
        }

        RebuildMenu();
    }

    private void ShowBalloon(string title, string text, ToolTipIcon icon)
    {
        _trayIcon.BalloonTipTitle = title;
        _trayIcon.BalloonTipText = text;
        _trayIcon.BalloonTipIcon = icon;
        _trayIcon.ShowBalloonTip(4000);
    }

    private void OpenManage()
    {
        using var form = new ManageDevicesForm(_config);
        form.ShowDialog();
        _config.Save();
        RebuildMenu();
    }

    private void ExitApp()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}
