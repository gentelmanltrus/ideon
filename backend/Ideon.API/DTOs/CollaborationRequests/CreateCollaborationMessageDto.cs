using System.ComponentModel.DataAnnotations;

namespace Ideon.API.DTOs.CollaborationRequests;

public class CreateCollaborationMessageDto
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}
