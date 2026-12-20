using System;
using System.IO;
using System.Text.Json;
using Mechrevo.Hardware.Core;

namespace Mechrevo.Console.Services;

/// <summary>
/// 锁键提示（大写/数字/滚动锁定）配置读写。
/// 与 Mechrevo.TrayOsd 共用 %ProgramData%\MechrevoConsole\config\lockkey-osd.json，
/// TrayOsd 侧的轮询会自行感知变更，无需经过后端服务。
/// </summary>
internal static class LockKeyOsdConfig
{
    private const string FileName = "lockkey-osd.json";

    public static string FilePath => Path.Combine(ConsolePaths.ConfigDirectory, FileName);

    public static bool ReadEnabled()
    {
        try
        {
            if (!File.Exists(FilePath)) return true;
            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return true;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (!prop.Name.Equals("lockKeyEnabled", StringComparison.OrdinalIgnoreCase)) continue;
                if (prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    return prop.Value.GetBoolean();
            }
            return true;
        }
        catch
        {
            return true;
        }
    }

    public static bool WriteEnabled(bool enabled)
    {
        try
        {
            Directory.CreateDirectory(ConsolePaths.ConfigDirectory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new { lockKeyEnabled = enabled }));
            return true;
        }
        catch
        {
            return false;
        }
    }
}
