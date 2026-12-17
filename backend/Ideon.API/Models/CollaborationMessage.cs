using System.ComponentModel.DataAnnotations;

namespace Ideon.API.Models;

public class CollaborationMessage
{
    public int Id { get; set; }

    public int CollaborationRequestId { get; set; }
    public CollaborationRequest CollaborationRequest { get; set; } = null!;

    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;

    [Required]
    [MaxLength(1000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
