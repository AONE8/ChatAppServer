using MongoDB.Bson;

using ChatAppServer.Models;

namespace ChatAppServer.Services.MessageService;

public interface IMessageService
{
    Task<Message?> GetMessage(ObjectId messageId);
    IEnumerable<Message> GetMessages(IEnumerable<ObjectId> messageIdBunch);
    Task<Message?> CreateMessage(Chat chat, string content, User creator);
    Task<Message?> UpdateMessage(Message message, string content);
    Task<bool> DeleteMessage(Message message);
    Task<Chat?> GetChat(string chatId);
    Task<string> TranslateText(string langFrom, string langTo, Message message);
    Task<IEnumerable<Message>> TranslateMessageBulk(string langTo, IEnumerable<Message> messages);
}
