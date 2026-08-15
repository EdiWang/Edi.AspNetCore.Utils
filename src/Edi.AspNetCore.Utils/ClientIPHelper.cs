using Microsoft.AspNetCore.Http;

namespace Edi.AspNetCore.Utils;

/// <summary>
/// Provides utilities for extracting client IP addresses from HTTP requests in ASP.NET Core applications.
/// Forwarded addresses must be processed by ASP.NET Core Forwarded Headers Middleware first.
/// </summary>
public static class ClientIPHelper
{
    /// <summary>
    /// Extracts the client IP address from the HTTP connection.
    /// </summary>
    /// <param name="context">The HTTP context containing request information.</param>
    /// <returns>
    /// The client IP address as a string, or null if the context or remote address is unavailable.
    /// </returns>
    /// <remarks>
    /// Configure trusted proxies with ASP.NET Core Forwarded Headers Middleware before calling this method.
    /// Raw forwarding headers are deliberately ignored because request headers can be spoofed by clients.
    /// IPv4-mapped IPv6 addresses are normalized to IPv4 text.
    /// </remarks>
    public static string GetClientIP(HttpContext context)
    {
        var address = context?.Connection?.RemoteIpAddress;
        if (address is null)
        {
            return null;
        }

        return address.IsIPv4MappedToIPv6
            ? address.MapToIPv4().ToString()
            : address.ToString();
    }
}
