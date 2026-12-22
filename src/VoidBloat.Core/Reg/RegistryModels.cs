using System.Globalization;

namespace VoidBloat.Core.Reg;

/// <summary>Registry hives VoidBloat is allowed to touch.</summary>
public enum RegHive { CurrentUser, LocalMachine }

/// <summary>Registry value types supported by VoidBloat.</summary>
public enum RegType { DWord, String, Binary }

/// <summary>
/// A registry value in a serialisable, comparable form.
/// DWORDs are stored as invariant decimal text, binary values as upper-case hex text.
/// </summary>
public readonly record struct RegValue(RegType Type, string Data)
{
    public static RegValue DWord(int value) => new(RegType.DWord, value.ToString(CultureInfo.InvariantCulture));
    public static RegValue Str(string value) => new(RegType.String, value);
    public static RegValue Binary(byte[] value) => new(RegType.Binary, Convert.ToHexString(value));

    public override string ToString() => Type switch
    {
        RegType.DWord => $"{Data} (DWORD)",
        RegType.Binary => $"{Data} (binary)",
        _ => $"\"{Data}\" (string)",
    };
}
