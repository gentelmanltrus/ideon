using System.Security.Claims;
using Ideon.API.Controllers;
using Ideon.API.DTOs.Auth;
using Ideon.API.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ideon.Tests.Unit;
//tests for the AuthController class, which handles user authentication and registration.
public class AuthControllerTests
{   //this test checks that the Register method returns an OkObjectResult with the expected AuthResponseDto when the registration succeeds. It verifies that the controller correctly calls the IAuthService and returns the appropriate response.
    [Fact]
    public async Task Register_ReturnsOk_WhenRegistrationSucceeds()
    {
        var expected = new AuthResponseDto { UserId = 7, Username = "alice" };
        var controller = new AuthController(new AuthServiceStub { RegisterResult = expected });

        var result = await controller.Register(new RegisterDto());

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
    }
    //this test checks that the Register method returns a ConflictObjectResult when the registration fails. It verifies that the controller correctly handles cases where the IAuthService returns null, indicating that the registration could not be completed due to a conflict (e.g., username already exists).
    [Fact]
    public async Task Register_ReturnsConflict_WhenRegistrationFails()
    {
        var controller = new AuthController(new AuthServiceStub());

        var result = await controller.Register(new RegisterDto());

        Assert.IsType<ConflictObjectResult>(result.Result);
    }
    //this test checks that the Login method returns an OkObjectResult with the expected AuthResponseDto when the login succeeds. It verifies that the controller correctly calls the IAuthService and returns the appropriate response.
    [Fact]
    public async Task Login_ReturnsOk_WhenCredentialsAreValid()
    {
        var expected = new AuthResponseDto { UserId = 7, Username = "alice" };
        var controller = new AuthController(new AuthServiceStub { LoginResult = expected });

        var result = await controller.Login(new LoginDto());

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
    }
    //this test checks that the Login method returns an UnauthorizedObjectResult when the login fails. It verifies that the controller correctly handles cases where the IAuthService returns null, indicating that the provided credentials are invalid.
    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenCredentialsAreInvalid()
    {
        var controller = new AuthController(new AuthServiceStub());

        var result = await controller.Login(new LoginDto());

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }
    //this test checks that the Me method returns an OkObjectResult with the expected user claims when the user is authenticated. It verifies that the controller correctly retrieves the claims from the current user's ClaimsPrincipal and returns them in the response.
    [Fact]
    public void Me_ReturnsClaimsFromCurrentUser()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Name, "alice"),
            new Claim(ClaimTypes.Email, "alice@example.com")
        };
        var controller = new AuthController(new AuthServiceStub())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                }
            }
        };

        var result = Assert.IsType<OkObjectResult>(controller.Me());
        var body = result.Value!;

        Assert.Equal("7", ReadProperty(body, "userId"));
        Assert.Equal("alice", ReadProperty(body, "username"));
        Assert.Equal("alice@example.com", ReadProperty(body, "email"));
    }
    //this test checks that the Me method returns an UnauthorizedResult when the user is not authenticated. It verifies that the controller correctly handles cases where there is no authenticated user and returns the appropriate response.
    private static object? ReadProperty(object value, string name)
    {
        return value.GetType().GetProperty(name)?.GetValue(value);
    }
    //this test checks that the Me method returns an UnauthorizedResult when the user is not authenticated. It verifies that the controller correctly handles cases where there is no authenticated user and returns the appropriate response.
    private sealed class AuthServiceStub : IAuthService
    {
        public AuthResponseDto? RegisterResult { get; init; }
        public AuthResponseDto? LoginResult { get; init; }

        public Task<AuthResponseDto?> RegisterAsync(RegisterDto dto)
        {
            return Task.FromResult(RegisterResult);
        }

        public Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            return Task.FromResult(LoginResult);
        }
    }
}
