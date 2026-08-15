using System.Net;
using System.Net.Sockets;

namespace Edi.AspNetCore.Utils;

/// <summary>
/// Provides Internet Protocol address classification helpers.
/// </summary>
public static class IPAddressHelper
{
    // Ordinary public Internet addresses exclude all IPv4 special-purpose ranges
    // registered by IANA, plus multicast and reserved address space.
    private static readonly IPNetwork[] NonPublicIPv4Networks =
    [
        new(IPAddress.Parse("0.0.0.0"), 8),
        new(IPAddress.Parse("10.0.0.0"), 8),
        new(IPAddress.Parse("100.64.0.0"), 10),
        new(IPAddress.Parse("127.0.0.0"), 8),
        new(IPAddress.Parse("169.254.0.0"), 16),
        new(IPAddress.Parse("172.16.0.0"), 12),
        new(IPAddress.Parse("192.0.0.0"), 24),
        new(IPAddress.Parse("192.0.2.0"), 24),
        new(IPAddress.Parse("192.31.196.0"), 24),
        new(IPAddress.Parse("192.52.193.0"), 24),
        new(IPAddress.Parse("192.88.99.0"), 24),
        new(IPAddress.Parse("192.168.0.0"), 16),
        new(IPAddress.Parse("192.175.48.0"), 24),
        new(IPAddress.Parse("198.18.0.0"), 15),
        new(IPAddress.Parse("198.51.100.0"), 24),
        new(IPAddress.Parse("203.0.113.0"), 24),
        new(IPAddress.Parse("224.0.0.0"), 4),
        new(IPAddress.Parse("240.0.0.0"), 4)
    ];

    // IPv6 ordinary public Internet addresses currently use 2000::/3. These
    // special-purpose subnets are excluded even when a protocol permits global forwarding.
    private static readonly IPNetwork PublicIPv6Network = new(IPAddress.Parse("2000::"), 3);

    private static readonly IPNetwork[] NonPublicIPv6Networks =
    [
        new(IPAddress.Parse("2001::"), 23),
        new(IPAddress.Parse("2001:db8::"), 32),
        new(IPAddress.Parse("2002::"), 16),
        new(IPAddress.Parse("2620:4f:8000::"), 48),
        new(IPAddress.Parse("3fff::"), 20)
    ];

    /// <summary>
    /// Determines whether a string contains an ordinary public Internet IP address.
    /// </summary>
    /// <param name="ipAddress">An IPv4 or IPv6 address.</param>
    /// <returns>
    /// <c>true</c> for an ordinary public Internet address; otherwise, <c>false</c>.
    /// Invalid, private, loopback, link-local, documentation, reserved, multicast,
    /// transition, tunneling, and other special-use addresses return <c>false</c>.
    /// </returns>
    public static bool IsPublicIPAddress(string ipAddress) =>
        IPAddress.TryParse(ipAddress, out var address) && IsPublicIPAddress(address);

    /// <summary>
    /// Determines whether an address is an ordinary public Internet IP address.
    /// </summary>
    /// <param name="ipAddress">An IPv4 or IPv6 address.</param>
    /// <returns>
    /// <c>true</c> for an ordinary public Internet address; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsPublicIPAddress(IPAddress ipAddress)
    {
        if (ipAddress is null)
        {
            return false;
        }

        if (ipAddress.IsIPv4MappedToIPv6)
        {
            ipAddress = ipAddress.MapToIPv4();
        }

        return ipAddress.AddressFamily switch
        {
            AddressFamily.InterNetwork => NonPublicIPv4Networks.All(network => !network.Contains(ipAddress)),
            AddressFamily.InterNetworkV6 =>
                PublicIPv6Network.Contains(ipAddress) &&
                NonPublicIPv6Networks.All(network => !network.Contains(ipAddress)),
            _ => false
        };
    }
}
