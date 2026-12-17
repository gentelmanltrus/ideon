using System.Security.Claims;
using Ideon.API.Controllers;
using Ideon.API.Data;
using Ideon.API.DTOs.Users;
using Ideon.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ideon.Tests.Unit;
/// Unit tests for the UsersController class, which handles HTTP requests related to user profiles.
public class UserControllerTests
{
    /// Test that GetUserProfile returns the expected user profile when the user exists. It verifies that the controller correctly retrieves the user from the database and returns the profile with the expected details.
    [Fact]
    public async Task GetUserProfile_ReturnsProfile_WhenUserExists()
    {
        await using var context = CreateContext();
        context.Users.Add(new User { Username = "Alice", Bio = "Builder" });
        await context.SaveChangesAsync();
        var controller = new UsersController(context);

        var result = await controller.GetUserProfile("alice");

        var profile = Assert.IsType<UserProfileDto>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal("Alice", profile.Username);
        Assert.Equal("Builder", profile.Bio);
        Assert.Empty(profile.Ideas);
    }
    //test that GetUserProfile uses the default bio when the user's bio is blank. It verifies that the controller correctly handles cases where the user's bio is empty or whitespace and returns a default message in the profile.
    [Fact]
    public async Task GetUserProfile_UsesDefaultBio_WhenBioIsBlank()
    {
        await using var context = CreateContext();
        context.Users.Add(new User { Username = "Alice", Bio = " " });
        await context.SaveChangesAsync();
        var controller = new UsersController(context);

        var result = await controller.GetUserProfile("Alice");

        var profile = Assert.IsType<UserProfileDto>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal("Passionate builder and innovator in the Ideon community.", profile.Bio);
    }

    /// Test that GetUserProfile returns a NotFoundObjectResult when the user does not exist. It verifies that the controller correctly handles cases where the requested username is not found in the database and returns an appropriate error response.
	[Fact]
    public async Task GetUserProfile_ReturnsNotFound_WhenUserDoesNotExist()
    {
        await using var context = CreateContext();
        var controller = new UsersController(context);

        var result = await controller.GetUserProfile("missing");

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    /// Test that UpdateMyProfile returns an UnauthorizedObjectResult when the user ID claim is invalid. It verifies that the controller correctly handles cases where the authenticated user's ID cannot be parsed and returns an appropriate error response.
	[Fact]
    public async Task UpdateMyProfile_ReturnsUnauthorized_WhenUserIdClaimIsInvalid()
    {
        await using var context = CreateContext();
        var controller = CreateController(context, "not-an-id");

        var result = await controller.UpdateMyProfile(new UpdateUserProfileDto
        {
            Username = "Alice",
            Bio = "Bio"
        });

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }
    /// Test that UpdateMyProfile returns a NotFoundObjectResult when the claimed user does not exist. It verifies that the controller correctly handles cases where the authenticated user's ID does not correspond to any user in the database and returns an appropriate error response.
	[Fact]
    public async Task UpdateMyProfile_ReturnsNotFound_WhenClaimedUserDoesNotExist()
    {
        await using var context = CreateContext();
        var controller = CreateController(context, "42");

        var result = await controller.UpdateMyProfile(new UpdateUserProfileDto
        {
            Username = "Alice",
            Bio = "Bio"
        });

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateMyProfile_TrimsAndSavesProfile_WhenUsernameIsAvailable()
    {
        await using var context = CreateContext();
        var user = new User { Id = 7, Username = "OldName", Bio = "Old bio" };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        var controller = CreateController(context, "7");

        var result = await controller.UpdateMyProfile(new UpdateUserProfileDto
        {
            Username = "  NewName  ",
            Bio = "  Updated bio  "
        });

        var profile = Assert.IsType<UserProfileDto>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal("NewName", profile.Username);
        Assert.Equal("Updated bio", profile.Bio);
        Assert.Equal("NewName", user.Username);
        Assert.Equal("Updated bio", user.Bio);
    }

    [Fact]
    public async Task UpdateMyProfile_ReturnsConflict_WhenUsernameIsTakenByAnotherUser()
    {
        await using var context = CreateContext();
        context.Users.AddRange(
            new User { Id = 1, Username = "Alice" },
            new User { Id = 2, Username = "Bob" });
        await context.SaveChangesAsync();
        var controller = CreateController(context, "1");

        var result = await controller.UpdateMyProfile(new UpdateUserProfileDto
        {
            Username = " bob ",
            Bio = "New bio"
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal("Alice", (await context.Users.FindAsync(1))!.Username);
    }
    // Test that UpdateMyProfile requires the Authorize attribute. It verifies that the method is decorated with the Authorize attribute, ensuring that only authenticated users can access this endpoint.
    [Fact]
    public void UpdateMyProfile_RequiresAuthorization()
    {
        var method = typeof(UsersController).GetMethod(nameof(UsersController.UpdateMyProfile));

        Assert.NotNull(method);
        Assert.NotNull(Attribute.GetCustomAttribute(method!, typeof(AuthorizeAttribute)));
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
    // This method creates an instance of the UsersController with a mocked authenticated user. It sets up the controller's HttpContext with a ClaimsPrincipal containing the specified user ID, allowing for testing of controller actions that require authentication.
    private static UsersController CreateController(AppDbContext context, string userId)
    {
        var controller = new UsersController(context);
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId)
        }, "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };
        return controller;
    }
}
