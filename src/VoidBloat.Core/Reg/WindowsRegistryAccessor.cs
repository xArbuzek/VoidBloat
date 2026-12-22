using System.Globalization;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace VoidBloat.Core.Reg;

/// <summary>Real registry implementation. Always uses the 64-bit registry view.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRegistryAccessor : IRegistryAccessor
{
    private static RegistryKey Root(RegHive hive) => RegistryKey.OpenBaseKey(
        hive == RegHive.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine,
        RegistryView.Registry64);

    public bool KeyExists(RegHive hive, string subKey)
    {
        using var root = Root(hive);
        using var key = root.OpenSubKey(subKey, writable: false);
        return key is not null;
    }

    public RegValue? GetValue(RegHive hive, string subKey, string name)
    {
        using var root = Root(hive);
        using var key = root.OpenSubKey(subKey, writable: false);
        var raw = key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (key is null || raw is null) return null;

        return key.GetValueKind(name) switch
        {
            RegistryValueKind.DWord => RegValue.DWord(Convert.ToInt32(raw, CultureInfo.InvariantCulture)),
            RegistryValueKind.Binary => RegValue.Binary((byte[])raw),
            _ => RegValue.Str(Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty),
        };
    }

    public IReadOnlyList<string> GetValueNames(RegHive hive, string subKey)
    {
        using var root = Root(hive);
        using var key = root.OpenSubKey(subKey, writable: false);
        return key?.GetValueNames().Where(n => n.Length > 0).ToList() ?? new List<string>();
    }

    public void SetValue(RegHive hive, string subKey, string name, RegValue value)
    {
        using var root = Root(hive);
        using var key = root.CreateSubKey(subKey, writable: true)
            ?? throw new InvalidOperationException($"Cannot open or create registry key '{subKey}'.");

        switch (value.Type)
        {
            case RegType.DWord:
                key.SetValue(name, int.Parse(value.Data, CultureInfo.InvariantCulture), RegistryValueKind.DWord);
                break;
            case RegType.Binary:
                key.SetValue(name, Convert.FromHexString(value.Data), RegistryValueKind.Binary);
                break;
            default:
                key.SetValue(name, value.Data, RegistryValueKind.String);
                break;
        }
    }

    public void DeleteValue(RegHive hive, string subKey, string name)
    {
        using var root = Root(hive);
        using var key = root.OpenSubKey(subKey, writable: true);
        key?.DeleteValue(name, throwOnMissingValue: false);
    }
}
