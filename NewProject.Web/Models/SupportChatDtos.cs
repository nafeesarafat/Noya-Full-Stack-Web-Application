
namespace NewProject.UI.Models;

public class SupportConversationListDto
{
    public int Total { get; set; }
    public int Unread { get; set; }

    public List<SupportConversationItemDto> Conversations
    { get; set; } = new();
}

public class SupportConversationItemDto
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string? CustomerAvatar { get; set; }
    public string Status { get; set; } = "New";
    public DateTime UpdatedAtUtc { get; set; }
    public int UnreadCount { get; set; }
    public string? LastMessage { get; set; }
    public string? LastSenderRole { get; set; }
}


public class SupportConversationDto
{
    public int? Id { get; set; }

    public int? ConversationId { get; set; }

    public string Subject { get; set; } = "NOYA Support";

    public string CustomerName { get; set; } = "";

    public string CustomerEmail { get; set; } = "";

    public string? CustomerAvatar { get; set; }

    public string Status { get; set; } = "New";

    public List<SupportChatMessageDto> Messages
    { get; set; } = new();
}


public class SupportChatMessageDto
{
    public int Id { get; set; }
    public string Content { get; set; } = "";
    public string SenderRole { get; set; } = "";
    public DateTime SentAtUtc { get; set; }
    public bool IsReadByAdmin { get; set; }
    public bool IsReadByCustomer { get; set; }
}

public class SendSupportChatMessageDto
{
    public string Content { get; set; } = "";
}

public class SupportChatSendResultDto
{
    public bool Success { get; set; }
    public int ConversationId { get; set; }
    public int MessageId { get; set; }
    public DateTime SentAtUtc { get; set; }
}
