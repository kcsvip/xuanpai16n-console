using System.Text.Json;

namespace Mechrevo.Hardware.Core;

/// <summary>
/// 机型识别结果的磁盘缓存快照。
/// 冷启动时先命中缓存，立即给出机型信息，避免每次打开主窗口都重做一遍 WMI 全量探测；
/// 真正的硬件探测随后在后台跑一次，用实时结果覆盖缓存，保证换机 / 刷 BIOS 后能自动纠正。
/// 只缓存稳定属性（SMBIOS 身份、CPU/GPU 名称、面板描述）。
/// 功率、MUX、亮度、触控板、无线、遥测等易变状态一律不缓存，仍走实时探测。
/// </summary>
internal sealed class IdentityCacheSnapshot
{
    public int Version { get; set; } = IdentityCacheStore.CurrentVersion;

    public DateTime SavedAtUtc { get; set; }

    public string SystemManufacturer { get; set; } = "";
    public string SystemModel { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string BaseBoardManufacturer { get; set; } = "";
    public string BaseBoardProduct { get; set; } = "";
    public string BiosVersion { get; set; } = "";

    public string EcVersion { get; set; } = "";
    public bool OemEnvDetected { get; set; }

    public string CpuName { get; set; } = "";
    public double CpuBaseClockMhz { get; set; }

    public string DgpuName { get; set; } = "";
    public string IgpuName { get; set; } = "";

    public string DisplaySummary { get; set; } = "";
    public string PanelModel { get; set; } = "";
    public string PanelHardwareId { get; set; } = "";
}

internal static class IdentityCacheStore
{
    internal const int CurrentVersion = 1;

    private static readonly object Sync = new();
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    internal static string CacheFilePath =>
        Path.Combine(ConsolePaths.ConfigDirectory, "identity-cache.json");

    internal static bool TryLoad(out IdentityCacheSnapshot snapshot)
    {
        snapshot = new IdentityCacheSnapshot();
        try
        {
            lock (Sync)
            {
                string path = CacheFilePath;
                if (!File.Exists(path)) return false;

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;

                var parsed = JsonSerializer.Deserialize<IdentityCacheSnapshot>(json, Options);
                if (parsed is null || parsed.Version != CurrentVersion) return false;

                snapshot = parsed;
                return true;
            }
        }
        catch
        {
            return false;
        }
    }

    internal static void Save(IdentityCacheSnapshot snapshot)
    {
        try
        {
            lock (Sync)
            {
                string dir = ConsolePaths.ConfigDirectory;
                Directory.CreateDirectory(dir);

                string target = CacheFilePath;
                string tmp = target + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(snapshot, Options));
                File.Move(tmp, target, overwrite: true);
            }
        }
        catch
        {
        }
    }
}
