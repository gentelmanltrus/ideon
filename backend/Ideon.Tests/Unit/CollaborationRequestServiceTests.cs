using Ideon.API.Data;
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
        Assert.Equal(idea.Id, request!.IdeaId);
        Assert.Equal(applicant.Id, request.UserId);
        Assert.Equal("Pending", request.Status);
        Assert.Equal("Collaborate with me", request.IdeaTitle);
        Assert.Equal("applicant", request.Username);
        Assert.Equal(1, await context.CollaborationRequests.CountAsync());
    }
    //this test verifies that the CreateAsync method rejects repeated collaboration requests from the same user for the same idea. It creates a collaboration request and then attempts to create another request for the same idea and user, expecting the second attempt to fail with an "already_requested" error code and ensuring that only one request exists in the database.
    [Fact]
    public async Task CreateAsync_RejectsRepeatedRequest()
    {
        await using var context = CreateContext();
        var (_, applicant, idea) = await SeedIdeaAsync(context);
        var service = CreateService(context);

        var first = await service.CreateAsync(idea.Id, applicant.Id);
        var second = await service.CreateAsync(idea.Id, applicant.Id);

        Assert.NotNull(first.Request);
        Assert.Null(second.Request);
        Assert.Equal("already_requested", second.ErrorCode);
        Assert.Equal(1, await context.CollaborationRequests.CountAsync());
    }
    //this method creates a new instance of AppDbContext with an in-memory database for testing purposes. It ensures that each test runs in isolation without affecting the actual database.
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
        Assert.Equal(status, updatedRequest!.Status);
        Assert.Equal(status, (await context.CollaborationRequests.SingleAsync()).Status);
    }
    //this method creates a new instance of AppDbContext with an in-memory database for testing purposes. It ensures that each test runs in isolation without affecting the actual database.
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
    //this method seeds the in-memory database with a test idea and two users: an author and an applicant. It creates a user for the author, a user for the applicant, and an idea authored by the author. The method saves these entities to the context and returns them for use in unit tests.
    private static async Task<(User Author, User Applicant, Idea Idea)> SeedIdeaAsync(
        AppDbContext context)
    {
        var author = new User { Username = "author" };
        var applicant = new User { Username = "applicant" };
        context.Users.AddRange(author, applicant);
        await context.SaveChangesAsync();

        var idea = new Idea
        {
            Title = "Collaborate with me",
            AuthorId = author.Id,
            LookingForBuilder = true
        };
        context.Ideas.Add(idea);
        await context.SaveChangesAsync();

        return (author, applicant, idea);
    }
}
