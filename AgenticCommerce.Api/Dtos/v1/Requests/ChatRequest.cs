using System.ComponentModel.DataAnnotations;

namespace AgenticCommerce.Api.Dtos.v1.Requests;

public class ChatRequest
{
    [Required]
    [StringLength(4000)]
    public string Prompt { get; set; } = string.Empty;
    public Guid? ConversationId { get; set; }
}
