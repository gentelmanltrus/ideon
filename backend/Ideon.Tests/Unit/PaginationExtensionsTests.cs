using Ideon.API.DTOs.Common;
using Ideon.API.Data;
using Ideon.API.Extensions;
using Ideon.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Ideon.Tests.Unit;

public class PaginationExtensionsTests
{   
    //fact attribute indicates that the method is a test method that should be executed by the test runner.
    [Fact]
    public void PagedResult_CalculatesTotalPages()
    {
        var result = new PagedResult<string>(
            new List<string> { "A", "B" },
            Page: 1,
            PageSize: 2,
            TotalCount: 5);

        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasNextPage);
        Assert.False(result.HasPreviousPage);
    }
    //this test checks that when the current page is the last page, the HasNextPage property is false and HasPreviousPage is true.
    [Fact]
    public void PagedResult_LastPageHasNoNextPage()
    {
        var result = new PagedResult<string>(
            new List<string> { "E" },
            Page: 3,
            PageSize: 2,
            TotalCount: 5);

        Assert.Equal(3, result.TotalPages);
        Assert.False(result.HasNextPage);
        Assert.True(result.HasPreviousPage);
    }
    [Fact]
    //this test checks that when there are zero items in the paged result, the total pages is zero and both HasNextPage and HasPreviousPage are false.
    public void PagedResult_ZeroItemsHasNoPages()
    {
        var result = new PagedResult<string>(
            new List<string>(),
            Page: 1,
            PageSize: 2,
            TotalCount: 0);

        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasNextPage);
        Assert.False(result.HasPreviousPage);
    }
    //this test checks that the ToPagedResultAsync extension method correctly returns the requested page of items along with the appropriate metadata, such as the current page number, page size, total count of items, and total pages.
    [Fact]
    public async Task ToPagedResultAsync_ReturnsRequestedPageAndMetadata()
    {
        await using var context = CreateContext();
        context.Ideas.AddRange(Enumerable.Range(1, 5)
            .Select(id => new Idea { Id = id, Title = $"Idea {id}" }));
        await context.SaveChangesAsync();

        var result = await context.Ideas
            .OrderBy(idea => idea.Id)
            .Select(idea => idea.Title)
            .ToPagedResultAsync(2, 2);

        Assert.Equal(new[] { "Idea 3", "Idea 4" }, result.Items);
        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }
    //this test checks that when the page number provided to the ToPagedResultAsync method is less than 1, an ArgumentOutOfRangeException is thrown, indicating that the page number is invalid.
    [Fact]
    public async Task ToPagedResultAsync_WhenPageIsBelowOne_Throws()
    {
        await using var context = CreateContext();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => context.Ideas.ToPagedResultAsync(0, 10));
    }
    //this test checks that when the page size provided to the ToPagedResultAsync method is outside the supported range (less than 1 or greater than 100), an ArgumentOutOfRangeException is thrown, indicating that the page size is invalid.
    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task ToPagedResultAsync_WhenPageSizeIsOutsideSupportedRange_Throws(int pageSize)
    {
        await using var context = CreateContext();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => context.Ideas.ToPagedResultAsync(1, pageSize));
    }
    //this test checks that when the query provided to the ToPagedResultAsync method is empty (i.e., there are no items in the database), the method returns an empty page with a total count of 0 and total pages of 0.
    [Fact]
    public async Task ToPagedResultAsync_WhenQueryIsEmpty_ReturnsEmptyPage()
    {
        await using var context = CreateContext();

        var result = await context.Ideas.ToPagedResultAsync(1, 10);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }
    //this method creates a new instance of the AppDbContext using an in-memory database for testing purposes. It generates a unique database name for each test run to ensure isolation between tests.
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"PaginationExtensions-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }
}
