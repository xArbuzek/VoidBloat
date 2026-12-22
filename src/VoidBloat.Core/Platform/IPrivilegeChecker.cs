using System.Runtime.Versioning;
using System.Security.Principal;

namespace VoidBloat.Core.Platform;

public interface IPrivilegeChecker
{
    bool IsAdministrator { get; }
}

[SupportedOSPlatform("windows")]
public sealed class WindowsPrivilegeChecker : IPrivilegeChecker
{
    public bool IsAdministrator { get; } = Detect();

    private static bool Detect()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
