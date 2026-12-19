using System.Reflection;
using System.Security.Claims;
using Ideon.API.Controllers;
using Ideon.API.DTOs.Ideas;
using Ideon.API.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ideon.Tests.Unit;
/// Unit tests for the IdeasController class, which handles HTTP requests related to ideas.
public class IdeasControllerTests
{
    /// The IdeaServiceProxy class is a custom implementation of DispatchProxy that allows for mocking the IIdeaService interface. It provides methods to configure return values or exceptions for specific methods, enabling controlled testing of the IdeasController without relying on a real service implementation.
    private readonly IdeaServiceProxy _ideaService =
        DispatchProxy.Create<IIdeaService, IdeaServiceProxy>() as IdeaServiceProxy
        ?? throw new InvalidOperationException("Could not create idea service proxy.");

    /// Test that GetAll returns an OkObjectResult with the expected list of ideas. It verifies that the controller correctly calls the service and returns the data in the expected format.
	[Fact]
    public async Task GetAll_ReturnsOkWithIdeas()
    {
        var ideas = new List<IdeaResponseDto>
        {
            new() { Id = 1 },
            new() { Id = 2 }
        };
        _ideaService.Returns(nameof(IIdeaService.GetAllAsync), ideas);
        var controller = new IdeasController((IIdeaService)_ideaService);

        var result = await controller.GetAll();

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.Same(ideas, response.Value);
    }
    /// Test that GetById returns an OkObjectResult with the expected idea when the idea exists. It verifies that the controller correctly retrieves the idea from the service and returns it in the response.
	[Fact]
    public async Task GetById_WhenIdeaExists_ReturnsOkWithIdea()
    {
        var idea = new IdeaResponseDto { Id = 7 };
        _ideaService.Returns(nameof(IIdeaService.GetByIdAsync), idea);
        var controller = new IdeasController((IIdeaService)_ideaService);

        var result = await controller.GetById(7);

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.Same(idea, response.Value);
    }
    /// Test that GetById returns a NotFoundResult when the idea does not exist. It verifies that the controller correctly handles the case where the service returns null for a non-existent idea.
	[Fact]
    public async Task GetById_WhenIdeaDoesNotExist_ReturnsNotFound()
    {
        _ideaService.Returns(nameof(IIdeaService.GetByIdAsync), null);
        var controller = new IdeasController((IIdeaService)_ideaService);

        var result = await controller.GetById(404);

        Assert.IsType<NotFoundResult>(result.Result);
    }
    /// Test that Create returns a BadRequestObjectResult with the expected error message when the service rejects the idea creation. It verifies that the controller correctly handles exceptions thrown by the service and returns an appropriate error response.
	[Fact]
    public async Task Create_WhenServiceRejectsIdea_ReturnsBadRequestWithMessage()
    {
        var dto = new CreateIdeaDto
        {
            Title = "Idea",
            Description = "Description",
            CategoryId = 1
        };
        _ideaService.Throws(nameof(IIdeaService.CreateAsync), new ArgumentException("Invalid category."));
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Create(dto);

        var response = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        var message = response.Value?.GetType().GetProperty("message")
            ?.GetValue(response.Value);
        Assert.Equal("Invalid category.", message);
    }
    // Test that Create returns an UnauthorizedResult when the user ID cannot be parsed from the claims. It verifies that the controller correctly handles cases where the authenticated user's ID is not available or invalid.
    [Fact]
    public async Task Create_WhenSuccessful_ReturnsCreatedAtActionWithIdea()
    {
        var dto = new CreateIdeaDto
        {
            Title = "Idea",
            Description = "Description",
            CategoryId = 1
        };
        var idea = new IdeaResponseDto { Id = 23 };
        _ideaService.Returns(nameof(IIdeaService.CreateAsync), idea);
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Create(dto);

        var response = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, response.StatusCode);
        Assert.Equal(nameof(IdeasController.GetById), response.ActionName);
        Assert.Equal(23, response.RouteValues?["id"]);
        Assert.Same(idea, response.Value);
    }
    // Test that Update returns an UnauthorizedResult when the user ID claim is invalid. It verifies that the controller correctly handles cases where the authenticated user's ID is not available or invalid.
    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    public async Task Update_WhenUserIdClaimIsInvalid_ReturnsUnauthorized(string? userId)
    {
        var controller = CreateController(userId);

        var result = await controller.Update(7, new UpdateIdeaDto());

        Assert.IsType<UnauthorizedResult>(result.Result);
    }
    // Test that Update returns a NotFoundResult when the idea does not exist. It verifies that the controller correctly handles cases where the service returns null for a non-existent idea.
    [Fact]
    public async Task Update_WhenIdeaDoesNotExist_ReturnsNotFound()
    {
        _ideaService.Returns(nameof(IIdeaService.GetByIdAsync), null);
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Update(404, new UpdateIdeaDto());

        Assert.IsType<NotFoundResult>(result.Result);
    }
    // Test that Update returns a ForbidResult when the caller is not the owner of the idea. It verifies that the controller correctly enforces ownership rules and prevents unauthorized updates.
    [Fact]
    public async Task Update_WhenCallerIsNotOwner_ReturnsForbidden()
    {
        _ideaService.Returns(
            nameof(IIdeaService.GetByIdAsync),
            new IdeaResponseDto { Id = 7, AuthorId = 13 });
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Update(7, new UpdateIdeaDto());

        Assert.IsType<ForbidResult>(result.Result);
    }
    // Test that Update returns an OkObjectResult with the updated idea when the caller is the owner. It verifies that the controller correctly updates the idea and returns the updated data in the response.
    [Fact]
    public async Task Update_WhenCallerIsOwner_ReturnsUpdatedIdea()
    {
        var updatedIdea = new IdeaResponseDto { Id = 7, AuthorId = 12 };
        _ideaService.Returns(
            nameof(IIdeaService.GetByIdAsync),
            new IdeaResponseDto { Id = 7, AuthorId = 12 });
        _ideaService.Returns(nameof(IIdeaService.UpdateAsync), updatedIdea);
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Update(7, new UpdateIdeaDto());

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(updatedIdea, response.Value);
    }
    // Test that Delete returns an UnauthorizedResult when the user ID claim is invalid. It verifies that the controller correctly handles cases where the authenticated user's ID is not available or invalid.
    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    public async Task Delete_WhenUserIdClaimIsInvalid_ReturnsUnauthorized(string? userId)
    {
        var controller = CreateController(userId);

        var result = await controller.Delete(7);

        Assert.IsType<UnauthorizedResult>(result);
    }
    // Test that Delete returns a NotFoundResult when the idea does not exist. It verifies that the controller correctly handles cases where the service returns null for a non-existent idea.
    [Fact]
    public async Task Delete_WhenIdeaDoesNotExist_ReturnsNotFound()
    {
        _ideaService.Returns(nameof(IIdeaService.GetByIdAsync), null);
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Delete(404);

        Assert.IsType<NotFoundResult>(result);
    }
    // Test that Delete returns a ForbidResult when the caller is not the owner of the idea. It verifies that the controller correctly enforces ownership rules and prevents unauthorized deletions.
    [Fact]
    public async Task Delete_WhenCallerIsNotOwner_ReturnsForbidden()
    {
        _ideaService.Returns(
            nameof(IIdeaService.GetByIdAsync),
            new IdeaResponseDto { Id = 7, AuthorId = 13 });
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Delete(7);

        Assert.IsType<ForbidResult>(result);
    }
    // Test that Delete returns a NoContentResult when the service successfully deletes the idea. It verifies that the controller correctly handles successful deletions and returns the appropriate HTTP status code.
    [Fact]
    public async Task Delete_WhenServiceDeletesIdea_ReturnsNoContent()
    {
        _ideaService.Returns(
            nameof(IIdeaService.GetByIdAsync),
            new IdeaResponseDto { Id = 7, AuthorId = 12 });
        _ideaService.Returns(nameof(IIdeaService.DeleteAsync), true);
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Delete(7);

        Assert.IsType<NoContentResult>(result);
    }
    // Test that Delete returns a NotFoundResult when the service fails to delete the idea. It verifies that the controller correctly handles cases where the service indicates that the deletion was unsuccessful.
    [Fact]
    public async Task Delete_WhenServiceReturnsFalse_ReturnsNotFound()
    {
        _ideaService.Returns(
            nameof(IIdeaService.GetByIdAsync),
            new IdeaResponseDto { Id = 7, AuthorId = 12 });
        _ideaService.Returns(nameof(IIdeaService.DeleteAsync), false);
        var controller = CreateAuthenticatedController(12);

        var result = await controller.Delete(7);

        Assert.IsType<NotFoundResult>(result);
    }

    //this method creates an instance of the IdeasController with a mocked authenticated user. It sets up the controller's HttpContext with a ClaimsPrincipal containing the specified user ID, allowing for testing of controller actions that require authentication.
    private IdeasController CreateAuthenticatedController(int userId)
    {
        return CreateController(userId.ToString());
    }

    private IdeasController CreateController(string? userId)
    {
        var controller = new IdeasController((IIdeaService)_ideaService);
        var claims = userId is null
            ? Array.Empty<Claim>()
            : new[] { new Claim(ClaimTypes.NameIdentifier, userId) };
        var identity = new ClaimsIdentity(claims, "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };

        return controller;
    }
    // The IdeaServiceProxy class is a custom implementation of DispatchProxy that allows for mocking the IIdeaService interface. It provides methods to configure return values or exceptions for specific methods, enabling controlled testing of the IdeasController without relying on a real service implementation.
    public class IdeaServiceProxy : DispatchProxy
    {
        private readonly Dictionary<string, Func<MethodInfo, object?>> _responses = new();

        public void Returns(string methodName, object? value) =>
            _responses[methodName] = method => CreateTask(method.ReturnType, value, null);

        public void Throws(string methodName, Exception exception) =>
            _responses[methodName] = method => CreateTask(method.ReturnType, null, exception);

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null || !_responses.TryGetValue(targetMethod.Name, out var response))
                throw new InvalidOperationException($"No response configured for {targetMethod?.Name}.");

            return response(targetMethod);
        }

        private static object CreateTask(Type returnType, object? value, Exception? exception)
        {
            var resultType = returnType.GetGenericArguments()[0];
            var factoryName = exception is null ? nameof(Task.FromResult) : nameof(Task.FromException);
            var factory = typeof(Task).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(method => method.Name == factoryName && method.IsGenericMethodDefinition);
            var argument = exception is null ? value : exception;
            return factory.MakeGenericMethod(resultType).Invoke(null, new[] { argument })!;
        }
    }
}
