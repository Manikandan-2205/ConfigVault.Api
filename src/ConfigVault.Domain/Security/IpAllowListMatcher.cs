using System.Net;

namespace ConfigVault.Domain.Security;

/// <summary>
/// Matches client IP addresses against a comma-separated allowlist of exact IPs or CIDR ranges.
/// </summary>
public static class IpAllowListMatcher
{
    public static bool IsAllowed(string? allowedIps, string? clientIp)
    {
        if (string.IsNullOrWhiteSpace(allowedIps))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(clientIp) || !IPAddress.TryParse(clientIp, out var remote))
        {
            return false;
        }

        if (remote.IsIPv4MappedToIPv6)
        {
            remote = remote.MapToIPv4();
        }

        var entries = allowedIps.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            if (entry.Contains('/', StringComparison.Ordinal))
            {
                if (IPNetwork.TryParse(entry, out var network) && network.Contains(remote))
                {
                    return true;
                }
            }
            else if (IPAddress.TryParse(entry, out var allowed))
            {
                if (allowed.IsIPv4MappedToIPv6)
                {
                    allowed = allowed.MapToIPv4();
                }

                if (allowed.Equals(remote))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static bool AreEntriesValid(string? allowedIps)
    {
        if (string.IsNullOrWhiteSpace(allowedIps))
        {
            return true;
        }

        var entries = allowedIps.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            if (entry.Contains('/', StringComparison.Ordinal))
            {
                if (!IPNetwork.TryParse(entry, out _))
                {
                    return false;
                }
            }
            else if (!IPAddress.TryParse(entry, out _))
            {
                return false;
            }
        }

        return true;
    }
}
