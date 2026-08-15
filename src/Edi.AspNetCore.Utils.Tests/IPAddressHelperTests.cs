using System.Net;

namespace Edi.AspNetCore.Utils.Tests;

public class IPAddressHelperTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-address")]
    [InlineData("256.256.256.256")]
    public void IsPublicIPAddress_WithInvalidString_ReturnsFalse(string ipAddress)
    {
        Assert.False(IPAddressHelper.IsPublicIPAddress(ipAddress));
    }

    [Theory]
    [InlineData("1.1.1.1")]
    [InlineData("8.8.8.8")]
    [InlineData("93.184.216.34")]
    [InlineData("100.63.255.255")]
    [InlineData("100.128.0.0")]
    [InlineData("172.15.255.255")]
    [InlineData("172.32.0.0")]
    public void IsPublicIPAddress_WithOrdinaryPublicIPv4_ReturnsTrue(string ipAddress)
    {
        Assert.True(IPAddressHelper.IsPublicIPAddress(ipAddress));
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("10.0.0.1")]
    [InlineData("100.64.0.0")]
    [InlineData("100.127.255.255")]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.169.254")]
    [InlineData("172.16.0.0")]
    [InlineData("172.31.255.255")]
    [InlineData("192.0.0.9")]
    [InlineData("192.0.2.1")]
    [InlineData("192.31.196.1")]
    [InlineData("192.52.193.1")]
    [InlineData("192.88.99.1")]
    [InlineData("192.168.1.1")]
    [InlineData("192.175.48.1")]
    [InlineData("198.18.0.1")]
    [InlineData("198.51.100.1")]
    [InlineData("203.0.113.1")]
    [InlineData("224.0.0.1")]
    [InlineData("239.255.255.255")]
    [InlineData("240.0.0.1")]
    [InlineData("255.255.255.255")]
    public void IsPublicIPAddress_WithNonPublicIPv4_ReturnsFalse(string ipAddress)
    {
        Assert.False(IPAddressHelper.IsPublicIPAddress(ipAddress));
    }

    [Theory]
    [InlineData("2001:4860:4860::8888")]
    [InlineData("2404:6800:4001::200e")]
    [InlineData("2606:4700:4700::1111")]
    [InlineData("2a00:1450:4001::200e")]
    public void IsPublicIPAddress_WithOrdinaryPublicIPv6_ReturnsTrue(string ipAddress)
    {
        Assert.True(IPAddressHelper.IsPublicIPAddress(ipAddress));
    }

    [Theory]
    [InlineData("::")]
    [InlineData("::1")]
    [InlineData("64:ff9b::808:808")]
    [InlineData("64:ff9b:1::1")]
    [InlineData("100::1")]
    [InlineData("100:0:0:1::1")]
    [InlineData("2001::1")]
    [InlineData("2001:2::1")]
    [InlineData("2001:20::1")]
    [InlineData("2001:db8::1")]
    [InlineData("2002::1")]
    [InlineData("2620:4f:8000::1")]
    [InlineData("3fff::1")]
    [InlineData("5f00::1")]
    [InlineData("fc00::1")]
    [InlineData("fd00::1")]
    [InlineData("fe80::1")]
    [InlineData("fec0::1")]
    [InlineData("ff00::1")]
    public void IsPublicIPAddress_WithNonPublicIPv6_ReturnsFalse(string ipAddress)
    {
        Assert.False(IPAddressHelper.IsPublicIPAddress(ipAddress));
    }

    [Fact]
    public void IsPublicIPAddress_WithPublicIPv4MappedAddress_ReturnsTrue()
    {
        Assert.True(IPAddressHelper.IsPublicIPAddress(IPAddress.Parse("::ffff:8.8.8.8")));
    }

    [Fact]
    public void IsPublicIPAddress_WithPrivateIPv4MappedAddress_ReturnsFalse()
    {
        Assert.False(IPAddressHelper.IsPublicIPAddress(IPAddress.Parse("::ffff:127.0.0.1")));
    }

    [Fact]
    public void IsPublicIPAddress_WithNullAddress_ReturnsFalse()
    {
        Assert.False(IPAddressHelper.IsPublicIPAddress((IPAddress)null!));
    }
}
