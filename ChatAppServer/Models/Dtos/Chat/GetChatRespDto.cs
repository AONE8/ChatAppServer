using MongoDB.Driver.Core.Servers;

namespace ChatAppServer.Models.Dtos.Chat;

public class GetChatRespDto
{
    public string Name { get; set; } = string.Empty;
    public List<UserChatRecord> Users { get; set; } = [];
    public List<UserChatRecord> DeletedUsers { get; set; } = [];
    public List<MessageChatRecord> Messages { get; set; } = [];
    public string ProfileId { get; set; } = null!;
    public bool IsGroup { get; set; }
    public bool? IsOnline { get; set; }
}

public record UserChatRecord(string Id, string Name, string? AvatarUrl, bool? IsOnline = null);
public record MessageChatRecord(string Id, string SenderId, string Content, DateTime CreatedAt, bool isUpdated);
