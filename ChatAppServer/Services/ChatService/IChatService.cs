using ChatAppServer.Models;
using ChatAppServer.Models.Dtos.Chat;
using ChatAppServer.Models.Dtos.Group;
using MongoDB.Bson;

namespace ChatAppServer.Services.ChatService;

public interface IChatService
{
    Task<List<ChatItemDto>> GetChats(ObjectId userId);
    Task<Chat?> GetChatById(ObjectId chatId);
    Task<bool> IsChatMember(ObjectId chatId, ObjectId userId);
    bool IsChatMember(Chat chat, ObjectId userId);
    Task<Chat?> GetChatByUserIds(IEnumerable<ObjectId> members);
    Task<Chat?> CreateChat(ObjectId creatorId, IEnumerable<ObjectId> userIdList);
    Task<List<MessageChatRecord>> GetMessages(Chat chat, string language);
    Task<List<MessageChatRecord>> GetOriginalMessages(Chat chat);
    Task<List<UserChatRecord>> GetUsers(Chat chat);
    bool RemoveUserFromChats(ObjectId userId, IEnumerable<Chat> chats);
    Task<List<UserChatRecord>> GetDeletedUsers(Chat chat);
    Task<IEnumerable<UserGroupItemDto>> GetUsers(ObjectId groupId, ObjectId chatId);
    Task DeleteChat(ObjectId chatId);
}
