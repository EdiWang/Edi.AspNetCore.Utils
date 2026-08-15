using Microsoft.AspNetCore.Http;
using System.Net;

namespace Edi.AspNetCore.Utils.Tests;

public class ClientIPHelperTests
{
    [Fact]
    public void GetClientIP_WithNullContext_ReturnsNull()
    {
        var result = ClientIPHelper.GetClientIP(null!);

        Assert.Null(result);
    }

    [Fact]
    public void GetClientIP_WithMissingRemoteAddress_ReturnsNull()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = null;

        var result = ClientIPHelper.GetClientIP(context);

        Assert.Null(result);
    }

    [Fact]
    public void GetClientIP_ReturnsProcessedRemoteAddress()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

        var result = ClientIPHelper.GetClientIP(context);

        Assert.Equal("203.0.113.10", result);
    }

    [Fact]
    public void GetClientIP_IgnoresUnprocessedForwardingHeaders()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.10");
        context.Request.Headers["X-Forwarded-For"] = "8.8.8.8";
        context.Request.Headers["CF-Connecting-IP"] = "1.1.1.1";

        var result = ClientIPHelper.GetClientIP(context);

        Assert.Equal("192.168.1.10", result);
    }

    [Fact]
    public void GetClientIP_ReturnsPrivateRemoteAddress()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.15");

        var result = ClientIPHelper.GetClientIP(context);

        Assert.Equal("10.0.0.15", result);
    }

    [Fact]
    public void GetClientIP_NormalizesIPv4MappedIPv6Address()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:203.0.113.10");

        var result = ClientIPHelper.GetClientIP(context);

        Assert.Equal("203.0.113.10", result);
    }
}
