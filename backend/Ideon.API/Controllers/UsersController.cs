using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ideon.API.Data;
using Ideon.API.Models;
using Ideon.API.DTOs.Users;
using Ideon.API.DTOs.Ideas;

namespace Ideon.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("{username}")]
        public async Task<ActionResult<UserProfileDto>> GetUserProfile(string username)
        {
            var user = await _context.Users
                .Include(u => u.Ideas)
                .ThenInclude(i => i.Category)
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());

            if (user == null)
            {
                return NotFound(new { message = $"User '{username}' not found." });
            }

            var profile = new UserProfileDto
            {
                Username = user.Username,
                Bio = string.IsNullOrWhiteSpace(user.Bio)
                    ? "Passionate builder and innovator in the Ideon community."
                    : user.Bio,
                Ideas = user.Ideas
                    .OrderByDescending(i => i.CreatedAt)
                    .Select(i => new IdeaResponseDto
                    {
                        Id = i.Id,
                        Title = i.Title,
                        Description = i.Description,
                        CategoryName = i.Category != null ? i.Category.Name : "General",
                        CreatedAt = i.CreatedAt,
                        LookingForBuilder = i.LookingForBuilder
                    })
                    .ToList()
            };

            return Ok(profile);
        }

        [Authorize]
        [HttpPut("me")]
        public async Task<ActionResult<UserProfileDto>> UpdateMyProfile([FromBody] UpdateUserProfileDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid user token." });
            }

            var user = await _context.Users
                .Include(u => u.Ideas)
                .ThenInclude(i => i.Category)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            var cleanUsername = dto.Username.Trim();
            if (string.IsNullOrWhiteSpace(cleanUsername))
            {
                return BadRequest(new { message = "Username cannot be empty." });
            }

            if (!string.Equals(user.Username, cleanUsername, StringComparison.OrdinalIgnoreCase))
            {
                var usernameTaken = await _context.Users
                    .AnyAsync(u => u.Username.ToLower() == cleanUsername.ToLower() && u.Id != userId);

                if (usernameTaken)
                {
                    return Conflict(new { message = "That username is already taken." });
                }

                user.Username = cleanUsername;
            }

            user.Bio = dto.Bio?.Trim() ?? string.Empty;
            await _context.SaveChangesAsync();

            var updatedProfile = new UserProfileDto
            {
                Username = user.Username,
                Bio = user.Bio,
                Ideas = user.Ideas
                    .OrderByDescending(i => i.CreatedAt)
                    .Select(i => new IdeaResponseDto
                    {
                        Id = i.Id,
                        Title = i.Title,
                        Description = i.Description,
                        CategoryName = i.Category != null ? i.Category.Name : "General",
                        CreatedAt = i.CreatedAt,
                        LookingForBuilder = i.LookingForBuilder
                    })
                    .ToList()
            };

            return Ok(updatedProfile);
        }
    }
}
