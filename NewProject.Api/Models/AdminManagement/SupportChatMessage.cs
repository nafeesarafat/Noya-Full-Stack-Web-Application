
using System.ComponentModel.DataAnnotations;
using NewProject.Api.Models;

namespace NewProject.Api.Models.AdminManagement;

public class SupportChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }

    public SupportConversation Conversation { get; set; }
        = null!;

    public int? SenderUserId { get; set; }

    public User? Sender { get; set; }

    [Required]
    [MaxLength(20)]
    public string SenderRole { get; set; } = "Customer";

    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = "";

    public DateTime SentAtUtc { get; set; }
        = DateTime.UtcNow;

    public bool IsReadByAdmin { get; set; }

    public bool IsReadByCustomer { get; set; }
}
