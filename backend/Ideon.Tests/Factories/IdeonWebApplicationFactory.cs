using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
//this file contains a custom implementation of WebApplicationFactory<Program> for integration testing. It configures the test server with in-memory settings for JWT authentication and sets the environment to "Testing". This allows the tests to run with specific configurations without affecting the production environment
namespace Ideon.Tests.Factories;
//this class is a custom implementation of WebApplicationFactory<Program> that configures the test server for integration tests. It overrides the ConfigureWebHost method to set up an in-memory configuration for JWT settings and specifies the environment as "Testing". This allows the tests to run with specific settings without affecting the production configuration
public class IdeonWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            var testSettings = new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "Ideon-Test-Only-Key-At-Least-32-Characters",
                ["Jwt:Issuer"] = "Ideon.Tests",
                ["Jwt:Audience"] = "Ideon.Tests"
            };

            config.AddInMemoryCollection(testSettings);
        });

        builder.UseEnvironment("Testing");
    }
}
