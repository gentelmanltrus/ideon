using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Ideon.API.Controllers;
using Ideon.API.DTOs.Ratings;
using Ideon.API.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ideon.Tests.Unit;
/// Unit tests for the RatingController class, which handles HTTP requests related to ratings.
public class RatingControllerTests
{
    /// The RatingServiceStub class is a mock implementation of the IRatingService interface. It allows for controlled testing of the RatingController by simulating the behavior of the service without relying on a real implementation. It provides methods to set expected results or exceptions for CreateAsync and UpdateMineAsync, and it tracks method calls for verification in tests.
    private readonly RatingServiceStub _ratingService = new();
    /// This method creates an instance of the RatingController with a mocked authenticated user. It sets up the controller's HttpContext with a ClaimsPrincipal containing the specified user ID, allowing for testing of controller actions that require authentication.
	private RatingController CreateController(string? userId = "42")
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Test");
        var controller = new RatingController(_ratingService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };

        return controller;
    }
    /// Test that Create returns the expected rating when creation succeeds. It verifies that the controller correctly calls the service and returns an OkObjectResult with the created rating.
	[Fact]
    public async Task Create_ReturnsRating_WhenCreationSucceeds()
    {
        const int ideaId = 7;
        const int userId = 42;
        var dto = ValidRating();
        var expected = new RatingResponseDto
        {
            Id = 11,
            IdeaId = ideaId,
            UserId = userId,
            Originality = dto.Originality,
            Feasibility = dto.Feasibility,
            Usefulness = dto.Usefulness
        };
        _ratingService.CreateResult = expected;

        var result = await CreateController().Create(ideaId, dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        _ratingService.AssertCreateCalledOnce(ideaId, userId, dto);
    }
    // Test that Create returns a NotFoundObjectResult when the idea does not exist. It verifies that the controller correctly handles cases where the specified idea ID is not found and returns an appropriate error response.
    [Fact]
    public async Task Create_ReturnsNotFound_WhenIdeaDoesNotExist()
    {
        var dto = ValidRating();
        _ratingService.CreateResult = null;

        var result = await CreateController().Create(7, dto);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }
    //  Test that Create returns a ConflictObjectResult when the creation is rejected. It verifies that the controller correctly handles cases where the service throws an InvalidOperationException, indicating that the rating already exists, and returns an appropriate error response.
    [Fact]
    public async Task Create_ReturnsConflict_WhenCreationIsRejected()
    {
        var dto = ValidRating();
        _ratingService.CreateException = new InvalidOperationException("Rating already exists.");

        var result = await CreateController().Create(7, dto);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }
    // Test that Create returns an UnauthorizedResult when the user ID claim is missing. It verifies that the controller correctly handles cases where the authenticated user's ID is not present in the claims and returns an appropriate error response.
    [Fact]
    public async Task Create_ReturnsUnauthorized_WhenUserIdClaimIsInvalid()
    {
        var result = await CreateController("not-an-id").Create(7, ValidRating());

        Assert.IsType<UnauthorizedResult>(result.Result);
        _ratingService.AssertNoCalls();
    }
    /// Test that UpdateMine returns the updated rating when the rating exists. It verifies that the controller correctly calls the service and returns an OkObjectResult with the updated rating.
	[Fact]
    public async Task UpdateMine_ReturnsUpdatedRating_WhenRatingExists()
    {
        const int ideaId = 7;
        const int userId = 42;
        var dto = ValidRating();
        var expected = new RatingResponseDto
        {
            Id = 11,
            IdeaId = ideaId,
            UserId = userId,
            Originality = dto.Originality,
            Feasibility = dto.Feasibility,
            Usefulness = dto.Usefulness
        };
        _ratingService.UpdateMineResult = expected;

        var result = await CreateController().UpdateMine(ideaId, dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        _ratingService.AssertUpdateCalledOnce(ideaId, userId, dto);
    }
    /// Test that UpdateMine returns a NotFoundObjectResult when the rating does not exist. It verifies that the controller correctly handles cases where the specified rating is not found and returns an appropriate error response.
	[Fact]
    public async Task UpdateMine_ReturnsNotFound_WhenRatingDoesNotExist()
    {
        var dto = ValidRating();
        _ratingService.UpdateMineResult = null;

        var result = await CreateController().UpdateMine(7, dto);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }
    /// Test that UpdateMine returns an UnauthorizedResult when the user ID claim is missing. It verifies that the controller correctly handles cases where the authenticated user's ID is not present in the claims and returns an appropriate error response.
	[Fact]
    public async Task UpdateMine_ReturnsUnauthorized_WhenUserIdClaimIsMissing()
    {
        var result = await CreateController(null).UpdateMine(7, ValidRating());

        Assert.IsType<UnauthorizedResult>(result.Result);
        _ratingService.AssertNoCalls();
    }

    [Theory]
    [InlineData(0, 3, 3)]
    [InlineData(6, 3, 3)]
    [InlineData(3, 0, 3)]
    [InlineData(3, 6, 3)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 3, 6)]
    // Test that CreateRatingDTO rejects ratings outside the range of 1 to 5. It verifies that the data annotations on the CreateRatingDTO class correctly enforce validation rules for the Originality, Feasibility, and Usefulness properties.
    public void CreateRatingDTO_RejectsRatingsOutsideOneToFive(
        int originality, int feasibility, int usefulness)
    {
        var dto = new CreateRatingDTO
        {
            Originality = originality,
            Feasibility = feasibility,
            Usefulness = usefulness
        };
        var errors = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            dto, new ValidationContext(dto), errors, validateAllProperties: true);

        Assert.False(isValid);
        Assert.NotEmpty(errors);
    }
    /// Test that CreateRatingDTO accepts ratings within the range of 1 to 5. It verifies that the data annotations on the CreateRatingDTO class correctly allow valid values for the Originality, Feasibility, and Usefulness properties.
	[Theory]
    [InlineData(1, 1, 1)]
    [InlineData(5, 5, 5)]
    public void CreateRatingDTO_AcceptsValuesWithinOneToFive(
        int originality, int feasibility, int usefulness)
    {
        var dto = new CreateRatingDTO
        {
            Originality = originality,
            Feasibility = feasibility,
            Usefulness = usefulness
        };
        var errors = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            dto, new ValidationContext(dto), errors, validateAllProperties: true);

        Assert.True(isValid);
        Assert.Empty(errors);
    }
    /// This method creates a valid instance of CreateRatingDTO with properties set to values within the acceptable range of 1 to 5. It is used in tests to provide a valid rating object for creation or update operations.
	private static CreateRatingDTO ValidRating() => new()
    {
        Originality = 4,
        Feasibility = 3,
        Usefulness = 5
    };

    private sealed class RatingServiceStub : IRatingService
    {
        public RatingResponseDto? CreateResult { get; set; }
        public RatingResponseDto? UpdateMineResult { get; set; }
        public Exception? CreateException { get; set; }

        private int _createCalls;
        private int _updateCalls;
        private int _createIdeaId;
        private int _createUserId;
        private CreateRatingDTO? _createDto;
        private int _updateIdeaId;
        private int _updateUserId;
        private CreateRatingDTO? _updateDto;

        public Task<RatingResponseDto?> CreateAsync(int ideaId, int userId, CreateRatingDTO dto)
        {
            _createCalls++;
            _createIdeaId = ideaId;
            _createUserId = userId;
            _createDto = dto;

            if (CreateException is not null)
                throw CreateException;

            return Task.FromResult(CreateResult);
        }

        public Task<RatingResponseDto?> UpdateMineAsync(int ideaId, int userId, CreateRatingDTO dto)
        {
            _updateCalls++;
            _updateIdeaId = ideaId;
            _updateUserId = userId;
            _updateDto = dto;

            return Task.FromResult(UpdateMineResult);
        }

        public Task<IEnumerable<RatingResponseDto>> GetByIdeaIdAsync(int ideaId)
        {
            return Task.FromResult<IEnumerable<RatingResponseDto>>(Array.Empty<RatingResponseDto>());
        }

        public void AssertCreateCalledOnce(int ideaId, int userId, CreateRatingDTO dto)
        {
            Assert.Equal(1, _createCalls);
            Assert.Equal(ideaId, _createIdeaId);
            Assert.Equal(userId, _createUserId);
            Assert.Same(dto, _createDto);
        }

        public void AssertUpdateCalledOnce(int ideaId, int userId, CreateRatingDTO dto)
        {
            Assert.Equal(1, _updateCalls);
            Assert.Equal(ideaId, _updateIdeaId);
            Assert.Equal(userId, _updateUserId);
            Assert.Same(dto, _updateDto);
        }

        public void AssertNoCalls()
        {
            Assert.Equal(0, _createCalls);
            Assert.Equal(0, _updateCalls);
        }
    }
}
