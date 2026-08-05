using System.Text.Json;
using System.Text.Json.Serialization;

namespace BtTrayToggle;

public class DeviceEntry
{
    public string Name { get; set; } = "";
    public string Mac { get; set; } = "";
}

public class DeviceConfig
{
    public List<DeviceEntry> Devices { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string ConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BtTrayToggle",
        "devices.json");

    public static DeviceConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var loaded = JsonSerializer.Deserialize<DeviceConfig>(json, JsonOptions);
                if (loaded != null) return loaded;
            }
        } catch {
            // 손상된 설정 파일은 빈 목록으로 대체 (기기 관리 화면에서 다시 구성)
        }
        return new DeviceConfig();
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(ConfigPath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }
}
