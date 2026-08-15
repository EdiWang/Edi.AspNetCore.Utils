using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Sockets;

namespace Edi.AspNetCore.Utils;

/// <summary>
/// Resolves host names to IP addresses for public HTTP URL validation and connection creation.
/// </summary>
public interface IHostAddressResolver
{
    /// <summary>
    /// Resolves every address currently associated with a host name.
    /// </summary>
    Task<IPAddress[]> GetHostAddressesAsync(string host, CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves host names with the system DNS resolver.
/// </summary>
public sealed class DnsHostAddressResolver : IHostAddressResolver
{
    /// <inheritdoc />
    public Task<IPAddress[]> GetHostAddressesAsync(string host, CancellationToken cancellationToken = default) =>
        Dns.GetHostAddressesAsync(host, cancellationToken);
}

/// <summary>
/// Validates that HTTP and HTTPS URLs resolve exclusively to ordinary public Internet addresses.
/// </summary>
public interface IPublicHttpUrlValidator
{
    /// <summary>
    /// Determines whether a URL uses HTTP or HTTPS and every resolved address is public.
    /// </summary>
    Task<bool> IsPublicHttpUrlAsync(Uri uri, CancellationToken cancellationToken = default);
}

/// <summary>
/// Default public HTTP URL validator.
/// </summary>
public sealed class PublicHttpUrlValidator(IHostAddressResolver addressResolver) : IPublicHttpUrlValidator
{
    /// <inheritdoc />
    public async Task<bool> IsPublicHttpUrlAsync(Uri uri, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (!uri.IsAbsoluteUri || uri.Scheme is not "http" and not "https")
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        if (IPAddress.TryParse(uri.IdnHost, out var literalAddress))
        {
            return IPAddressHelper.IsPublicIPAddress(literalAddress);
        }

        IPAddress[] addresses;
        try
        {
            addresses = await addressResolver.GetHostAddressesAsync(uri.IdnHost, cancellationToken);
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            return false;
        }

        return addresses.Length > 0 && addresses.All(IPAddressHelper.IsPublicIPAddress);
    }
}

/// <summary>
/// Creates HTTP handlers that connect only to checked public addresses.
/// </summary>
public sealed class PublicHttpMessageHandlerFactory(IHostAddressResolver addressResolver)
{
    /// <summary>
    /// Creates a handler with redirects, cookies, and proxy use disabled. DNS results are
    /// validated immediately before a socket is connected to prevent DNS rebinding bypasses.
    /// </summary>
    public SocketsHttpHandler Create() =>
        new()
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectCallback = ConnectToPublicAddressAsync
        };

    private async ValueTask<Stream> ConnectToPublicAddressAsync(
        SocketsHttpConnectionContext context,
        CancellationToken cancellationToken)
    {
        var addresses = await addressResolver.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
        if (addresses.Length == 0 || addresses.Any(address => !IPAddressHelper.IsPublicIPAddress(address)))
        {
            throw new HttpRequestException($"Host '{context.DnsEndPoint.Host}' resolved to a non-public address.");
        }

        Exception lastException = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException ex)
            {
                socket.Dispose();
                lastException = ex;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw new HttpRequestException($"Unable to connect to public host '{context.DnsEndPoint.Host}'.", lastException);
    }
}

/// <summary>
/// Registers the shared public HTTP URL validation and connection services.
/// </summary>
public static class PublicHttpClientSafetyServiceCollectionExtensions
{
    /// <summary>
    /// Adds the public HTTP URL validator, DNS resolver, and safe handler factory.
    /// </summary>
    public static IServiceCollection AddPublicHttpClientSafety(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IHostAddressResolver, DnsHostAddressResolver>();
        services.TryAddSingleton<IPublicHttpUrlValidator, PublicHttpUrlValidator>();
        services.TryAddSingleton<PublicHttpMessageHandlerFactory>();
        return services;
    }
}
