
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Ideon.Tests.Factories;
//this class is a custom implementation of WebApplicationFactory<Program> that is used to create an in-memory test server for integration tests. It overrides the ConfigureWebHost method to set up the test environment, including configuring the application settings and connection string for the test database. The factory ensures that the same instance of the test server is used for all tests in the test suite.
public class IdeonWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("IDEON_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "IDEON_TEST_CONNECTION must point to a dedicated test database."
            );
        }

        builder.UseEnvironment("Testing");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("IDEON_TEST_CONNECTION");

        var testSettings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] =
                "Ideon-Test-Only-Key-At-Least-32-Characters",
            ["Jwt:Issuer"] = "Ideon.Tests",
            ["Jwt:Audience"] = "Ideon.Tests",
            ["ConnectionStrings:DefaultConnection"] = connectionString
        };

        builder.ConfigureHostConfiguration(configuration =>
            configuration.AddInMemoryCollection(testSettings));

        return base.CreateHost(builder);
    }
}
