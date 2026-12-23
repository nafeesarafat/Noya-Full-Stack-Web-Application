
using System.ComponentModel.DataAnnotations;

namespace NewProject.UI.Models;

public class SupportContactInput
{
    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(150)]
    public string Subject { get; set; } = "";

    [Required, StringLength(4000)]
    public string Message { get; set; } = "";

    public string Type { get; set; } = "Contact";
}

public class SupportMessageDto
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public string? AdminReply { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RepliedAtUtc { get; set; }
}

public class SupportMessageListDto
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int NewCount { get; set; }
    public int InProgressCount { get; set; }
    public int RepliedCount { get; set; }
    public int ClosedCount { get; set; }

    public List<SupportMessageDto> Messages { get; set; } = [];
}
