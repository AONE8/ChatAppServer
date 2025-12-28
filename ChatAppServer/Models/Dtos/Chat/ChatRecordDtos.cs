
namespace ChatAppServer.Models.Dtos.Chat;
public record ChatItemDto(string Id, string Name, string AvatarUrl, string LastMessage, DateTime LastMessageTime, bool IsRemoved);
public record GetChatsResponse(List<ChatItemDto> Chats);
public record struct CreateSimpleChatResponse(string ChatId, string Message);
public record struct GetMessageResponse(string Content, string MessageId);
