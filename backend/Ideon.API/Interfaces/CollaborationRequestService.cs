using Ideon.API.Data;
using Ideon.API.DTOs.CollaborationRequests;
using Ideon.API.Exceptions;
using Ideon.API.Models;
using Ideon.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ideon.API.Services;

/// Implements the ICollaborationRequestService interface, providing methods for managing collaboration requests in the application.
public class CollaborationRequestService : ICollaborationRequestService
{
    private readonly AppDbContext _context;
    private readonly CollaborationRequestProcessingGuard _guard;

    public CollaborationRequestService(
        AppDbContext context,
        CollaborationRequestProcessingGuard guard)
    {
        _context = context;
        _guard = guard;
    }

    public async Task<(
        CollaborationRequestResponseDto? Request,
        string? ErrorCode
    )> CreateAsync(int ideaId, int userId)
    {
        var idea = await _context.Ideas
            .FirstOrDefaultAsync(i => i.Id == ideaId);

        if (idea is null)
        {
            return (null, "idea_not_found");
        }

        if (!idea.LookingForBuilder)
        {
            return (null, "not_looking_for_builder");
        }

        if (idea.AuthorId == userId)
        {
            return (null, "own_idea");
        }

        var alreadyRequested = await _context.CollaborationRequests
            .AnyAsync(r =>
                r.IdeaId == ideaId &&
                r.UserId == userId);

        if (alreadyRequested)
        {
            return (null, "already_requested");
        }

        var request = new CollaborationRequest
        {
            IdeaId = ideaId,
            UserId = userId,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _context.CollaborationRequests.Add(request);
        await _context.SaveChangesAsync();

        var response = await _context.CollaborationRequests
            .AsNoTracking()
            .Where(r => r.Id == request.Id)
            .Select(r => new CollaborationRequestResponseDto
            {
                Id = r.Id,
                IdeaId = r.IdeaId,
                IdeaTitle = r.Idea.Title,
                UserId = r.UserId,
                Username = r.User.Username,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
            .FirstAsync();

        return (response, null);
    }

    public async Task<IEnumerable<CollaborationRequestResponseDto>>
        GetMineAsync(int userId)
    {
        return await _context.CollaborationRequests
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CollaborationRequestResponseDto
            {
                Id = r.Id,
                IdeaId = r.IdeaId,
                IdeaTitle = r.Idea.Title,
                UserId = r.UserId,
                Username = r.User.Username,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<CollaborationRequestResponseDto>>
        GetIncomingAsync(int authorId)
    {
        return await _context.CollaborationRequests
            .AsNoTracking()
            .Where(r => r.Idea.AuthorId == authorId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CollaborationRequestResponseDto
            {
                Id = r.Id,
                IdeaId = r.IdeaId,
                IdeaTitle = r.Idea.Title,
                UserId = r.UserId,
                Username = r.User.Username,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<CollaborationRequestResponseDto>>
        GetAcceptedCollaboratorsAsync(int ideaId)
    {
        return await _context.CollaborationRequests
            .AsNoTracking()
            .Where(r => r.IdeaId == ideaId && r.Status == "Accepted")
            .OrderBy(r => r.CreatedAt)
            .Select(r => new CollaborationRequestResponseDto
            {
                Id = r.Id,
                IdeaId = r.IdeaId,
                IdeaTitle = r.Idea.Title,
                UserId = r.UserId,
                Username = r.User.Username,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<(
        CollaborationRequestResponseDto? Request,
        string? ErrorCode
    )>
        UpdateStatusAsync(
            int requestId,
            int authorId,
            string status)
    {
        var normalizedStatus = status.Trim();

        if (normalizedStatus != "Accepted" &&
            normalizedStatus != "Rejected")
        {
            return (null, "invalid_status");
        }

        if (!_guard.TryEnter(requestId))
        {
            throw new CollaborationRequestConflictException(
                "This collaboration request is already being processed."
            );
        }

        try
        {
            var request = await _context.CollaborationRequests
                .Include(r => r.Idea)
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request is null)
            {
                return (null, "request_not_found");
            }

            // Only the author of the idea can decide on the request.
            if (request.Idea.AuthorId != authorId)
            {
                return (null, "forbidden");
            }

            // A processed request cannot be changed again.
            if (request.Status != "Pending")
            {
                return (null, "already_processed");
            }

            request.Status = normalizedStatus;

            await _context.SaveChangesAsync();

            var response = await _context.CollaborationRequests
                .AsNoTracking()
                .Where(r => r.Id == requestId)
                .Select(r => new CollaborationRequestResponseDto
                {
                    Id = r.Id,
                    IdeaId = r.IdeaId,
                    IdeaTitle = r.Idea.Title,
                    UserId = r.UserId,
                    Username = r.User.Username,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt
                })
                .FirstAsync();

            return (response, null);
        }
        finally
        {
            _guard.Exit(requestId);
        }
    }

    public async Task<(
        IEnumerable<CollaborationMessageResponseDto>? Messages,
        string? ErrorCode
    )> GetMessagesAsync(int requestId, int userId)
    {
        var request = await _context.CollaborationRequests
            .AsNoTracking()
            .Include(r => r.Idea)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (request is null)
        {
            return (null, "request_not_found");
        }

        var isParticipant =
            request.UserId == userId ||
            request.Idea.AuthorId == userId;

        if (!isParticipant)
        {
            return (null, "forbidden");
        }

        var messages = await _context.CollaborationMessages
            .AsNoTracking()
            .Where(m => m.CollaborationRequestId == requestId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new CollaborationMessageResponseDto
            {
                Id = m.Id,
                CollaborationRequestId = m.CollaborationRequestId,
                SenderId = m.SenderId,
                SenderUsername = m.Sender.Username,
                Content = m.Content,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();

        return (messages, null);
    }

    public async Task<(
        CollaborationMessageResponseDto? Message,
        string? ErrorCode
    )> SendMessageAsync(int requestId, int senderId, string content)
    {
        var trimmedContent = content.Trim();

        if (string.IsNullOrEmpty(trimmedContent))
        {
            return (null, "empty_message");
        }

        var request = await _context.CollaborationRequests
            .Include(r => r.Idea)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (request is null)
        {
            return (null, "request_not_found");
        }

        var isParticipant =
            request.UserId == senderId ||
            request.Idea.AuthorId == senderId;

        if (!isParticipant)
        {
            return (null, "forbidden");
        }

        if (request.Status != "Accepted")
        {
            return (null, "not_accepted");
        }

        var message = new CollaborationMessage
        {
            CollaborationRequestId = requestId,
            SenderId = senderId,
            Content = trimmedContent,
            CreatedAt = DateTime.UtcNow
        };

        _context.CollaborationMessages.Add(message);
        await _context.SaveChangesAsync();

        var response = await _context.CollaborationMessages
            .AsNoTracking()
            .Where(m => m.Id == message.Id)
            .Select(m => new CollaborationMessageResponseDto
            {
                Id = m.Id,
                CollaborationRequestId = m.CollaborationRequestId,
                SenderId = m.SenderId,
                SenderUsername = m.Sender.Username,
                Content = m.Content,
                CreatedAt = m.CreatedAt
            })
            .FirstAsync();

        return (response, null);
    }
}
