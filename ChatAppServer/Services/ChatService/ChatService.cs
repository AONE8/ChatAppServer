using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;

using ChatAppServer.Data;
using ChatAppServer.Models;
using ChatAppServer.Models.Dtos.Chat;
using ChatAppServer.Services.GroupService;
using ChatAppServer.Services.MessageService;
using ChatAppServer.Services.UserPresenceService;
using ProfileModel = ChatAppServer.Models.Profile;
using ChatAppServer.Models.Dtos.Group;

namespace ChatAppServer.Services.ChatService;

public class ChatService : IChatService
{
    private readonly ChatAppDbContext _context;
    private readonly IMessageService _messageService;
    private readonly IGroupService _groupService;
    private readonly IUserPresenceService _userPresenceService;

    public ChatService(ChatAppDbContext context, IMessageService messageService, IGroupService groupService, IUserPresenceService userPresenceService)
    {
        _context = context;
        _messageService = messageService;
        _groupService = groupService;
        _userPresenceService = userPresenceService;
    }

    public async Task<List<ChatItemDto>> GetChats(ObjectId userId)
    {
       var chats = await _context.Chats
           .Where(c => c.UserIds != null && c.UserIds.Contains(userId))
           .ToListAsync();

        if (chats.Count == 0)
            return [];

        var allUserIdsInChats = chats.SelectMany(c => c.UserIds ?? []).Distinct().ToList();

        var allProfiles = await _context.Profiles
            .Where(p => allUserIdsInChats.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId.ToString(), p => p);

        var chatIds = chats.Select(c => c.Id).ToList();
        var chatGroupDict = await GetChatGroupDict(chatIds);

        var chatItemTasks = chats
            .Where(chat => !(chat.MessageIds is null && !chatGroupDict.TryGetValue(chat.Id.ToString(), out var _)))
            .Select(async chat =>
                {
                    var group = chatGroupDict.GetValueOrDefault(chat.Id.ToString());

                    string name, avatarUrl;
                    bool isRemoved = false;

                    if (group != null)
                    {
                        name = group.Name;
                        avatarUrl = group.AvatarUrl ?? string.Empty;
                    }
                    else
                    {
                        (name, avatarUrl, isRemoved) = await GetChatElements(chat, userId, allProfiles);
                    }

                    bool IsShownOriginalText = allProfiles[userId.ToString()].IsShownOriginalText;

                    ChatItemDto chatItem = await CreateChatItem(chat, userId, IsShownOriginalText, name, avatarUrl, isRemoved);

                    return chatItem;
                });

        return [..await Task.WhenAll(chatItemTasks)];
    }
    public Task<bool> IsChatMember(ObjectId chatId, ObjectId userId) => _context.Chats.Where(c => c.Id == chatId).Select(c => c.UserIds.Contains(userId)).FirstAsync();
    public bool IsChatMember(Chat chat, ObjectId userId) => chat.UserIds.Any(uid => uid == userId);
    public Task<Chat?> GetChatById(ObjectId chatId) => _context.Chats.FirstOrDefaultAsync(c => c.Id == chatId);
    public async Task<Chat?> GetChatByUserIds(IEnumerable<ObjectId> members)
    {
        var groupChatIds = await _context.Groups
            .Select(g => g.ChatId)
            .ToListAsync();

        return await _context.Chats
            .Where(c => c.UserIds == members)
            .FirstOrDefaultAsync(c => !groupChatIds.Contains(c.Id));
    }
    public async Task<List<MessageChatRecord>> GetMessages(Chat chat, string language)
    {
        chat.MessageIds ??= [];
        var messages = await _context.Messages
            .Where(m => chat.MessageIds.Contains(m.Id))
            .ToListAsync();

        if (messages.Count == 0)
        {
            return [];
        }

        var messageTextsForTranslating = messages.Where(m => !m.Content.Any(c => c.LanguageCode == language));

        IEnumerable<MessageChatRecord> messageChatRecords;

        if (!messageTextsForTranslating.Any())
        {
             messageChatRecords = messages
                   .Select(message =>
                   {
                       bool isUpdated = message.UpdatedAt is not null;
                       var messageText = message.Content.FirstOrDefault(c => c.LanguageCode == language)!.Text;
                       MessageChatRecord record = new(message.Id.ToString(), message.SenderId.ToString(), messageText, message.CreatedAt, isUpdated);
                       return record;
                   });
            return [.. messageChatRecords];
        }

        var translatedMessages = await _messageService.TranslateMessageBulk(language, messageTextsForTranslating);

        var translatedDict = translatedMessages.ToDictionary(m => m.Id, m => m.Content.First(c => c.LanguageCode == language).Text);

         messageChatRecords = messages
            .Select( message =>
            {
                bool isUpdated = message.UpdatedAt is not null;
                var messageText = message.Content.FirstOrDefault(c => c.LanguageCode == language)?.Text ?? translatedDict[message.Id];
                MessageChatRecord record = new(message.Id.ToString(), message.SenderId.ToString(), messageText, message.CreatedAt, isUpdated);
                return record;
            });

        return [.. messageChatRecords];
    }
    public async Task<List<UserChatRecord>> GetUsers(Chat chat)
    {
        chat.UserIds ??= [];
        var profileDict = await _context.Profiles
            .Where(p => chat.UserIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId.ToString(), p => p);
        
        return await GetUsers(chat, profileDict);
    }
    public async Task<List<UserChatRecord>> GetDeletedUsers(Chat chat)
    {
        var senderIdList = await _context.Messages
            .Where(m => chat.MessageIds != null && chat.MessageIds.Contains(m.Id))
            .Select(m => m.SenderId)
            .Distinct()
            .ToListAsync();

        var deletedUserIdList = senderIdList.Where(sid => !chat.UserIds.Contains(sid)).ToList();

        var deletedUsersProfiles = await _context.Profiles
            .Where(p => senderIdList.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId.ToString(), p => p);

        var deletedUsersDict = await _context.Users
            .Where(u => senderIdList.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id.ToString(), u => u);

        var deletedUserRecordTasks = deletedUserIdList.Select(async duid =>
            {
                var user = deletedUsersDict.GetValueOrDefault(duid.ToString());
                var profile = deletedUsersProfiles.GetValueOrDefault(duid.ToString());

                if (user == null || profile == null)
                    return new UserChatRecord(string.Empty, string.Empty, string.Empty, false);

                string id = user.Id.ToString();
                string name = user.Username ?? string.Empty;
                string? avatar = profile.IsShownAvatar ? user.AvatarUrl : null;
                bool? isOnline = await _userPresenceService.IsUserOnline(user.Id.ToString());

                return new UserChatRecord(id, name, avatar, isOnline);
            });

        return [..await Task.WhenAll(deletedUserRecordTasks)];
    }
    public async Task<Chat?> CreateChat(ObjectId creatorId, IEnumerable<ObjectId> userIdList)
    {
        var chat  = new Chat { UserIds = [creatorId, .. userIdList], CreatedAt = DateTime.UtcNow };

        _context.Chats.Add(chat);
        await _context.SaveChangesAsync();

        return chat;
    }
    public async Task DeleteChat(ObjectId chatId)
    {
        var chat = (await GetChatById(chatId))!;
        var messageIds = chat.MessageIds ?? [];
        var messages = _context.Messages.Where(m => messageIds.Contains(m.Id));

        _context.Messages.RemoveRange(messages);
        _context.Chats.Remove(chat);

        await _context.SaveChangesAsync();
    }
    public async Task<IEnumerable<UserGroupItemDto>> GetUsers(ObjectId groupId, ObjectId chatId)
    {
        var chatTask = _context.Chats.FirstAsync(c => c.Id == chatId);
        var groupTask = _context.Groups.FirstAsync(g => g.Id == groupId);

        await Task.WhenAll(chatTask, groupTask);

        var (chat, group) = (chatTask.Result, groupTask.Result);

        var profileDictTask = _context.Profiles
            .Where(p => chat.UserIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId.ToString(), p => p);

        var usersTask = _context.Users
                             .Where(u => chat.UserIds.Contains(u.Id))
                             .ToListAsync();

        await Task.WhenAll(profileDictTask, usersTask);

        var (profileDict, users) = (profileDictTask.Result, usersTask.Result);

        var userTasks = users.Select(async u => new UserGroupItemDto
        {
            Id = u.Id.ToString(),
            Name = u.Username,
            Alias = u.Alias,
            AvatarUrl = profileDict.ContainsKey(u.Id.ToString()) && profileDict[u.Id.ToString()].IsShownAvatar ? u.AvatarUrl : null,
            Role = u.Id == group.CreatorId ? GroupRoles.OWNER :
                   group.AdminList.Contains(u.Id) ? GroupRoles.ADMIN :
                   GroupRoles.USER,
            IsOnline = await _userPresenceService.IsUserOnline(u.Id.ToString())
        });

        return await Task.WhenAll(userTasks);
    }
    public async Task<List<MessageChatRecord>> GetOriginalMessages(Chat chat)
    {
        chat.MessageIds ??= [];
        var messages =  await _context.Messages
            .Where(m => chat.MessageIds.Contains(m.Id))
            .ToListAsync();

        var messageList = messages.Select(m =>
        {
            bool isUpdated = m.UpdatedAt is not null;
            var originalContent = m.Content.First(c => c.IsOriginal)!.Text;
            MessageChatRecord record = new(m.Id.ToString(), m.SenderId.ToString(), originalContent, m.CreatedAt, isUpdated);

            return record;
        });

        return [.. messageList];
    }
    public bool RemoveUserFromChats(ObjectId userId, IEnumerable<Chat> chats)
    {
        bool modified = false;

        foreach (var chat in chats)
        {
            if (chat.UserIds.Remove(userId))
            {
                _context.Chats.Update(chat);
                modified = true;
            }
        }

        return modified;
    }

