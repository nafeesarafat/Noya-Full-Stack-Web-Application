
using System.ComponentModel.DataAnnotations;
using NewProject.Api.Models;

namespace NewProject.Api.Models.AdminManagement;

public class SupportConversation
{
    public int Id { get; set; }

    public int? CustomerId { get; set; }

    public User? Customer { get; set; }

    [MaxLength(150)]
    public string Subject { get; set; } = "NOYA Support";

    [MaxLength(150)]
    public string? GuestName { get; set; }

    [MaxLength(256)]
    public string? GuestEmail { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "New";

    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public ICollection<SupportChatMessage> Messages
    { get; set; } = new List<SupportChatMessage>();
}
