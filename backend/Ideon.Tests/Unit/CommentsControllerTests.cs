using System.Security.Claims;
using Ideon.API.Controllers;
using Ideon.API.DTOs.Comments;
using Ideon.API.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ideon.Tests.Unit;
//tests for the CommentsController class, which handles comment-related operations and interacts with the comment service.
public class CommentsControllerTests
{   
    //this test checks that the Create method returns an UnauthorizedResult when the user ID claim is missing or invalid. It verifies that the controller correctly handles cases where the user is not authenticated and does not allow comment creation.
    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    public async Task Create_ReturnsUnauthorized_WhenUserIdClaimIsMissingOrInvalid(
        string? userId)
    {
        var service = new CommentServiceStub();

        var result = await CreateController(service, userId).Create(
            3,
            new CreateCommentDto { Content = "Comment" });

        Assert.IsType<UnauthorizedResult>(result.Result);
        Assert.Equal(0, service.Calls);
    }

    //this test checks that the Create method returns a BadRequestObjectResult when the comment content is blank. It verifies that the controller correctly validates the input and does not allow comment creation with empty content.
    [Fact]
    public async Task Create_ReturnsBadRequest_WhenContentIsBlank()
    {
        var service = new CommentServiceStub();

        var result = await CreateController(service).Create(
            3,
            new CreateCommentDto { Content = "  " });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var body = badRequest.Value!;
        Assert.Equal(
            "Comment content cannot be empty.",
            body.GetType().GetProperty("message")?.GetValue(body));
        Assert.Equal(0, service.Calls);
    }

    //this test checks that the Create method returns a NotFoundObjectResult when the idea associated with the comment does not exist. It verifies that the controller correctly handles cases where the requested idea ID is not found and does not allow comment creation.
    [Fact]
    public async Task Create_ReturnsNotFound_WhenIdeaDoesNotExist()
    {
        var service = new CommentServiceStub();

        var result = await CreateController(service).Create(
            3,
            new CreateCommentDto { Content = "Comment" });

        Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(1, service.Calls);
    }
    //this test checks that the Create method returns a BadRequestObjectResult when the comment service throws an exception. It verifies that the controller correctly handles cases where the comment creation fails due to an invalid comment and returns the appropriate error message.
    [Fact]
    public async Task Create_ReturnsBadRequest_WhenServiceRejectsComment()
    {
        var service = new CommentServiceStub
        {
            Exception = new ArgumentException("Comment is invalid.")
        };

        var result = await CreateController(service).Create(
            3,
            new CreateCommentDto { Content = "Comment" });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var body = badRequest.Value!;
        Assert.Equal(
            "Comment is invalid.",
            body.GetType().GetProperty("message")?.GetValue(body));
    }
    //this test checks that the Create method returns a ConflictObjectResult when the comment service throws an InvalidOperationException. It verifies that the controller correctly handles cases where the comment creation fails due to a conflict and returns the appropriate error message.
    [Fact]
    public async Task Create_ReturnsCreated_WhenCommentIsSaved()
    {
        var comment = new CommentResponseDto { Id = 8, IdeaId = 3, AuthorId = 7 };
        var service = new CommentServiceStub { Result = comment };
        var dto = new CreateCommentDto { Content = "Comment" };

        var result = await CreateController(service).Create(3, dto);

        var created = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal("/api/ideas/3/comments", created.Location);
        Assert.Same(comment, created.Value);
        Assert.Equal((3, 7), (service.IdeaId, service.UserId));
        Assert.Same(dto, service.CreateDto);
    }
    //this method creates an instance of the CommentsController with a stubbed comment service and an optional user ID claim. It allows you to test the controller's behavior in different scenarios, such as authenticated or unauthenticated users.
    private static CommentsController CreateController(
        CommentServiceStub service,
        string? userId = "7")
    {
        var claims = userId is null
            ? Array.Empty<Claim>()
            : new[] { new Claim(ClaimTypes.NameIdentifier, userId) };
        return new CommentsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                }
            }
        };
    }
    //this is a stub implementation of the ICommentService interface used for testing purposes. It allows you to control the behavior of the service methods and verify that the controller interacts with the service correctly.
    private sealed class CommentServiceStub : ICommentService
    {
        public CommentResponseDto? Result { get; init; }
        public Exception? Exception { get; init; }
        public int Calls { get; private set; }
        public int IdeaId { get; private set; }
        public int UserId { get; private set; }
        public CreateCommentDto? CreateDto { get; private set; }
        //this method simulates the behavior of the GetByIdeaIdAsync method in the ICommentService interface. It returns an empty list of comments for testing purposes, allowing you to verify that the controller correctly handles cases where there are no comments associated with a specific idea.
        public Task<IEnumerable<CommentResponseDto>> GetByIdeaIdAsync(int ideaId)
        {
            return Task.FromResult<IEnumerable<CommentResponseDto>>(
                Array.Empty<CommentResponseDto>());
        }
        //this method simulates the behavior of the CreateAsync method in the ICommentService interface. It allows you to control the behavior of the comment creation process, including throwing exceptions or returning a specific result, for testing purposes.
        public Task<CommentResponseDto?> CreateAsync(
            int ideaId,
            int userId,
            CreateCommentDto dto)
        {
            Calls++;
            IdeaId = ideaId;
            UserId = userId;
            CreateDto = dto;

            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.FromResult(Result);
        }
    }
}
