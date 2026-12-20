using System.Diagnostics.Metrics;
using Ideon.API.Data;
using Ideon.API.DTOs.Ideas;
using Ideon.API.Monitoring;
using Ideon.API.Models;
using Ideon.API.Services;
using Microsoft.EntityFrameworkCore;

namespace Ideon.Tests.Unit;
/// Unit tests for the IdeaService class.
//this class contains unit tests for the IdeaService class, which is responsible for managing ideas in the application. The tests cover various scenarios, including retrieving all ideas, getting an idea by ID, creating, updating, and deleting ideas. The tests use an in-memory database to simulate the application's data context.
public class IdeaServiceTests
{
    private const int AuthorId = 100;
    private const int CategoryId = 100;
    //this test checks that the GetAllAsync method returns all ideas along with their associated author and category details. It verifies that the returned ideas contain the expected titles, author usernames, and category names.
    [Fact]
    public async Task GetAllAsync_ReturnsIdeasWithAuthorAndCategoryDetails()
    {
        //await using statement ensures that the context is disposed of properly after use. The CreateContext method creates a new instance of the AppDbContext with an in-memory database for testing purposes.
        await using var context = CreateContext();
        await AddIdeaAsync(context);
        await AddIdeaAsync(context, id: 2, title: "Another idea");
        var service = new IdeaService(context);

        var ideas = (await service.GetAllAsync()).ToList();

        Assert.Equal(2, ideas.Count);
        Assert.Contains(ideas, idea =>
            idea.Title == "A useful idea"
            && idea.AuthorUsername == "test-author"
            && idea.CategoryName == "Technology");
        Assert.Contains(ideas, idea => idea.Title == "Another idea");
    }
    //this test checks that the GetPagedAsync method correctly filters ideas by category. It verifies that only ideas belonging to the specified category are returned.
    [Fact]
    public async Task GetPagedAsync_FiltersByCategory()
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context, id: 1, categoryId: 101, categoryName: "Education");
        await AddIdeaAsync(context, id: 2);
        var service = new IdeaService(context);

        var result = await service.GetPagedAsync(1, 10, categoryId: 101);

        var idea = Assert.Single(result.Items);
        Assert.Equal(1, idea.Id);
        Assert.Equal("Education", idea.CategoryName);
        Assert.Equal(1, result.TotalCount);
    }
    //this test checks that the GetPagedAsync method correctly searches ideas and their related fields. It verifies that the search functionality works as expected.
    [Theory]
    [InlineData("useful", 1)]
    [InlineData("DETAILED DESCRIPTION", 1)]
    [InlineData("test-author", 2)]
    [InlineData("technology", 2)]
    public async Task GetPagedAsync_SearchesIdeaAndRelatedFields(
        string search,
        int expectedCount)
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context);
        await AddIdeaAsync(
            context,
            id: 2,
            title: "Unrelated",
            description: "Nothing matches");
        var service = new IdeaService(context);

        var result = await service.GetPagedAsync(1, 10, search: $"  {search}  ");

        Assert.Equal(expectedCount, result.Items.Count);
        Assert.Contains(result.Items, idea => idea.Id == 1);
    }
    //this test checks that the GetPagedAsync method correctly filters ideas based on the LookingForBuilder property. It verifies that only ideas with LookingForBuilder set to true are returned.
    [Theory]
    [InlineData("oldest", new[] { 1, 2, 3 })]
    [InlineData("newest", new[] { 3, 2, 1 })]
    [InlineData("title", new[] { 2, 3, 1 })]
    public async Task GetPagedAsync_SortsIdeas(string sortBy, int[] expectedIds)
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context, id: 1, title: "Zulu", createdAt: new DateTime(2024, 1, 1));
        await AddIdeaAsync(context, id: 2, title: "Alpha", createdAt: new DateTime(2024, 1, 2));
        await AddIdeaAsync(context, id: 3, title: "Mike", createdAt: new DateTime(2024, 1, 3));
        var service = new IdeaService(context);

        var result = await service.GetPagedAsync(1, 10, sortBy: sortBy);

        Assert.Equal(expectedIds, result.Items.Select(idea => idea.Id));
    }
    //this test checks that the GetPagedAsync method throws an ArgumentOutOfRangeException when an unsupported sort option is provided. It verifies that the method correctly handles invalid sort parameters.
    [Fact]
    public async Task GetPagedAsync_WhenSortIsUnsupported_Throws()
    {
        await using var context = CreateContext();
        var service = new IdeaService(context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.GetPagedAsync(1, 10, sortBy: "popular"));
    }
    //this test checks that the GetPagedAsync method returns the requested page of ideas along with the appropriate metadata. It verifies that the pagination functionality works as expected.
    [Fact]
    public async Task GetPagedAsync_ReturnsRequestedPageAndMetadata()
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context, id: 1, createdAt: new DateTime(2024, 1, 1));
        await AddIdeaAsync(context, id: 2, createdAt: new DateTime(2024, 1, 2));
        await AddIdeaAsync(context, id: 3, createdAt: new DateTime(2024, 1, 3));
        var service = new IdeaService(context);

        var firstPage = await service.GetPagedAsync(1, 2);
        var result = await service.GetPagedAsync(2, 2);
        var pageBeyondLast = await service.GetPagedAsync(3, 2);

        Assert.Equal(new[] { 3, 2 }, firstPage.Items.Select(idea => idea.Id));
        Assert.False(firstPage.HasPreviousPage);
        Assert.True(firstPage.HasNextPage);
        Assert.Equal(new[] { 1 }, result.Items.Select(idea => idea.Id));
        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.True(result.HasPreviousPage);
        Assert.False(result.HasNextPage);
        Assert.Empty(pageBeyondLast.Items);
        Assert.Equal(3, pageBeyondLast.Page);
        Assert.Equal(3, pageBeyondLast.TotalCount);
    }
    //this test checks that the GetPagedAsync method returns rating averages and zeros for unrated ideas. It verifies that the rating functionality works as expected.
    [Fact]
    public async Task GetPagedAsync_ReturnsRatingAveragesAndZeroesForUnratedIdeas()
    {
        await using var context = CreateContext();
        var ratedIdea = await AddIdeaAsync(context, id: 1);
        await AddIdeaAsync(context, id: 2);
        context.Ratings.AddRange(
            new Rating
            {
                IdeaId = ratedIdea.Id,
                UserId = AuthorId,
                Originality = 5,
                Feasibility = 3,
                Usefulness = 4
            },
            new Rating
            {
                IdeaId = ratedIdea.Id,
                UserId = 200,
                Originality = 3,
                Feasibility = 5,
                Usefulness = 5
            });
        await context.SaveChangesAsync();
        var service = new IdeaService(context);

        var result = await service.GetPagedAsync(1, 10);
        var rated = Assert.Single(result.Items, idea => idea.Id == ratedIdea.Id);
        var unrated = Assert.Single(result.Items, idea => idea.Id == 2);

        Assert.Equal(2, rated.RatingCount);
        Assert.Equal(4, rated.AverageOriginality);
        Assert.Equal(4, rated.AverageFeasibility);
        Assert.Equal(4.5, rated.AverageUsefulness);
        Assert.Equal(0, unrated.RatingCount);
        Assert.Equal(0, unrated.AverageOriginality);
        Assert.Equal(0, unrated.AverageFeasibility);
        Assert.Equal(0, unrated.AverageUsefulness);
    }

    //this test checks that the GetByIdAsync method returns the details of an existing idea. It verifies that the method correctly retrieves idea information when the idea exists.
    [Fact]
    public async Task GetByIdAsync_WhenIdeaExists_ReturnsIdeaDetails()
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context);
        var service = new IdeaService(context);

        var result = await service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal("A useful idea", result.Title);
        Assert.Equal("test-author", result.AuthorUsername);
        Assert.Equal("Technology", result.CategoryName);
        Assert.Equal(AuthorId, result.AuthorId);
        Assert.Equal(CategoryId, result.CategoryId);
        Assert.True(result.LookingForBuilder);
    }
    //this test checks that the GetByIdAsync method returns null when the requested idea does not exist. It verifies that the method correctly handles cases where the idea ID is not found in the database.
    [Fact]
    public async Task GetByIdAsync_WhenIdeaDoesNotExist_ReturnsNull()
    {
        await using var context = CreateContext();
        var service = new IdeaService(context);

        var result = await service.GetByIdAsync(999);

        Assert.Null(result);
    }
    //this test checks that the CreateAsync method trims whitespace from the title and description of a new idea before saving it to the database. It verifies that the created idea has the expected trimmed values and associated metadata.
    [Fact]
    public async Task CreateAsync_TrimsTextAndReturnsCreatedIdea()
    {
        await using var context = CreateContext();
        await AddAuthorAndCategoryAsync(context);
        var service = new IdeaService(context);
        var dto = new CreateIdeaDto
        {
            Title = "  New idea  ",
            Description = "  A detailed description  ",
            CategoryId = CategoryId,
            LookingForBuilder = true
        };

        var result = await service.CreateAsync(dto, AuthorId);

        Assert.Equal("New idea", result.Title);
        Assert.Equal("A detailed description", result.Description);
        Assert.Equal(AuthorId, result.AuthorId);
        Assert.Equal(CategoryId, result.CategoryId);
        Assert.Equal("test-author", result.AuthorUsername);
        Assert.Equal("Technology", result.CategoryName);
        Assert.True(result.LookingForBuilder);
        Assert.Single(await context.Ideas.ToListAsync());
    }
    //this test checks that the CreateAsync method records the "ideon_ideas_created" metric when a new idea is successfully created. It verifies that the metric is incremented appropriately.
    [Fact]
    public async Task CreateAsync_RecordsIdeasCreatedMetric()
    {
        long measurements = 0;
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == IdeonMetrics.MeterName
                    && instrument.Name == "ideon_ideas_created")
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>(
            (_, measurement, _, _) => Interlocked.Add(ref measurements, measurement));
        listener.Start();

        await using var context = CreateContext();
        await AddAuthorAndCategoryAsync(context);
        var service = new IdeaService(context);

        await service.CreateAsync(
            new CreateIdeaDto
            {
                Title = "Metric test idea",
                Description = "Created to verify the metric.",
                CategoryId = CategoryId
            },
            AuthorId);

        Assert.True(measurements >= 1);
    }

    //this test checks that the CreateAsync method throws an ArgumentException when the specified author does not exist in the database. It verifies that the method correctly handles cases where the provided author ID is invalid.
    [Fact]
    public async Task CreateAsync_WhenAuthorDoesNotExist_ThrowsArgumentException()
    {
        await using var context = CreateContext();
        await AddAuthorAndCategoryAsync(context);
        var service = new IdeaService(context);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(
                new CreateIdeaDto { Title = "Idea", Description = "Description", CategoryId = CategoryId },
                authorId: 999));
    }
    //this test checks that the CreateAsync method throws an ArgumentException when the specified category does not exist in the database. It verifies that the method correctly handles cases where the provided category ID is invalid.
    [Fact]
    public async Task CreateAsync_WhenCategoryDoesNotExist_ThrowsArgumentException()
    {
        await using var context = CreateContext();
        await AddAuthorAndCategoryAsync(context);
        var service = new IdeaService(context);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(
                new CreateIdeaDto { Title = "Idea", Description = "Description", CategoryId = 999 },
                AuthorId));
    }
    //this test checks that the UpdateAsync method successfully updates an existing idea and returns the updated idea. It verifies that the method correctly modifies the idea's properties and retains the associated author information.
    [Fact]
    public async Task UpdateAsync_WhenIdeaExists_UpdatesAndReturnsIdea()
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context);
        var service = new IdeaService(context);
        var dto = new UpdateIdeaDto
        {
            Title = "Updated idea",
            Description = "Updated description",
            CategoryId = CategoryId,
            LookingForBuilder = false
        };

        var result = await service.UpdateAsync(1, dto);

        Assert.NotNull(result);
        Assert.Equal(dto.Title, result.Title);
        Assert.Equal(dto.Description, result.Description);
        Assert.Equal(dto.CategoryId, result.CategoryId);
        Assert.Equal(dto.LookingForBuilder, result.LookingForBuilder);
        Assert.Equal("test-author", result.AuthorUsername);
    }

    //this test checks that the UpdateAsync method returns null when the requested idea does not exist. It verifies that the method correctly handles cases where the idea ID is not found in the database.
    [Fact]
    public async Task UpdateAsync_WhenIdeaDoesNotExist_ReturnsNull()
    {
        await using var context = CreateContext();
        var service = new IdeaService(context);

        var result = await service.UpdateAsync(999, new UpdateIdeaDto
        {
            Title = "Updated idea",
            Description = "Updated description",
            CategoryId = CategoryId
        });

        Assert.Null(result);
    }
    //this test checks that the UpdateAsync method throws an ArgumentException when the specified category does not exist in the database. It verifies that the method correctly handles cases where the provided category ID is invalid.
    [Fact]
    public async Task DeleteAsync_WhenIdeaExists_DeletesIdeaAndReturnsTrue()
    {
        await using var context = CreateContext();
        await AddIdeaAsync(context);
        var service = new IdeaService(context);

        var result = await service.DeleteAsync(1);

        Assert.True(result);
        Assert.Empty(await context.Ideas.ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_WhenIdeaDoesNotExist_ReturnsFalse()
    {
        await using var context = CreateContext();
        var service = new IdeaService(context);

        var result = await service.DeleteAsync(999);

        Assert.False(result);
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"IdeaServiceTests-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    private static async Task<Idea> AddIdeaAsync(
        AppDbContext context,
        int id = 1,
        string title = "A useful idea",
        string description = "A detailed description",
        int categoryId = CategoryId,
        string categoryName = "Technology",
        DateTime? createdAt = null)
    {
        await AddAuthorAndCategoryAsync(context, categoryId, categoryName);
        var idea = new Idea
        {
            Id = id,
            Title = title,
            Description = description,
            AuthorId = AuthorId,
            CategoryId = categoryId,
            LookingForBuilder = true,
            CreatedAt = createdAt ?? DateTime.UtcNow, // Use provided createdAt or default to current UTC time
            Author = await context.Users.FindAsync(AuthorId) ?? throw new InvalidOperationException(),
            Category = await context.Categories.FindAsync(categoryId) ?? throw new InvalidOperationException()
        };
        context.Ideas.Add(idea);
        await context.SaveChangesAsync();
        return idea;
    }
    /// Adds an author and category to the database context if they do not already exist.
    private static async Task AddAuthorAndCategoryAsync(
        AppDbContext context,
        int categoryId = CategoryId,
        string categoryName = "Technology")
    {
        if (!await context.Users.AnyAsync(user => user.Id == AuthorId))
        {
            context.Users.Add(new User
            {
                Id = AuthorId,
                Username = "test-author",
                Email = "test@example.com",
                PasswordHash = "test-hash"
            });
        }
    // Adds a category to the database context if it does not already exist.
        if (!await context.Categories.AnyAsync(category => category.Id == categoryId))
        {
            context.Categories.Add(new Category
            {
                Id = categoryId,
                Name = categoryName
            });
        }

        await context.SaveChangesAsync();
    }
}
