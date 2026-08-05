namespace BtTrayToggle;

public class DeviceEditDialog : Form
{
    public string DeviceName { get; private set; } = "";
    public string Mac { get; private set; } = "";

    private readonly TextBox _nameBox;
    private readonly TextBox _macBox;

    public DeviceEditDialog(string title = "기기 추가", string initialName = "", string initialMac = "")
    {
        Text = title;
        Width = 380;
        Height = 170;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        Controls.Add(new Label { Text = "이름", Left = 20, Top = 20, Width = 70 });
        Controls.Add(new Label { Text = "MAC 주소", Left = 20, Top = 55, Width = 70 });

        _nameBox = new TextBox { Left = 100, Top = 17, Width = 240, Text = initialName };
        _macBox = new TextBox { Left = 100, Top = 52, Width = 240, Text = initialMac };
        Controls.Add(_nameBox);
        Controls.Add(_macBox);

        var ok = new Button { Text = "확인", Left = 160, Top = 90, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Left = 250, Top = 90, Width = 80, DialogResult = DialogResult.Cancel };

        ok.Click += (_, _) =>
        {
            var normalizedMac = new string(_macBox.Text.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(_nameBox.Text) || normalizedMac.Length != 12)
            {
                MessageBox.Show(this, "이름을 입력하고, MAC 주소는 12자리 16진수여야 합니다.",
                    "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }
            DeviceName = _nameBox.Text.Trim();
            Mac = normalizedMac;
        };

        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }
}
