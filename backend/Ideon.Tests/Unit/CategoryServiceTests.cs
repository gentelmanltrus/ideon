using Ideon.API.Data;
using Ideon.API.Models;
using Ideon.API.Services;
using Microsoft.EntityFrameworkCore;

namespace Ideon.Tests.Unit;
//tests for the CategoryService class, which handles category-related operations and interacts with the database.
public class CategoryServiceTests
{   
    //this test checks that the GetAllAsync method returns the expected list of categories sorted by name. It verifies that the service correctly retrieves the categories from the database and returns them in the expected order.
    [Fact]
    public async Task GetAllAsync_ReturnsCategoriesByName()
    {
        await using var context = CreateContext();
        context.Categories.AddRange(
            new Category { Id = 1, Name = "Technology" },
            new Category { Id = 2, Name = "Education" });
        await context.SaveChangesAsync();
        var service = new CategoryService(context);

        var result = (await service.GetAllAsync()).ToList();

        Assert.Equal(new[] { "Education", "Technology" }, result.Select(category => category.Name));
    }
    //this test checks that the GetByIdAsync method returns the expected category when it exists in the database. It verifies that the service correctly retrieves the category by its ID and returns the appropriate result.
    [Fact]
    public async Task GetByIdAsync_ReturnsCategory_WhenItExists()
    {
        await using var context = CreateContext();
        context.Categories.Add(new Category { Id = 1, Name = "Technology" });
        await context.SaveChangesAsync();
        var service = new CategoryService(context);

        var result = await service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("Technology", result.Name);
    }
    //this test checks that the GetByIdAsync method returns null when the category does not exist in the database. It verifies that the service correctly handles cases where the requested category ID is not found and returns the appropriate result.
    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenCategoryIsMissing()
    {
        await using var context = CreateContext();
        var service = new CategoryService(context);

        var result = await service.GetByIdAsync(999);

        Assert.Null(result);
    }
    //this method creates an in-memory database context for testing purposes. It allows you to perform database operations without affecting a real database, making it suitable for unit tests.
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"CategoryService-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }
}
