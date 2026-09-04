using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Edi.AspNetCore.Utils;

public static class SmartXFFHeaderExtensions
{
    private const int MaxHeaderNameLength = 40;
    private const string ForwardedHeadersSection = "ForwardedHeaders";
    private const string HeaderNameKey = "HeaderName";
    private const string KnownProxiesKey = "KnownProxies";

    public static void UseSmartXFFHeader(this WebApplication app)
    {
        var fho = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };

        ConfigureForwardedForHeaderName(app, fho);
        ConfigureKnownProxies(app, fho);

        app.UseForwardedHeaders(fho);
    }

    private static void ConfigureForwardedForHeaderName(WebApplication app, ForwardedHeadersOptions fho)
    {
        var headerName = app.Configuration[$"{ForwardedHeadersSection}:{HeaderNameKey}"];
        if (!string.IsNullOrWhiteSpace(headerName))
        {
            if (headerName.Length > MaxHeaderNameLength || !IsValidHeaderName(headerName))
            {
                app.Logger.LogWarning("XFF header name '{HeaderName}' is invalid, it will not be applied", headerName);
            }
            else
            {
                fho.ForwardedForHeaderName = headerName;
            }
        }
    }

    private static void ConfigureKnownProxies(WebApplication app, ForwardedHeadersOptions fho)
    {
        var knownProxies = app.Configuration.GetSection($"{ForwardedHeadersSection}:{KnownProxiesKey}").Get<string[]>();
        if (knownProxies is { Length: > 0 })
        {
            var validProxies = new List<IPAddress>();

            foreach (var ip in knownProxies)
            {
                if (IPAddress.TryParse(ip, out var ipAddress))
                {
                    validProxies.Add(ipAddress);
                }
                else
                {
                    app.Logger.LogWarning("Invalid IP address '{IpAddress}' in KnownProxies configuration.", ip);
                }
            }

            if (validProxies.Count == 0)
            {
                app.Logger.LogWarning("No valid trusted proxies are configured. ASP.NET Core's default trusted proxies will be used.");
                return;
            }

            fho.ForwardLimit = null;
            fho.KnownProxies.Clear();
            fho.KnownIPNetworks.Clear();
            foreach (var proxy in validProxies)
            {
                fho.KnownProxies.Add(proxy);
            }

            var proxyList = string.Join(", ", validProxies.Select(proxy => proxy.ToString()));
            app.Logger.LogInformation("Added known proxies ({Count}): {Proxies}", validProxies.Count, proxyList);
        }
        else
        {
            app.Logger.LogWarning("No trusted proxies are configured. Forwarded headers will be accepted only from ASP.NET Core's default trusted proxies.");
        }
    }

    private static bool IsValidHeaderName(string headerName)
    {
        if (string.IsNullOrEmpty(headerName))
        {
            return false;
        }

        // Check if header name conforms to the standard which allows:
        // - Any ASCII character from 'a' to 'z' and 'A' to 'Z'
        // - Digits from '0' to '9'
        // - Special characters: '!', '#', '$', '%', '&', ''', '*', '+', '-', '.', '^', '_', '`', '|', '~'
        return headerName.All(c =>
            c is >= 'a' and <= 'z' ||
            c is >= 'A' and <= 'Z' ||
            c is >= '0' and <= '9' ||
            c == '!' || c == '#' || c == '$' || c == '%' || c == '&' || c == '\'' ||
            c == '*' || c == '+' || c == '-' || c == '.' || c == '^' || c == '_' ||
            c == '`' || c == '|' || c == '~');
    }
}
