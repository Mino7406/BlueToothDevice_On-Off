namespace BtTrayToggle;

public class ManageDevicesForm : Form
{
    private readonly DeviceConfig _config;
    private readonly ListView _listView;

    public ManageDevicesForm(DeviceConfig config)
    {
        _config = config;

        Text = "기기 관리";
        Width = 480;
        Height = 400;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;

        _listView = new ListView
        {
            Left = 10, Top = 10, Width = 445, Height = 220,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
        };
        _listView.Columns.Add("이름", 200);
        _listView.Columns.Add("MAC 주소", 220);
        RefreshList();

        var btnAdd = new Button { Text = "직접 추가...", Left = 10, Top = 240, Width = 110 };
        var btnAutoFind = new Button { Text = "자동 검색...", Left = 130, Top = 240, Width = 110 };
        var btnRemove = new Button { Text = "삭제", Left = 250, Top = 240, Width = 90 };

        btnAdd.Click += (_, _) => AddDevice();
        btnAutoFind.Click += (_, _) => AutoFindDevice();
        btnRemove.Click += (_, _) => RemoveSelected();

        var btnClose = new Button { Text = "닫기", Left = 365, Top = 320, Width = 90, DialogResult = DialogResult.OK };

        Controls.Add(_listView);
        Controls.Add(btnAdd);
        Controls.Add(btnAutoFind);
        Controls.Add(btnRemove);
        Controls.Add(btnClose);

        AcceptButton = btnClose;
        CancelButton = btnClose;
    }

    private void RefreshList()
    {
        _listView.Items.Clear();
        foreach (var d in _config.Devices)
        {
            var item = new ListViewItem(d.Name);
            item.SubItems.Add(d.Mac);
            item.Tag = d;
            _listView.Items.Add(item);
        }
    }

    private void AddDevice()
    {
        using var dlg = new DeviceEditDialog();
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        _config.Devices.Add(new DeviceEntry { Name = dlg.DeviceName, Mac = dlg.Mac });
        RefreshList();
    }

    private void AutoFindDevice()
    {
        List<PnpDeviceInfo> found;
        try
        {
            found = PnpToggler.ListBluetoothDevices();
        } catch (Exception ex) {
            MessageBox.Show(this, $"블루투스 장치 목록을 가져오지 못했습니다: {ex.Message}",
                "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using var dlg = new BluetoothPickerDialog(found);
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Selected is not { } sel) return;

        _config.Devices.Add(new DeviceEntry { Name = sel.Name, Mac = sel.Mac });
        RefreshList();
    }

    private void RemoveSelected()
    {
        if (_listView.SelectedItems.Count == 0) return;

        var entry = (DeviceEntry)_listView.SelectedItems[0].Tag!;
        _config.Devices.Remove(entry);
        RefreshList();
    }
}
