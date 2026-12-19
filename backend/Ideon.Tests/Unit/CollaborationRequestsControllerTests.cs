using System.Security.Claims;
using Ideon.API.Controllers;
using Ideon.API.DTOs.CollaborationRequests;
using Ideon.API.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ideon.Tests.Unit;

public class CollaborationRequestsControllerTests
{   
    // Tests for the CollaborationRequestsController
    //this class contains unit tests for the CollaborationRequestsController, which handles collaboration requests in the Ideon application. The tests cover various scenarios, including successful operations and error handling.
    [Fact]
    public async Task Create_ReturnsUnauthorized_WhenNameIdentifierIsMissing()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), userId: null);

        var result = await controller.Create(42);

        Assert.IsType<UnauthorizedResult>(result);
    }

    // Test for invalid NameIdentifier format
    [Fact]
    public async Task Create_ReturnsUnauthorized_WhenNameIdentifierIsInvalid()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), "invalid");

        var result = await controller.Create(42);

        Assert.IsType<UnauthorizedResult>(result);
    }
    // Test for successful creation of a collaboration request
    [Fact]
    public async Task Create_ReturnsCreated_WhenServiceCreatesRequest()
    {
        var service = new FakeCollaborationRequestService
        {
            CreateResult = (RequestResponse(), null)
        };
        var controller = CreateController(service);

        var result = await controller.Create(12);

        var created = Assert.IsType<CreatedResult>(result);
        Assert.Equal("/api/collaboration-requests/mine", created.Location);
        Assert.Same(service.CreateResult.Request, created.Value);
        Assert.Equal(12, service.LastIdeaId);
        Assert.Equal(7, service.LastUserId);
    }
    // Test for mapping service errors to HTTP results
    [Theory]
    [InlineData("idea_not_found", "not_found")]
    [InlineData("not_looking_for_builder", "bad_request")]
    [InlineData("own_idea", "bad_request")]
    [InlineData("already_requested", "conflict")]
    [InlineData("unexpected_code", "server_error")]
    public async Task Create_MapsServiceErrorsToHttpResults(
        string errorCode,
        string expectedResult)
    {
        var service = new FakeCollaborationRequestService
        {
            CreateResult = (null, errorCode)
        };
        var controller = CreateController(service);

        var result = await controller.Create(12);

        AssertMappedError(result, expectedResult);
    }
    // Test for retrieving collaboration requests for the current user
    [Fact]
    public async Task GetMine_ReturnsRequestsForCurrentUser()
    {
        var requests = new[] { RequestResponse() };
        var service = new FakeCollaborationRequestService { MineResult = requests };
        var controller = CreateController(service);

        var result = await controller.GetMine();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(requests, ok.Value);
        Assert.Equal(7, service.LastUserId);
    }
    // Test for unauthorized access when NameIdentifier is missing
    [Fact]
    public async Task GetMine_ReturnsUnauthorized_WhenNameIdentifierIsInvalid()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), "not-a-number");

        var result = await controller.GetMine();

        Assert.IsType<UnauthorizedResult>(result);
    }
    // Test for retrieving incoming collaboration requests for the current author
    [Fact]
    public async Task GetIncoming_ReturnsRequestsForCurrentAuthor()
    {
        var requests = new[] { RequestResponse() };
        var service = new FakeCollaborationRequestService { IncomingResult = requests };
        var controller = CreateController(service);

        var result = await controller.GetIncoming();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(requests, ok.Value);
        Assert.Equal(7, service.LastUserId);
    }

    // Test for unauthorized access when NameIdentifier is missing
    [Fact]
    public async Task GetIncoming_ReturnsUnauthorized_WhenNameIdentifierIsMissing()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), userId: null);

        var result = await controller.GetIncoming();

        Assert.IsType<UnauthorizedResult>(result);
    }
    // Test for unauthorized access when NameIdentifier is invalid
    [Fact]
    public async Task UpdateStatus_ReturnsOk_WhenServiceUpdatesRequest()
    {
        var response = RequestResponse();
        var service = new FakeCollaborationRequestService
        {
            UpdateStatusResult = (response, null)
        };
        var controller = CreateController(service);

        var result = await controller.UpdateStatus(
            15,
            new UpdateCollaborationRequestStatusDto { Status = "Accepted" });

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(response, ok.Value);
        Assert.Equal(15, service.LastRequestId);
        Assert.Equal(7, service.LastUserId);
        Assert.Equal("Accepted", service.LastStatus);
    }
    // Test for mapping service errors to HTTP results when updating status
    [Theory]
    [InlineData("request_not_found", "not_found")]
    [InlineData("forbidden", "forbidden")]
    [InlineData("already_processed", "conflict")]
    [InlineData("invalid_status", "bad_request")]
    [InlineData("unexpected_code", "server_error")]
    public async Task UpdateStatus_MapsServiceErrorsToHttpResults(
        string errorCode,
        string expectedResult)
    {
        var service = new FakeCollaborationRequestService
        {
            UpdateStatusResult = (null, errorCode)
        };
        var controller = CreateController(service);

        var result = await controller.UpdateStatus(
            15,
            new UpdateCollaborationRequestStatusDto { Status = "Accepted" });

        AssertMappedError(result, expectedResult);
    }
    // Test for unauthorized access when NameIdentifier is invalid
    [Fact]
    public async Task UpdateStatus_ReturnsUnauthorized_WhenNameIdentifierIsInvalid()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), "invalid");

        var result = await controller.UpdateStatus(
            15,
            new UpdateCollaborationRequestStatusDto { Status = "Accepted" });

        Assert.IsType<UnauthorizedResult>(result);
    }
    // Test for retrieving messages for the current participant
    [Fact]
    public async Task GetMessages_ReturnsMessagesForCurrentParticipant()
    {
        var messages = new[] { MessageResponse() };
        var service = new FakeCollaborationRequestService
        {
            GetMessagesResult = (messages, null)
        };
        var controller = CreateController(service);

        var result = await controller.GetMessages(15);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(messages, ok.Value);
        Assert.Equal(15, service.LastRequestId);
        Assert.Equal(7, service.LastUserId);
    }
    // Test for mapping service errors to HTTP results when retrieving messages
    [Theory]
    [InlineData("request_not_found", "not_found")]
    [InlineData("forbidden", "forbidden")]
    [InlineData("unexpected_code", "server_error")]
    public async Task GetMessages_MapsServiceErrorsToHttpResults(
        string errorCode,
        string expectedResult)
    {
        var service = new FakeCollaborationRequestService
        {
            GetMessagesResult = (null, errorCode)
        };
        var controller = CreateController(service);

        var result = await controller.GetMessages(15);

        AssertMappedError(result, expectedResult);
    }

    [Fact]
    public async Task GetMessages_ReturnsUnauthorized_WhenNameIdentifierIsInvalid()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), "invalid");

        var result = await controller.GetMessages(15);

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public async Task SendMessage_ReturnsCreated_WhenServiceSendsMessage()
    {
        var response = MessageResponse();
        var service = new FakeCollaborationRequestService
        {
            SendMessageResult = (response, null)
        };
        var controller = CreateController(service);

        var result = await controller.SendMessage(
            15,
            new CreateCollaborationMessageDto { Content = "Hello" });

        var created = Assert.IsType<CreatedResult>(result);
        Assert.Equal("/api/collaboration-requests/15/messages", created.Location);
        Assert.Same(response, created.Value);
        Assert.Equal(15, service.LastRequestId);
        Assert.Equal(7, service.LastUserId);
        Assert.Equal("Hello", service.LastContent);
    }
    // Test for mapping service errors to HTTP results when sending a message
    [Theory]
    [InlineData("empty_message", "bad_request")]
    [InlineData("request_not_found", "not_found")]
    [InlineData("forbidden", "forbidden")]
    [InlineData("not_accepted", "bad_request")]
    [InlineData("unexpected_code", "server_error")]
    public async Task SendMessage_MapsServiceErrorsToHttpResults(
        string errorCode,
        string expectedResult)
    {
        var service = new FakeCollaborationRequestService
        {
            SendMessageResult = (null, errorCode)
        };
        var controller = CreateController(service);

        var result = await controller.SendMessage(
            15,
            new CreateCollaborationMessageDto { Content = "Hello" });

        AssertMappedError(result, expectedResult);
    }
    // Test for unauthorized access when NameIdentifier is invalid
    [Fact]
    public async Task SendMessage_ReturnsUnauthorized_WhenNameIdentifierIsInvalid()
    {
        var controller = CreateController(new FakeCollaborationRequestService(), "invalid");

        var result = await controller.SendMessage(
            15,
            new CreateCollaborationMessageDto { Content = "Hello" });

        Assert.IsType<UnauthorizedResult>(result);
    }

    private static CollaborationRequestsController CreateController(
        FakeCollaborationRequestService service,
        string? userId = "7")
    {
        var claims = userId is null
            ? Array.Empty<Claim>()
            : new[] { new Claim(ClaimTypes.NameIdentifier, userId) };
        var controller = new CollaborationRequestsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(claims, "Test"))
                }
            }
        };

        return controller;
    }

    private static CollaborationRequestResponseDto RequestResponse()
    {
        return new CollaborationRequestResponseDto
        {
            Id = 15,
            IdeaId = 12,
            IdeaTitle = "Idea",
            UserId = 7,
            Username = "applicant",
            Status = "Pending"
        };
    }

    private static CollaborationMessageResponseDto MessageResponse()
    {
        return new CollaborationMessageResponseDto
        {
            Id = 20,
            CollaborationRequestId = 15,
            SenderId = 7,
            SenderUsername = "applicant",
            Content = "Hello"
        };
    }

    private static void AssertMappedError(IActionResult result, string expectedResult)
    {
        switch (expectedResult)
        {
            case "not_found":
                Assert.IsType<NotFoundObjectResult>(result);
                break;
            case "bad_request":
                Assert.IsType<BadRequestObjectResult>(result);
                break;
            case "conflict":
                Assert.IsType<ConflictObjectResult>(result);
                break;
            case "forbidden":
                Assert.IsType<ForbidResult>(result);
                break;
            case "server_error":
                Assert.Equal(500, Assert.IsType<ObjectResult>(result).StatusCode);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(expectedResult));
        }
    }

    private sealed class FakeCollaborationRequestService : ICollaborationRequestService
    {
        public (CollaborationRequestResponseDto? Request, string? ErrorCode) CreateResult { get; set; }
            = (null, "unexpected_code");

        public IEnumerable<CollaborationRequestResponseDto> MineResult { get; set; }
            = Array.Empty<CollaborationRequestResponseDto>();

        public IEnumerable<CollaborationRequestResponseDto> IncomingResult { get; set; }
            = Array.Empty<CollaborationRequestResponseDto>();

        public (CollaborationRequestResponseDto? Request, string? ErrorCode) UpdateStatusResult { get; set; }
            = (null, "unexpected_code");

        public (
            IEnumerable<CollaborationMessageResponseDto>? Messages,
            string? ErrorCode) GetMessagesResult { get; set; }
            = (null, "unexpected_code");

        public (CollaborationMessageResponseDto? Message, string? ErrorCode) SendMessageResult { get; set; }
            = (null, "unexpected_code");

        public int? LastIdeaId { get; private set; }
        public int? LastRequestId { get; private set; }
        public int? LastUserId { get; private set; }
        public string? LastStatus { get; private set; }
        public string? LastContent { get; private set; }

        public Task<(CollaborationRequestResponseDto? Request, string? ErrorCode)> CreateAsync(
            int ideaId,
            int userId)
        {
            LastIdeaId = ideaId;
            LastUserId = userId;
            return Task.FromResult(CreateResult);
        }

        public Task<IEnumerable<CollaborationRequestResponseDto>> GetMineAsync(int userId)
        {
            LastUserId = userId;
            return Task.FromResult(MineResult);
        }

        public Task<IEnumerable<CollaborationRequestResponseDto>> GetIncomingAsync(int authorId)
        {
            LastUserId = authorId;
            return Task.FromResult(IncomingResult);
        }

        public Task<(
            CollaborationRequestResponseDto? Request,
            string? ErrorCode)> UpdateStatusAsync(
            int requestId,
            int authorId,
            string status)
        {
            LastRequestId = requestId;
            LastUserId = authorId;
            LastStatus = status;
            return Task.FromResult(UpdateStatusResult);
        }

        public Task<(
            IEnumerable<CollaborationMessageResponseDto>? Messages,
            string? ErrorCode)> GetMessagesAsync(int requestId, int userId)
        {
            LastRequestId = requestId;
            LastUserId = userId;
            return Task.FromResult(GetMessagesResult);
        }

        public Task<(
            CollaborationMessageResponseDto? Message,
            string? ErrorCode)> SendMessageAsync(
            int requestId,
            int senderId,
            string content)
        {
            LastRequestId = requestId;
            LastUserId = senderId;
            LastContent = content;
            return Task.FromResult(SendMessageResult);
        }
    }
}
