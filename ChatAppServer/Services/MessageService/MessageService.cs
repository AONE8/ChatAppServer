using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

using ChatAppServer.Data;
using ChatAppServer.Models;
using ChatAppServer.Services.TranslatorService;

namespace ChatAppServer.Services.MessageService;

public sealed class MessageService : IMessageService
{
    private readonly ChatAppDbContext _context;
    private readonly ITranslatorService _translatorService;

    public MessageService(ChatAppDbContext context, ITranslatorService translatorService)
    {
        _context = context;
        _translatorService = translatorService;
    }

    public Task<Message?> GetMessage(ObjectId messageId) => _context.Messages.FirstOrDefaultAsync(m => m.Id == messageId);
    public async Task<Message?> CreateMessage(Chat chat, string content, User creator)
    {
        var newMessage = new Message
        {
            Content = [new ContentMessage() { LanguageCode = creator.Language, Text = content, IsOriginal = true }],
            ChatId = chat.Id,
            SenderId =  creator.Id,
            CreatedAt = DateTime.UtcNow,
        };

        _context.Messages.Add(newMessage);

        chat.MessageIds ??= [];
        chat.MessageIds.Add(newMessage.Id);
        chat.UpdatedAt = DateTime.UtcNow;
        _context.Chats.Update(chat);

        int result = await _context.SaveChangesAsync();

        return result > 0 ? newMessage : null;
    }
    public async Task<Message?> UpdateMessage(Message message, string content)
    {
        var originalMssageContent = message.Content.First(content => content.IsOriginal);

        var nonOriginalContentList = message.Content.Except([originalMssageContent]);

        originalMssageContent.Text = content;
        message.Content = [originalMssageContent, .. nonOriginalContentList];
        message.UpdatedAt = DateTime.Now;

        var translateAndUpdateMessageTask = nonOriginalContentList.Select(item => TranslateAndUpdateMessage(originalMssageContent.LanguageCode, item.LanguageCode, message));

        await Task.WhenAll(translateAndUpdateMessageTask);

        return await _context.SaveChangesAsync() > 0 ? message : null;
    }
    public async Task<bool> DeleteMessage(Message message)
    {
        _context.Chats.First(c => c.Id == message.ChatId).MessageIds!.Remove(message.Id);
        _context.Messages.Remove(message);
        bool result = await _context.SaveChangesAsync() > 0;

        return result;
    }
    public Task<Chat?> GetChat(string chatId) => _context.Chats.FirstOrDefaultAsync(c => c.Id.ToString() == chatId);
    public async Task<string> TranslateText(string langFrom, string langTo, Message message)
    {
        string translatedText = await TranslateAndUpdateMessage(langFrom, langTo, message);

        return await _context.SaveChangesAsync() > 0 ? translatedText : string.Empty;
    }
    public async Task<IEnumerable<Message>> TranslateMessageBulk(string langTo, IEnumerable<Message> messages)
    {
        var originalTextMap = messages.Select(m => new { MessageId = m.Id, OriginalText = m.Content.First(c => c.IsOriginal).Text });
        IEnumerable<string> texts = originalTextMap.Select(map => map.OriginalText);

        IEnumerable<string> translatedTexts = await _translatorService.TranslateTextBulk(langTo, texts);

        var messageDict = originalTextMap
            .Zip(translatedTexts, (messageData, text) => new { messageData.MessageId, Text = text})
            .ToDictionary(md => md.MessageId, md => md.Text);

        foreach (var message in messages)
        {
            message.Content = [.. message.Content, new() { LanguageCode = langTo, Text = messageDict[message.Id] }];
        }

        _context.Messages.UpdateRange(messages);

        await _context.SaveChangesAsync();

        return messages;
    }
    public IEnumerable<Message> GetMessages(IEnumerable<ObjectId> messageIdBunch) => _context.Messages.Where(m => messageIdBunch.Any(mid => mid == m.Id));

    private async Task<string> TranslateAndUpdateMessage(string langFrom, string langTo, Message message)
    {
        string translatedText = await _translatorService.TranslateText(langFrom, langTo, message.Content.First(c => c.IsOriginal).Text);
        ContentMessage contentMessage = new() { Text = translatedText, LanguageCode = langTo };
        message.Content = message.Content.Any(c => c.LanguageCode == langTo)
            ? [..message.Content.Select(c => c.LanguageCode == langTo ? contentMessage : c)]
            : [.. message.Content, contentMessage];

        _context.Messages.Update(message);

        return translatedText;
    }
}
