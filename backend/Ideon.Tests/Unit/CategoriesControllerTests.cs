using Ideon.API.Controllers;
using Ideon.API.DTOs.Categories;
using Ideon.API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Ideon.Tests.Controllers;

public class CategoriesControllerTests
{
    private readonly Mock<ICategoryService> _categoryServiceMock;
    private readonly CategoriesController _controller;

    public CategoriesControllerTests()
    {
        // Sukuriame netikrą (Mock) ICategoryService, kad galėtume patys valdyti, ką jis grąžina
        _categoryServiceMock = new Mock<ICategoryService>();

        // Įšvirkščiame netikrą servisą į testuojamą kontrolerį
        _controller = new CategoriesController(_categoryServiceMock.Object);
    }

    [Fact]
    public async Task GetAll_WhenCategoriesExist_ReturnsOkWithCategories()
    {
        // 1. ARRANGE (Pasiruošimas)
        // Paruošiame netikrus kategorijų duomenis, kuriuos tarsi grąžins servisas
        List<CategoryResponseDto> expectedCategories =
        [
            new() { Id = 1, Name = "Elektronika" },
            new() { Id = 2, Name = "Knygos" }
        ];

        _categoryServiceMock
            .Setup(service => service.GetAllAsync())
            .ReturnsAsync(expectedCategories);

        // 2. ACT (Veiksmas)
        // Iškviečiame testuojamą kontrolerio metodą
        ActionResult<IEnumerable<CategoryResponseDto>> actionResult = await _controller.GetAll();

        // 3. ASSERT (Patikrinimas)
        // Tikriname, ar grąžintas HTTP 200 (OkObjectResult)
        OkObjectResult okResult = Assert.IsType<OkObjectResult>(actionResult.Result);

        // Tikriname, ar viduje esantis sąrašas atitinka tikėtą sąrašą
        IEnumerable<CategoryResponseDto> actualCategories =
            Assert.IsAssignableFrom<IEnumerable<CategoryResponseDto>>(okResult.Value);

        Assert.Equal(2, actualCategories.Count());
        Assert.Equal(expectedCategories, actualCategories);

        // Patikriname, kad servisas buvo iškviestas tiksliai vieną kartą
        _categoryServiceMock.Verify(service => service.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetById_WhenCategoryExists_ReturnsOkWithCategory()
    {
        // 1. ARRANGE
        const int categoryId = 1;
        CategoryResponseDto expectedCategory = new() { Id = categoryId, Name = "Elektronika" };

        _categoryServiceMock
            .Setup(service => service.GetByIdAsync(categoryId))
            .ReturnsAsync(expectedCategory);

        // 2. ACT
        ActionResult<CategoryResponseDto> actionResult = await _controller.GetById(categoryId);

        // 3. ASSERT
        OkObjectResult okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        CategoryResponseDto actualCategory = Assert.IsType<CategoryResponseDto>(okResult.Value);

        Assert.Equal(categoryId, actualCategory.Id);
        Assert.Equal("Elektronika", actualCategory.Name);

        _categoryServiceMock.Verify(service => service.GetByIdAsync(categoryId), Times.Once);
    }

    [Fact]
    public async Task GetById_WhenCategoryDoesNotExist_ReturnsNotFound()
    {
        // 1. ARRANGE
        const int missingCategoryId = 999;

        // Imituojame situaciją, kai servisas neranda įrašo ir grąžina null
        _categoryServiceMock
            .Setup(service => service.GetByIdAsync(missingCategoryId))
            .ReturnsAsync((CategoryResponseDto?)null);

        // 2. ACT
        ActionResult<CategoryResponseDto> actionResult = await _controller.GetById(missingCategoryId);

        // 3. ASSERT
        // Tikriname, ar grąžintas HTTP 404 (NotFoundResult)
        Assert.IsType<NotFoundResult>(actionResult.Result);

        _categoryServiceMock.Verify(service => service.GetByIdAsync(missingCategoryId), Times.Once);
    }
}