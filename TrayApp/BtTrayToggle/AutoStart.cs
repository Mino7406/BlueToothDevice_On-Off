using Microsoft.Win32;

namespace BtTrayToggle;

/// <summary>Windows 로그인 시 자동 실행 등록(HKCU Run 키). 관리자 매니페스트 앱이라 로그인마다 UAC가 한 번 뜬다.</summary>
public static class AutoStart
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "BtTrayToggle";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
        return key?.GetValue(ValueName) != null;
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true)
            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

        if (enabled)
        {
            var exePath = Environment.ProcessPath ?? Application.ExecutablePath;
            key.SetValue(ValueName, $"\"{exePath}\"");
        } else {
            key.DeleteValue(ValueName, false);
        }
    }
}