    private Task<string> GetUserLanguage(ObjectId userId) => _context.Users
        .Where(u => u.Id == userId) 
        .Select(u => u.Language)    
        .FirstAsync();
    private async Task<(string name, string avatarUrl, bool isRemoved)> GetChatElements(Chat chat, ObjectId userId, Dictionary<string, ProfileModel> profileDict)
    {
        var users = await GetUsers(chat, profileDict);
        var otherUser = users.Count > 1 ? users.FirstOrDefault(u => u.Id != userId.ToString()) : null;
        string name = otherUser?.Name ?? string.Empty;
        string avatarUrl = otherUser == null
                   || !profileDict[otherUser.Id].IsShownAvatar
                   || otherUser.AvatarUrl == null ? string.Empty : otherUser.AvatarUrl;
        bool isRemoved = otherUser == null;

        return (name, avatarUrl, isRemoved);

    }
    private async Task<ChatItemDto> CreateChatItem(Chat chat, ObjectId userId, bool IsShownOriginalText, string name, string avatarUrl, bool isRemoved)
    {
        var lastMessage = await _context.Messages.Where(m => chat.MessageIds != null && chat.MessageIds.Contains(m.Id))
                .OrderByDescending(m => m.CreatedAt)
                .FirstOrDefaultAsync();

        string language = await GetUserLanguage(userId);

        string content = lastMessage == null
             ? string.Empty
             : IsShownOriginalText
             ? lastMessage.Content.First(c => c.IsOriginal).Text
             : lastMessage.Content.FirstOrDefault(c => c.LanguageCode == language)?.Text ?? await _messageService.TranslateText(lastMessage.Content.First().LanguageCode, language, lastMessage);

        var time = lastMessage?.CreatedAt ?? chat.CreatedAt;

        var chatItem = new ChatItemDto(chat.Id.ToString(), name, avatarUrl, content, time, isRemoved);

        return chatItem;
    }
    private async Task<List<UserChatRecord>> GetUsers(Chat chat, Dictionary<string, ProfileModel> profileDict)
    {
        var users = await _context.Users
            .Where(u => chat.UserIds.Contains(u.Id))
            .ToListAsync();

        var userRecordTasks = users.Select(async u =>
        {
            bool? isOnline = await _userPresenceService.IsUserOnline(u.Id.ToString());

            return new UserChatRecord(
                u.Id.ToString(),
                u.Username,
                profileDict.ContainsKey(u.Id.ToString()) && profileDict[u.Id.ToString()].IsShownAvatar ? u.AvatarUrl : null,
                isOnline
            );
        });

        return [.. await Task.WhenAll(userRecordTasks)];
    }
    private Task<Dictionary<string, Group>> GetChatGroupDict(List<ObjectId> chatIds) => _context.Groups
        .Where(g => chatIds.Contains(g.ChatId))
        .ToDictionaryAsync(g => g.ChatId.ToString(), g => g);
}

