namespace NewProject.UI.Models;

public class NotificationListResponse
{
    public int UnreadCount { get; set; }

    public List<NotificationDto> Notifications { get; set; } = [];
}

public class NotificationDto
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public string Title { get; set; } = "";

    public string Message { get; set; } = "";

    public string Type { get; set; } = "";

    public string? ActionUrl { get; set; }

    public int? ReferenceId { get; set; }

    public string? ReferenceType { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}