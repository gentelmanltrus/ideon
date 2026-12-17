using Ideon.API.Data;
using Ideon.API.DTOs.Auth;
using Ideon.API.Models;
using Ideon.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Ideon.Tests.Unit;
/// Unit tests for the AuthService class.
public class AuthServiceTests
{
    private readonly AppDbContext _context;
    private readonly AuthService _service;
    /// Initializes a new instance of the AuthServiceTests class. It sets up an in-memory database and configures the AuthService with test settings for JWT authentication.
	public AuthServiceTests()
    {
        // Set up an in-memory database for testing. This allows the tests to run without affecting the actual database and ensures isolation between test cases.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new AppDbContext(options);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-signing-key-that-is-at-least-32-bytes-long",
                ["Jwt:Issuer"] = "Ideon.Tests",
                ["Jwt:Audience"] = "Ideon.Tests"
            })
            .Build();
        _service = new AuthService(_context, configuration);
    }
    /// Test that RegisterAsync successfully registers a new user with a unique username and email. It verifies that the user is added to the database and that the password is hashed.
	[Fact]
    public async Task RegisterAsync_WithNewUsername_RegistersUser()
    {
        var result = await _service.RegisterAsync(new RegisterDto { Username = "alice", Email = "alice@example.com", Password = "secret123" });

        Assert.NotNull(result);
        var addedUser = await _context.Users.SingleAsync();
        Assert.Equal("alice", addedUser.Username);
        Assert.NotEqual("secret123", addedUser.PasswordHash);
    }
    /// Test that RegisterAsync fails when trying to register a user with an existing username. It verifies that the method returns null and that no additional user is added to the database.
	[Fact]
    public async Task RegisterAsync_WithExistingUsername_FailsWithoutAddingUser()
    {
        _context.Users.Add(new User { Username = "alice", Email = "alice@example.com", PasswordHash = "existing-hash" });
        await _context.SaveChangesAsync();

        var result = await _service.RegisterAsync(new RegisterDto { Username = "alice", Email = "alice@example.com", Password = "secret123" });

        Assert.Null(result);
        Assert.Single(_context.Users);
    }
    /// Test that RegisterAsync fails when trying to register a user with an existing email. It verifies that the method returns null and that no additional user is added to the database.
	[Fact]
    public async Task LoginAsync_WithExistingUsername_Succeeds()
    {
        await _service.RegisterAsync(new RegisterDto { Username = "alice", Email = "alice@example.com", Password = "secret123" });

        var result = await _service.LoginAsync(new LoginDto { UsernameOrEmail = "alice", Password = "secret123" });

        Assert.NotNull(result);
    }
    // Test that LoginAsync fails when trying to log in with an unknown username. It verifies that the method returns null, indicating that the login attempt was unsuccessful.
    [Fact]
    public async Task LoginAsync_WithUnknownUsername_Fails()
    {
        await _service.RegisterAsync(new RegisterDto { Username = "alice", Email = "alice@example.com", Password = "secret123" });

        var result = await _service.LoginAsync(new LoginDto { UsernameOrEmail = "unknown", Password = "secret123" });

        Assert.Null(result);
    }

}
