using Ideon.API.Data;
using Ideon.API.DTOs.Comments;
using Ideon.API.Models;
using Ideon.API.Services;
using Microsoft.EntityFrameworkCore;

namespace Ideon.Tests.Unit;

/// <summary>Unit tests for comment creation and retrieval.</summary>
public class CommentServiceTests
{
    /// Test that CreateAsync successfully adds a comment and returns the expected response details. It verifies that the comment is stored in the database with the correct content, idea ID, author ID, and author username.
    [Fact]
    public async Task CreateAsync_adds_comment_and_returns_response_details()
    {
        await using var context = CreateContext();
        await SeedIdeaAndUser(context);
        var service = new CommentService(context);

        var result = await service.CreateAsync(
            ideaId: 1,
            userId: 7,
            new CreateCommentDto { Content = "  A useful comment  " });

        Assert.NotNull(result);
        Assert.Equal("A useful comment", result!.Content);
        Assert.Equal(1, result.IdeaId);
        Assert.Equal(7, result.AuthorId);
        Assert.Equal("test-user", result.AuthorUsername);
        Assert.True(result.Id > 0);
        Assert.NotEqual(default, result.CreatedAt);

        var storedComment = await context.Comments.SingleAsync();
        Assert.Equal("A useful comment", storedComment.Content);
    }
    //this test verifies that the GetByIdeaIdAsync method returns comments for a specific idea in the order they were created. It creates two comments for the same idea and checks that they are returned in the correct order, along with the expected author details.
    [Fact]
    public async Task GetByIdeaIdAsync_returns_comments_for_idea_in_creation_order()
    {
        await using var context = CreateContext();
        await SeedIdeaAndUser(context);
        var service = new CommentService(context);

        await service.CreateAsync(1, 7, new CreateCommentDto { Content = "First" });
        await service.CreateAsync(1, 7, new CreateCommentDto { Content = "Second" });

        var comments = (await service.GetByIdeaIdAsync(1)).ToList();

        Assert.Equal(2, comments.Count);
        Assert.Equal(new[] { "First", "Second" }, comments.Select(comment => comment.Content));
        Assert.All(comments, comment =>
        {
            Assert.Equal(1, comment.IdeaId);
            Assert.Equal(7, comment.AuthorId);
            Assert.Equal("test-user", comment.AuthorUsername);
        });
    }
    //this test verifies that the CreateAsync method returns null when attempting to create a comment for a non-existent idea. It ensures that no comment is added to the database in this scenario.
    [Fact]
    public async Task CreateAsync_returns_null_when_idea_does_not_exist()
    {
        await using var context = CreateContext();
        await SeedIdeaAndUser(context);
        var service = new CommentService(context);

        var result = await service.CreateAsync(
            ideaId: 999,
            userId: 7,
            new CreateCommentDto { Content = "A comment" });

        Assert.Null(result);
        Assert.Empty(await context.Comments.ToListAsync());
    }
    //this method creates a new instance of AppDbContext with an in-memory database for testing purposes. It ensures that each test runs in isolation without affecting the actual database.
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
    //this method seeds the in-memory database with a test idea and a test user. It adds an idea with Id 1 and a user with Id 7 and username "test-user" to the context, then saves the changes. This setup is used in the unit tests to ensure that there are existing entities to work with.
    private static async Task SeedIdeaAndUser(AppDbContext context)
    {
        context.Ideas.Add(new Idea { Id = 1 });
        context.Users.Add(new User { Id = 7, Username = "test-user" });
        await context.SaveChangesAsync();
    }
}
