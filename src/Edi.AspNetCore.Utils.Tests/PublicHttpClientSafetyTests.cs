using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Sockets;

namespace Edi.AspNetCore.Utils.Tests;

public class PublicHttpClientSafetyTests
{
    [Theory]
    [InlineData("http://8.8.8.8/path")]
    [InlineData("https://[2001:4860:4860::8888]/path")]
    public async Task IsPublicHttpUrlAsync_WithPublicLiteral_ReturnsTrue(string url)
    {
        var resolver = new StubAddressResolver();
        var validator = new PublicHttpUrlValidator(resolver);

        var result = await validator.IsPublicHttpUrlAsync(new Uri(url), CancellationToken.None);

        Assert.True(result);
        Assert.Equal(0, resolver.LookupCount);
    }

    [Theory]
    [InlineData("http://127.0.0.1/path")]
    [InlineData("http://192.168.1.1/path")]
    [InlineData("https://[fc00::1]/path")]
    public async Task IsPublicHttpUrlAsync_WithNonPublicLiteral_ReturnsFalse(string url)
    {
        var resolver = new StubAddressResolver();
        var validator = new PublicHttpUrlValidator(resolver);

        var result = await validator.IsPublicHttpUrlAsync(new Uri(url), CancellationToken.None);

        Assert.False(result);
        Assert.Equal(0, resolver.LookupCount);
    }

    [Fact]
    public async Task IsPublicHttpUrlAsync_WithPublicDnsResults_ReturnsTrue()
    {
        var validator = new PublicHttpUrlValidator(new StubAddressResolver(
            IPAddress.Parse("8.8.8.8"),
            IPAddress.Parse("2001:4860:4860::8888")));

        var result = await validator.IsPublicHttpUrlAsync(
            new Uri("https://example.test/path"),
            CancellationToken.None);

        Assert.True(result);
    }

    [Fact]
    public async Task IsPublicHttpUrlAsync_WithMixedDnsResults_ReturnsFalse()
    {
        var validator = new PublicHttpUrlValidator(new StubAddressResolver(
            IPAddress.Parse("8.8.8.8"),
            IPAddress.Parse("10.0.0.1")));

        var result = await validator.IsPublicHttpUrlAsync(
            new Uri("https://example.test/path"),
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task IsPublicHttpUrlAsync_WithNoDnsResults_ReturnsFalse()
    {
        var validator = new PublicHttpUrlValidator(new StubAddressResolver());

        var result = await validator.IsPublicHttpUrlAsync(
            new Uri("https://example.test/path"),
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task IsPublicHttpUrlAsync_WithUnsupportedScheme_ReturnsFalseWithoutDnsLookup()
    {
        var resolver = new StubAddressResolver(IPAddress.Parse("8.8.8.8"));
        var validator = new PublicHttpUrlValidator(resolver);

        var result = await validator.IsPublicHttpUrlAsync(
            new Uri("ftp://example.test/path"),
            CancellationToken.None);

        Assert.False(result);
        Assert.Equal(0, resolver.LookupCount);
    }

    [Fact]
    public async Task IsPublicHttpUrlAsync_WhenDnsFails_ReturnsFalse()
    {
        var validator = new PublicHttpUrlValidator(new ThrowingAddressResolver(new SocketException()));

        var result = await validator.IsPublicHttpUrlAsync(
            new Uri("https://example.test/path"),
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task IsPublicHttpUrlAsync_WhenCanceled_PropagatesCancellation()
    {
        var validator = new PublicHttpUrlValidator(new ThrowingAddressResolver(new OperationCanceledException()));

        await Assert.ThrowsAsync<OperationCanceledException>(() => validator.IsPublicHttpUrlAsync(
            new Uri("https://example.test/path"),
            CancellationToken.None));
    }

    [Fact]
    public void Create_DisablesRedirectsCookiesAndProxyUse()
    {
        var factory = new PublicHttpMessageHandlerFactory(new StubAddressResolver());

        using var handler = factory.Create();

        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
        Assert.False(handler.UseProxy);
        Assert.NotNull(handler.ConnectCallback);
    }

    [Fact]
    public async Task Handler_WhenHostResolvesToPrivateAddress_RejectsBeforeConnecting()
    {
        var factory = new PublicHttpMessageHandlerFactory(new StubAddressResolver(IPAddress.Loopback));
        using var client = new HttpClient(factory.Create());

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(
            "http://example.test/",
            CancellationToken.None));
    }

    [Fact]
    public void AddPublicHttpClientSafety_RegistersServices()
    {
        var services = new ServiceCollection();
        services.AddPublicHttpClientSafety();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<DnsHostAddressResolver>(provider.GetRequiredService<IHostAddressResolver>());
        Assert.IsType<PublicHttpUrlValidator>(provider.GetRequiredService<IPublicHttpUrlValidator>());
        Assert.NotNull(provider.GetRequiredService<PublicHttpMessageHandlerFactory>());
    }

    private sealed class StubAddressResolver(params IPAddress[] addresses) : IHostAddressResolver
    {
        public int LookupCount { get; private set; }

        public Task<IPAddress[]> GetHostAddressesAsync(string host, CancellationToken cancellationToken = default)
        {
            LookupCount++;
            return Task.FromResult(addresses);
        }
    }

    private sealed class ThrowingAddressResolver(Exception exception) : IHostAddressResolver
    {
        public Task<IPAddress[]> GetHostAddressesAsync(string host, CancellationToken cancellationToken = default) =>
            Task.FromException<IPAddress[]>(exception);
    }
}
