using System.Text.RegularExpressions;

namespace BtTrayToggle;

/// <summary>현재 PnP 목록에서 블루투스 장치를 보여주고 MAC/이름을 골라 반환하는 창.</summary>
public partial class BluetoothPickerDialog : Form
{
    public (string Mac, string Name)? Selected { get; private set; }

    private readonly ListView _list;

    public BluetoothPickerDialog(List<PnpDeviceInfo> devices)
    {
        Text = "블루투스 기기 선택";
        Width = 520;
        Height = 400;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;

        _list = new ListView
        {
            Left = 10, Top = 10, Width = 480, Height = 280,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
        };
        _list.Columns.Add("이름", 240);
        _list.Columns.Add("상태", 60);
        _list.Columns.Add("MAC", 150);

        foreach (var d in devices)
        {
            var m = MacRegex().Match(d.InstanceId);
            if (!m.Success) continue; // MAC을 뽑을 수 없는 항목은 후보에서 제외

            var mac = m.Groups[1].Value.ToUpperInvariant();
            var item = new ListViewItem(d.FriendlyName);
            item.SubItems.Add(d.IsOk ? "켜짐" : "꺼짐");
            item.SubItems.Add(mac);
            item.Tag = (mac, d.FriendlyName);
            _list.Items.Add(item);
        }

        Controls.Add(_list);

        if (_list.Items.Count == 0)
        {
            Controls.Add(new Label
            {
                Text = "페어링된 블루투스 기기를 찾을 수 없습니다.\n(장치 관리자에 한 번이라도 표시된 적이 있어야 합니다.)",
                Left = 10, Top = 120, Width = 480, Height = 40,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
            });
        }

        var ok = new Button { Text = "선택", Left = 330, Top = 300, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Left = 420, Top = 300, Width = 80, DialogResult = DialogResult.Cancel };

        ok.Click += (_, _) =>
        {
            if (_list.SelectedItems.Count == 0)
            {
                DialogResult = DialogResult.None;
                return;
            }
            Selected = ((string, string))_list.SelectedItems[0].Tag!;
        };

        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    [GeneratedRegex("DEV_([0-9A-Fa-f]{12})", RegexOptions.IgnoreCase)]
    private static partial Regex MacRegex();
}
