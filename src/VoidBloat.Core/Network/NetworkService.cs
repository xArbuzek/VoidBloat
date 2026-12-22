using System.Net.NetworkInformation;
using System.Text;
using VoidBloat.Core.Logging;
using VoidBloat.Core.Platform;

namespace VoidBloat.Core.Network;

/// <summary>
/// Network diagnostics and optimization: DNS cache flush, connection status, TCP/IP settings preview.
/// </summary>
public sealed class NetworkService(IPowerShellRunner powerShell, IPrivilegeChecker privileges, IAppLogger log)
{
    public sealed record DnsEntry(string Name, string IpAddress, string Type);
    public sealed record NetworkInterfaceInfo(string Name, string Description, string Status, string Speed, string MacAddress, string IpAddresses);

    /// <summary>Flushes the DNS resolver cache.</summary>
    public async Task<NetworkResult> FlushDnsAsync()
    {
        if (!privileges.IsAdministrator)
            return new NetworkResult(false, null, "Administrator rights are required to flush DNS cache.");

        try
        {
            var result = await powerShell.RunAsync("Clear-DnsClientCache; ipconfig /flushdns", default).ConfigureAwait(false);
            if (result.ExitCode != 0)
                return new NetworkResult(false, null, $"Failed to flush DNS cache: {FirstLine(result.StdErr)}");

            log.Info("DNS cache flushed successfully.");
            return new NetworkResult(true, "DNS cache flushed successfully.", null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.Error("Failed to flush DNS cache.", ex);
            return new NetworkResult(false, null, ex.Message);
        }
    }

    /// <summary>Resets network adapters using netsh winsock reset and netsh int ip reset.</summary>
    public async Task<NetworkResult> ResetNetworkAsync()
    {
        if (!privileges.IsAdministrator)
            return new NetworkResult(false, null, "Administrator rights are required to reset network settings.");

        try
        {
            var winsockResult = await powerShell.RunAsync("netsh winsock reset", default).ConfigureAwait(false);
            var ipResult = await powerShell.RunAsync("netsh int ip reset", default).ConfigureAwait(false);

            if (winsockResult.ExitCode != 0 && ipResult.ExitCode != 0)
                return new NetworkResult(false, null,
                    $"Network reset failed. Winsock: {FirstLine(winsockResult.StdErr)}. IP: {FirstLine(ipResult.StdErr)}.");

            return new NetworkResult(true,
                "Network settings reset successfully. A restart is required for changes to take effect.", null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.Error("Failed to reset network settings.", ex);
            return new NetworkResult(false, null, ex.Message);
        }
    }

    /// <summary>Returns basic connectivity information: DNS servers, gateway, active interfaces.</summary>
    public NetworkDiagnostic GetDiagnostics()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Network Diagnostics:");
        sb.AppendLine();

        // DNS servers
        var dns = GetDnsServers();
        sb.AppendLine("DNS Servers:");
        foreach (var server in dns)
            sb.AppendLine($"  - {server.Name}: {server.IpAddress} ({server.Type})");
        sb.AppendLine();

        // Active interfaces
        var interfaces = GetActiveNetworkInterfaces();
        sb.AppendLine("Network Interfaces:");
        foreach (var iface in interfaces)
        {
            sb.AppendLine($"  - {iface.Name} ({iface.Description}): {iface.Status}");
            sb.AppendLine($"      Speed: {iface.Speed}, MAC: {iface.MacAddress}");
            sb.AppendLine($"      IP: {iface.IpAddresses}");
        }

        return new NetworkDiagnostic(sb.ToString());
    }

    /// <summary>Gets configured DNS servers per network interface.</summary>
    private List<DnsEntry> GetDnsServers()
    {
        var results = new List<DnsEntry>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                var props = nic.GetIPProperties();
                var dnsAddresses = props.DnsAddresses;
                foreach (var dns in dnsAddresses)
                    results.Add(new DnsEntry(nic.Name, dns.ToString(), dns.AddressFamily.ToString()));
            }
        }
        catch { /* swallow */ }
        return results;
    }

    /// <summary>Gets active network interfaces with key details.</summary>
    private List<NetworkInterfaceInfo> GetActiveNetworkInterfaces()
    {
        var results = new List<NetworkInterfaceInfo>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus == OperationalStatus.Up)
                {
                    var props = nic.GetIPProperties();
                    var ips = props.UnicastAddresses
                        .Where(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork || u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                        .Select(u => u.Address.ToString())
                        .ToList();

                    results.Add(new NetworkInterfaceInfo(
                        nic.Name,
                        nic.Description ?? "Unknown",
                        nic.OperationalStatus.ToString(),
                        nic.Speed.ToString(),
                        nic.GetPhysicalAddress().ToString(),
                        ips.Count > 0 ? string.Join(", ", ips) : "No IP assigned"));
                }
            }
        }
        catch { /* swallow */ }
        return results;
    }

    private static string FirstLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "unknown error";
}

public sealed record NetworkResult(bool Success, string? Message, string? Error);

public sealed record NetworkDiagnostic(string Output);