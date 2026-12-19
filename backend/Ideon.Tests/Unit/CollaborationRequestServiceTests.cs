using Ideon.API.Data;
using Ideon.API.Exceptions;
using Ideon.API.Models;
using Ideon.API.Services;
using Microsoft.EntityFrameworkCore;

namespace Ideon.Tests.Unit;

public class CollaborationRequestServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesPendingRequest()
    {
        await using var context = CreateContext();
        var (author, applicant, idea) = await SeedIdeaAsync(context);
        var service = CreateService(context);

        var (request, errorCode) = await service.CreateAsync(idea.Id, applicant.Id);

        Assert.Null(errorCode);
        Assert.NotNull(request);
        Assert.Equal(idea.Id, request.IdeaId);
        Assert.Equal(applicant.Id, request.UserId);
        Assert.Equal("Pending", request.Status);
        Assert.Equal(idea.Title, request.IdeaTitle);
        Assert.Equal(applicant.Username, request.Username);
        Assert.Equal(author.Id, idea.AuthorId);
        Assert.Single(await context.CollaborationRequests.ToListAsync());
    }
    // Test for creating a collaboration request when the idea does not exist
    [Fact]
    public async Task CreateAsync_WhenIdeaDoesNotExist_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var (request, errorCode) = await service.CreateAsync(42, 7);

        Assert.Null(request);
        Assert.Equal("idea_not_found", errorCode);
    }
    // Test for creating a collaboration request when the idea is not seeking a builder
    [Fact]
    public async Task CreateAsync_WhenIdeaIsNotSeekingBuilder_ReturnsError()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(
            context,
            lookingForBuilder: false);
        var service = CreateService(context);

        var (request, errorCode) = await service.CreateAsync(idea.Id, applicant.Id);

        Assert.Null(request);
        Assert.Equal("not_looking_for_builder", errorCode);
        Assert.Empty(await context.CollaborationRequests.ToListAsync());
    }
    // Test for creating a collaboration request when the applicant is the author of the idea
    [Fact]
    public async Task CreateAsync_WhenApplicantIsIdeaAuthor_ReturnsError()
    {
        await using var context = CreateContext();
        var (author, _, idea) = await SeedIdeaAsync(context);
        var service = CreateService(context);

        var (request, errorCode) = await service.CreateAsync(idea.Id, author.Id);

        Assert.Null(request);
        Assert.Equal("own_idea", errorCode);
        Assert.Empty(await context.CollaborationRequests.ToListAsync());
    }
    // Test for creating a collaboration request when a request already exists for the same idea and applicant
    [Fact]
    public async Task CreateAsync_WhenRequestAlreadyExists_ReturnsError()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(context);
        var service = CreateService(context);

        var first = await service.CreateAsync(idea.Id, applicant.Id);
        var second = await service.CreateAsync(idea.Id, applicant.Id);

        Assert.NotNull(first.Request);
        Assert.Null(second.Request);
        Assert.Equal("already_requested", second.ErrorCode);
        Assert.Single(await context.CollaborationRequests.ToListAsync());
    }

    [Theory]
    [InlineData("Accepted")]
    [InlineData("Rejected")]
    public async Task UpdateStatusAsync_ProcessesPendingRequest(string status)
    {
        await using var context = CreateContext();
        var (author, applicant, idea) = await SeedIdeaAsync(context);
        var service = CreateService(context);
        var (createdRequest, createError) = await service.CreateAsync(idea.Id, applicant.Id);

        Assert.Null(createError);
        var (updatedRequest, errorCode) = await service.UpdateStatusAsync(
            createdRequest!.Id,
            author.Id,
            status);

        Assert.Null(errorCode);
        Assert.NotNull(updatedRequest);
        Assert.Equal(status, updatedRequest.Status);
        Assert.Equal(status, (await context.CollaborationRequests.SingleAsync()).Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenStatusIsInvalid_ReturnsError()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var (request, errorCode) = await service.UpdateStatusAsync(42, 7, "Pending");

        Assert.Null(request);
        Assert.Equal("invalid_status", errorCode);
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenRequestDoesNotExist_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var (request, errorCode) = await service.UpdateStatusAsync(42, 7, "Accepted");

        Assert.Null(request);
        Assert.Equal("request_not_found", errorCode);
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenCallerIsNotIdeaAuthor_ReturnsForbidden()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(context);
        var otherUser = await AddUserAsync(context, "other");
        var collaborationRequest = await AddRequestAsync(context, idea, applicant);
        var service = CreateService(context);

        var (request, errorCode) = await service.UpdateStatusAsync(
            collaborationRequest.Id,
            otherUser.Id,
            "Accepted");

        Assert.Null(request);
        Assert.Equal("forbidden", errorCode);
        Assert.Equal("Pending", collaborationRequest.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenRequestWasAlreadyProcessed_ReturnsError()
    {
        await using var context = CreateContext();
        var (author, applicant, idea) = await SeedIdeaAsync(context);
        var collaborationRequest = await AddRequestAsync(
            context,
            idea,
            applicant,
            status: "Accepted");
        var service = CreateService(context);

        var (request, errorCode) = await service.UpdateStatusAsync(
            collaborationRequest.Id,
            author.Id,
            "Rejected");

        Assert.Null(request);
        Assert.Equal("already_processed", errorCode);
        Assert.Equal("Accepted", collaborationRequest.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenRequestIsAlreadyProcessing_ThrowsConflict()
    {
        await using var context = CreateContext();
        var guard = new CollaborationRequestProcessingGuard();
        var service = new CollaborationRequestService(context, guard);
        const int requestId = 42;
        Assert.True(guard.TryEnter(requestId));

        var exception = await Assert.ThrowsAsync<CollaborationRequestConflictException>(
            () => service.UpdateStatusAsync(requestId, 7, "Accepted"));

        Assert.Equal(
            "This collaboration request is already being processed.",
            exception.Message);
        guard.Exit(requestId);
    }

    [Fact]
    public async Task GetMineAsync_ReturnsOnlyUsersRequestsNewestFirst()
    {
        await using var context = CreateContext();
        var (author, applicant, firstIdea) = await SeedIdeaAsync(context);
        var secondIdea = await AddIdeaAsync(context, author, 2, "Second idea");
        var otherUser = await AddUserAsync(context, "other");
        var now = DateTime.UtcNow;
        await AddRequestAsync(context, firstIdea, applicant, 1, createdAt: now.AddDays(-1));
        await AddRequestAsync(context, secondIdea, applicant, 2, createdAt: now);
        await AddRequestAsync(context, firstIdea, otherUser, 3, createdAt: now.AddDays(1));
        var service = CreateService(context);

        var requests = (await service.GetMineAsync(applicant.Id)).ToList();

        Assert.Equal(2, requests.Count);
        Assert.Equal(new[] { 2, 1 }, requests.Select(request => request.Id));
        Assert.All(requests, request => Assert.Equal(applicant.Id, request.UserId));
        Assert.Equal(
            new[] { "Second idea", firstIdea.Title },
            requests.Select(request => request.IdeaTitle));
    }

    [Fact]
    public async Task GetMineAsync_WhenUserHasNoRequests_ReturnsEmpty()
    {
        await using var context = CreateContext();

        Assert.Empty(await CreateService(context).GetMineAsync(7));
    }

    [Fact]
    public async Task GetIncomingAsync_ReturnsAuthorsRequestsNewestFirst()
    {
        await using var context = CreateContext();
        var (author, applicant, firstIdea) = await SeedIdeaAsync(context);
        var otherAuthor = await AddUserAsync(context, "other-author");
        var otherApplicant = await AddUserAsync(context, "other-applicant");
        var otherIdea = await AddIdeaAsync(context, otherAuthor, 2, "Other idea");
        var now = DateTime.UtcNow;
        await AddRequestAsync(context, firstIdea, applicant, 1, createdAt: now.AddDays(-1));
        await AddRequestAsync(context, firstIdea, otherApplicant, 2, createdAt: now);
        await AddRequestAsync(context, otherIdea, applicant, 3, createdAt: now.AddDays(1));
        var service = CreateService(context);

        var requests = (await service.GetIncomingAsync(author.Id)).ToList();

        Assert.Equal(2, requests.Count);
        Assert.Equal(new[] { 2, 1 }, requests.Select(request => request.Id));
        Assert.All(requests, request => Assert.Equal(firstIdea.Id, request.IdeaId));
    }

    [Fact]
    public async Task GetIncomingAsync_WhenAuthorHasNoRequests_ReturnsEmpty()
    {
        await using var context = CreateContext();
        var (author, _, _) = await SeedIdeaAsync(context);

        Assert.Empty(await CreateService(context).GetIncomingAsync(author.Id));
    }

    [Fact]
    public async Task GetAcceptedCollaboratorsAsync_ReturnsOnlyAcceptedRequestsForIdea()
    {
        await using var context = CreateContext();
        var (author, applicant, idea) = await SeedIdeaAsync(context);
        var secondIdea = await AddIdeaAsync(context, author, 2, "Second idea");
        var otherUser = await AddUserAsync(context, "other");
        await AddRequestAsync(context, idea, applicant, 1, status: "Accepted");
        await AddRequestAsync(context, idea, otherUser, 2, status: "Pending");
        await AddRequestAsync(context, secondIdea, otherUser, 3, status: "Accepted");
        var service = CreateService(context);

        var collaborators = (await service.GetAcceptedCollaboratorsAsync(idea.Id)).ToList();

        var collaborator = Assert.Single(collaborators);
        Assert.Equal(applicant.Id, collaborator.UserId);
        Assert.Equal("Accepted", collaborator.Status);
    }

    [Fact]
    public async Task GetAcceptedCollaboratorsAsync_WhenNoneExist_ReturnsEmpty()
    {
        await using var context = CreateContext();
        var (_, _, idea) = await SeedIdeaAsync(context);

        Assert.Empty(await CreateService(context).GetAcceptedCollaboratorsAsync(idea.Id));
    }

    [Fact]
    public async Task GetMessagesAsync_WhenRequestDoesNotExist_ReturnsNotFound()
    {
        await using var context = CreateContext();

        var (messages, errorCode) = await CreateService(context).GetMessagesAsync(42, 7);

        Assert.Null(messages);
        Assert.Equal("request_not_found", errorCode);
    }

    [Fact]
    public async Task GetMessagesAsync_WhenCallerIsNotParticipant_ReturnsForbidden()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(context);
        var otherUser = await AddUserAsync(context, "other");
        var collaborationRequest = await AddRequestAsync(context, idea, applicant);

        var (messages, errorCode) = await CreateService(context).GetMessagesAsync(
            collaborationRequest.Id,
            otherUser.Id);

        Assert.Null(messages);
        Assert.Equal("forbidden", errorCode);
    }

    [Fact]
    public async Task GetMessagesAsync_ReturnsParticipantsMessagesInCreationOrder()
    {
        await using var context = CreateContext();
        var (author, applicant, idea) = await SeedIdeaAsync(context);
        var collaborationRequest = await AddRequestAsync(context, idea, applicant);
        var now = DateTime.UtcNow;
        await AddMessageAsync(context, collaborationRequest, author, 1, "Second", now);
        await AddMessageAsync(context, collaborationRequest, applicant, 2, "First", now.AddDays(-1));

        var service = CreateService(context);
        var (messages, errorCode) = await service.GetMessagesAsync(
            collaborationRequest.Id,
            applicant.Id);

        Assert.Null(errorCode);
        Assert.NotNull(messages);
        var orderedMessages = messages!.ToList();
        Assert.Equal(new[] { "First", "Second" }, orderedMessages.Select(message => message.Content));
        Assert.Equal(
            new[] { applicant.Username, author.Username },
            orderedMessages.Select(message => message.SenderUsername));

        var (authorMessages, authorErrorCode) = await service.GetMessagesAsync(
            collaborationRequest.Id,
            author.Id);

        Assert.Null(authorErrorCode);
        Assert.Equal(2, authorMessages!.Count());
    }

    [Fact]
    public async Task SendMessageAsync_WhenContentIsBlank_ReturnsError()
    {
        await using var context = CreateContext();

        var (message, errorCode) = await CreateService(context).SendMessageAsync(42, 7, "  ");

        Assert.Null(message);
        Assert.Equal("empty_message", errorCode);
    }

    [Fact]
    public async Task SendMessageAsync_WhenRequestDoesNotExist_ReturnsNotFound()
    {
        await using var context = CreateContext();

        var (message, errorCode) = await CreateService(context).SendMessageAsync(42, 7, "Hello");

        Assert.Null(message);
        Assert.Equal("request_not_found", errorCode);
    }

    [Fact]
    public async Task SendMessageAsync_WhenSenderIsNotParticipant_ReturnsForbidden()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(context);
        var otherUser = await AddUserAsync(context, "other");
        var collaborationRequest = await AddRequestAsync(
            context,
            idea,
            applicant,
            status: "Accepted");

        var (message, errorCode) = await CreateService(context).SendMessageAsync(
            collaborationRequest.Id,
            otherUser.Id,
            "Hello");

        Assert.Null(message);
        Assert.Equal("forbidden", errorCode);
    }

    [Fact]
    public async Task SendMessageAsync_WhenRequestIsNotAccepted_ReturnsError()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(context);
        var collaborationRequest = await AddRequestAsync(context, idea, applicant);

        var (message, errorCode) = await CreateService(context).SendMessageAsync(
            collaborationRequest.Id,
            applicant.Id,
            "Hello");

        Assert.Null(message);
        Assert.Equal("not_accepted", errorCode);
    }

    [Fact]
    public async Task SendMessageAsync_TrimsAndPersistsMessage()
    {
        await using var context = CreateContext();
        var (author, applicant, idea) = await SeedIdeaAsync(context);
        var collaborationRequest = await AddRequestAsync(
            context,
            idea,
            applicant,
            status: "Accepted");

        var service = CreateService(context);
        var (message, errorCode) = await service.SendMessageAsync(
            collaborationRequest.Id,
            applicant.Id,
            "  Hello author  ");

        Assert.Null(errorCode);
        Assert.NotNull(message);
        Assert.Equal("Hello author", message.Content);
        Assert.Equal(applicant.Id, message.SenderId);
        Assert.Equal(applicant.Username, message.SenderUsername);
        Assert.Equal("Hello author", (await context.CollaborationMessages.SingleAsync()).Content);
        Assert.Equal(author.Id, idea.AuthorId);

        var (reply, replyErrorCode) = await service.SendMessageAsync(
            collaborationRequest.Id,
            author.Id,
            "  Hello applicant  ");

        Assert.Null(replyErrorCode);
        Assert.NotNull(reply);
        Assert.Equal("Hello applicant", reply.Content);
        Assert.Equal(author.Username, reply.SenderUsername);
        Assert.Equal(2, await context.CollaborationMessages.CountAsync());
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"CollaborationRequests-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    private static CollaborationRequestService CreateService(AppDbContext context)
    {
        return new CollaborationRequestService(
            context,
            new CollaborationRequestProcessingGuard());
    }

    private static async Task<(User Author, User Applicant, Idea Idea)> SeedIdeaAsync(
        AppDbContext context,
        bool lookingForBuilder = true)
    {
        var author = new User { Username = "author" };
        var applicant = new User { Username = "applicant" };
        context.Users.AddRange(author, applicant);
        await context.SaveChangesAsync();

        var idea = new Idea
        {
            Title = "Collaborate with me",
            AuthorId = author.Id,
            LookingForBuilder = lookingForBuilder
        };
        context.Ideas.Add(idea);
        await context.SaveChangesAsync();

        return (author, applicant, idea);
    }

    private static async Task<User> AddUserAsync(AppDbContext context, string username)
    {
        var user = new User { Username = username };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static async Task<Idea> AddIdeaAsync(
        AppDbContext context,
        User author,
        int id,
        string title)
    {
        var idea = new Idea
        {
            Id = id,
            Title = title,
            AuthorId = author.Id,
            LookingForBuilder = true
        };
        context.Ideas.Add(idea);
        await context.SaveChangesAsync();
        return idea;
    }

    private static async Task<CollaborationRequest> AddRequestAsync(
        AppDbContext context,
        Idea idea,
        User user,
        int? id = null,
        string status = "Pending",
        DateTime? createdAt = null)
    {
        var request = new CollaborationRequest
        {
            Id = id ?? 0,
            IdeaId = idea.Id,
            UserId = user.Id,
            Status = status,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
        context.CollaborationRequests.Add(request);
        await context.SaveChangesAsync();
        return request;
    }

    private static async Task AddMessageAsync(
        AppDbContext context,
        CollaborationRequest request,
        User sender,
        int id,
        string content,
        DateTime createdAt)
    {
        context.CollaborationMessages.Add(new CollaborationMessage
        {
            Id = id,
            CollaborationRequestId = request.Id,
            SenderId = sender.Id,
            Content = content,
            CreatedAt = createdAt
        });
        await context.SaveChangesAsync();
    }
}
