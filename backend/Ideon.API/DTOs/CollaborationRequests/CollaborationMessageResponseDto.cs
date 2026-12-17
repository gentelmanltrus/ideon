namespace Ideon.API.DTOs.CollaborationRequests;

public class CollaborationMessageResponseDto
{
    public int Id { get; set; }
    public int CollaborationRequestId { get; set; }
    public int SenderId { get; set; }
    public string SenderUsername { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
