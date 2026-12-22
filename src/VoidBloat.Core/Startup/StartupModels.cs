namespace VoidBloat.Core.Startup;

public enum StartupSource { RegistryCurrentUser, RegistryMachine, RegistryMachine32, FolderUser, FolderCommon }

public sealed record StartupItem(
    string Name, string Command, StartupSource Source, string Location, string FilePath, string Publisher, bool IsEnabled)
{
    /// <summary>All-users entries live in HKLM / the common Startup folder and need an elevated process to change.</summary>
    public bool RequiresAdmin => Source is StartupSource.RegistryMachine or StartupSource.RegistryMachine32 or StartupSource.FolderCommon;
}
