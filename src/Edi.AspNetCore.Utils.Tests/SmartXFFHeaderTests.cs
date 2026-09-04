using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace Edi.AspNetCore.Utils.Tests;

public class SmartXFFHeaderTests
{
    [Fact]
    public void UseSmartXFFHeader_WithConfiguredKnownProxy_DoesNotThrow()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string>
        {
            ["ForwardedHeaders:KnownProxies:0"] = "172.23.0.1"
        });

        using var app = builder.Build();

        var exception = Record.Exception(() => app.UseSmartXFFHeader());

        Assert.Null(exception);
    }
}
