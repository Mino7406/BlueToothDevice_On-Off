using System.Management;
using System.Runtime.InteropServices;

namespace BtTrayToggle;

public record PnpDeviceInfo(string InstanceId, string FriendlyName, bool IsOk);

public record ToggleResult(string Name, bool TurnedOn, int Ok, int Fail);

/// <summary>
/// PnP 장치 조회/토글. PowerShell의 Get-PnpDevice / Enable-PnpDevice / Disable-PnpDevice와
/// 동일한 하위 계층(WMI Win32_PnPEntity 조회 + cfgmgr32 CM_Enable_DevNode/CM_Disable_DevNode)을 사용한다.
/// </summary>
public static class PnpToggler
{
    public static List<PnpDeviceInfo> FindByMac(string mac)
    {
        var results = new List<PnpDeviceInfo>();
        using var searcher = new ManagementObjectSearcher("SELECT DeviceID, Name, Status FROM Win32_PnPEntity");
        foreach (ManagementBaseObject mo in searcher.Get())
        {
            var id = mo["DeviceID"] as string ?? "";
            if (id.IndexOf(mac, StringComparison.OrdinalIgnoreCase) < 0) continue;

            var name = mo["Name"] as string ?? id;
            var status = mo["Status"] as string ?? "";
            results.Add(new PnpDeviceInfo(id, name, string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)));
        }
        return results;
    }

    /// <summary>기기 추가 화면에서 고를 수 있도록 현재 PnP 목록의 블루투스 장치를 나열한다.</summary>
    public static List<PnpDeviceInfo> ListBluetoothDevices()
    {
        var results = new List<PnpDeviceInfo>();
        using var searcher = new ManagementObjectSearcher("SELECT DeviceID, Name, Status FROM Win32_PnPEntity WHERE DeviceID LIKE 'BTH%'");
        foreach (ManagementBaseObject mo in searcher.Get())
        {
            var id = mo["DeviceID"] as string ?? "";
            var name = mo["Name"] as string ?? id;
            var status = mo["Status"] as string ?? "";
            results.Add(new PnpDeviceInfo(id, name, string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)));
        }
        return results;
    }

    /// <summary>등록된 MAC의 노드들을 조회해 현재 상태의 반대로 토글한다. 장치가 없으면 null.</summary>
    public static ToggleResult? Toggle(string mac)
    {
        var devices = FindByMac(mac);
        if (devices.Count == 0) return null;

        var name = devices[0].FriendlyName;
        var isOn = devices.Exists(d => d.IsOk);

        var ok = 0;
        var fail = 0;
        foreach (var d in devices)
        {
            if (SetEnabled(d.InstanceId, !isOn)) ok++;
            else fail++;
        }
        return new ToggleResult(name, !isOn, ok, fail);
    }

    private static bool SetEnabled(string instanceId, bool enable)
    {
        var cr = CM_Locate_DevNodeW(out var devInst, instanceId, CM_LOCATE_DEVNODE_NORMAL);
        if (cr != CR_SUCCESS) return false;

        cr = enable ? CM_Enable_DevNode(devInst, 0) : CM_Disable_DevNode(devInst, 0);
        return cr == CR_SUCCESS;
    }

    private const int CR_SUCCESS = 0;
    private const uint CM_LOCATE_DEVNODE_NORMAL = 0;

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNodeW(out uint pdnDevInst, string pDeviceID, uint ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Enable_DevNode(uint dnDevInst, uint ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Disable_DevNode(uint dnDevInst, uint ulFlags);
}
