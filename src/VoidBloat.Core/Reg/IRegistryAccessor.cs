namespace VoidBloat.Core.Reg;

/// <summary>Minimal registry abstraction so the engine can be unit-tested without touching the real registry.</summary>
public interface IRegistryAccessor
{
    bool KeyExists(RegHive hive, string subKey);
    RegValue? GetValue(RegHive hive, string subKey, string name);
    IReadOnlyList<string> GetValueNames(RegHive hive, string subKey);
    void SetValue(RegHive hive, string subKey, string name, RegValue value);
    void DeleteValue(RegHive hive, string subKey, string name);
}
