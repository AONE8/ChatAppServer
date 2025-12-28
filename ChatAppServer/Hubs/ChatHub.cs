using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Bson;
using System.Collections.Frozen;

using ChatAppServer.Data;
using ChatAppServer.Models;
using ChatAppServer.Services.UserService;
using ChatAppServer.Services.MessageService;
using ChatAppServer.Services.MemoryDbService;
using ChatAppServer.Services.UserPresenceService;
using ChatAppServer.Services.ChatService;
using ChatAppServer.Services.GroupService;
using ChatAppServer.Models.Dtos.Chat;
using ChatAppServer.Models.Dtos.Message;

namespace ChatAppServer.Hubs;

[Authorize]
public sealed class ChatHub : Hub<IChatClientHub>
{
    private readonly ChatAppDbContext _context;
    private readonly IMessageService _messageService;
    private readonly IUserService _userService;
    private readonly IMemoryDbService _memoryDbService;
    private readonly IUserPresenceService _userPresenceService;
    private readonly IChatService _chatService;
    private readonly IGroupService _groupService;
    private const bool USER_ONLINE = true;

    public ChatHub(ChatAppDbContext context, 
        IMessageService messageService, 
        IUserService userService, 
        IMemoryDbService memoryDbService, 
        IUserPresenceService userPresenceService,
        IChatService chatService,
        IGroupService groupService)
    {
        _context = context;
        _messageService = messageService;
        _userService = userService;
        _memoryDbService = memoryDbService;
        _userPresenceService = userPresenceService;
        _chatService = chatService;
        _groupService = groupService;
    }

    public async Task<bool> SendMessage(string chatId, string content)
    {
        var creatorId = Context.UserIdentifier;
        var chat = await _chatService.GetChatById(ObjectId.Parse(chatId));
        var creator = await _userService.GetUser(ObjectId.Parse(creatorId));

        if (chat == null || creator == null)
        {
            throw new HubException("Failed sending message");
        }


        if (!chat.UserIds.Contains(creator.Id))
            throw new HubException("Chat not found");

        var isMessageBoxEmpty = chat.MessageIds is null || chat.MessageIds.Count == 0;

        var newMessage = await _messageService.CreateMessage(chat, content, creator) ?? throw new HubException("Failed sending message");
        var chatUsers = await _userService.GetUsers(chat.UserIds);


        _memoryDbService.TrySetConnection(chatId, [.. chat.UserIds.Select(ui => ui.ToString())]);

        var message = new SendMessageRespDto
        {
            CreatedAt = newMessage.CreatedAt,
            UpdatedAt = newMessage.UpdatedAt,
            ChatId = newMessage.ChatId.ToString(),
            Id = newMessage.Id.ToString(),
            IsRead = newMessage.IsRead,
            SenderId = newMessage.SenderId.ToString()
        };

        bool isGroup = await _groupService.GetGroupByChatId(chat.Id) != null;
        
        if (isGroup)
        {
           await SendMessageToGroup(chatUsers, newMessage, creator, message);
        }
        else
        {
           await SendMessageToChat(chatUsers, newMessage, creator, message, chat, isMessageBoxEmpty);
        }

        return true;
    }
    public async Task<bool> UpdateMessage(string messageId, string content)
    {
        var message = await _messageService.GetMessage(ObjectId.Parse(messageId)) ?? throw new HubException("Updating message failed");
        var chat = await _chatService.GetChatById(message.ChatId);

        var userIds = chat!.UserIds;

        var userId = Context.UserIdentifier;

        if (userId != message.SenderId.ToString())
            throw new HubException("Update message forbidden");

        var updatedMessage = await _messageService.UpdateMessage(message, content) ?? throw new HubException("Updating message failed");

        FrozenDictionary<string, string> contentMap = updatedMessage.Content.ToFrozenDictionary(c => c.LanguageCode, c => c.Text);
        var users = await _userService.GetUsers(userIds);
        bool isUpdated = message.UpdatedAt == null;

        await Task.WhenAll(users.Select(u => Clients.User(u.Id.ToString())
                .ReceiveUpdatingResult(message.Id.ToString(), contentMap[u.Language], message.ChatId.ToString(), isUpdated)));

        return updatedMessage is not null;
    }
    public async Task<bool> DeleteMessage(string messageId)
    {
        Message message = await _messageService.GetMessage(ObjectId.Parse(messageId)) ?? throw new HubException("Deleting message failed");
        var chat = await _chatService.GetChatById(message.ChatId);

        var userId = Context.UserIdentifier;

        if (userId != message.SenderId.ToString())
            throw new HubException("Delete message forbidden");

        bool isDeleted = await _messageService.DeleteMessage(message);

        if (isDeleted)
        {
          await Clients
                .Users(chat!.UserIds.Select(uid => uid.ToString()))
                .ReceiveDeletingResult(message.Id.ToString(), message.ChatId.ToString());
        }

        return isDeleted;
    }
    public  Task<bool> UpdateShowingPhoneNumber() => UpdateProfileProperty("IsShownPhoneNumber");
    public Task<bool> UpdateShowingActivityStatus() => UpdateProfileProperty("IsShownActivityStatus");
    public Task<bool> UpdateShowingDescription() => UpdateProfileProperty("IsShownDescription");
    public Task<bool> UpdateShowingAvatar() => UpdateProfileProperty("IsShownAvatar");
    public Task<bool> UpdateShowingOriginalText() => UpdateProfileProperty("IsShownOriginalText");
    public Task<bool> UpdateTranslatedDocs() => UpdateProfileProperty("IsTranslatedDocs");
    public Task<bool> UpdateDarkMode() => UpdateProfileProperty("IsDarkMode");
    public Task<bool> UpdateUserName(string username) => UpdateUserProperty("Username", username, "UpdateUserName");
    public Task<bool> UpdateAlias(string alias) => UpdateUserProperty("Alias", alias, "UpdateUserAlias");
    public Task<bool> UpdateEmail(string email) => UpdateUserProperty("Email", email, "UpdateUserEmail");
    public Task<bool> UpdatePhoneNumber(string phoneNumber) => UpdateUserProperty("PhoneNumber", phoneNumber, "UpdateUserPhoneNumber");
    public Task<bool> UpdateDescription(string description) => UpdateUserProperty("Description", description, "UpdateUserDescription");

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;

        if (!string.IsNullOrEmpty(userId))
        {
            try
            {
                _userPresenceService.SetOnline(userId, Context.ConnectionId);
                await NotifyUserStatusChange(userId, USER_ONLINE);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting user online: {ex.Message}");
            }
        }

        await base.OnConnectedAsync();
    }
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;

        if (!string.IsNullOrEmpty(userId))
        {
            try
            {
                _userPresenceService.SetOffline(userId);

                await NotifyUserStatusChange(userId, !USER_ONLINE);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting user offline: {ex.Message}");
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    private async Task<bool> UpdateProfileProperty(string propertyName)
    {
        try
        {
            var userId = Context.UserIdentifier!;
            var profile = await _userService.GetProfile(ObjectId.Parse(userId));

            if (profile is null)
                return false;

            var property = profile.GetType().GetProperty(propertyName);

            var currentValue = (bool)property!.GetValue(profile)!;

            property!.SetValue(profile, !currentValue);

            _context.Profiles.Update(profile);
            var result = await _context.SaveChangesAsync() > 0;

            if (result)
            {
                await Clients.All.UpdateUiSettings(userId);
            }

            return result;
        }
        catch (Exception)
        {
            throw new HubException($"Failed updating {propertyName}");
        }

    }
    private async Task<bool> UpdateUserProperty(string propertyName, string value, string updateEvent)
    {
        try
        {
            var clientProxy = Clients.Others;
            string userId = Context.UserIdentifier!;
            string errorMessage = $"Failed updating {propertyName}";

            if (!ObjectId.TryParse(userId, out var userIdObj))
                throw new HubException(errorMessage);

            var method = typeof(IChatClientHub).GetMethod(updateEvent) ?? throw new HubException($"Method '{updateEvent}' not found on IChatClientHub.");
            var user = await _userService.GetUser(userIdObj) ?? throw new HubException(errorMessage);

            var property = user.GetType().GetProperty(propertyName);

            property!.SetValue(user, value);

            var argument = property?.GetValue(user);

            var isUserUpdated = await _userService.UpdateUser(user);

            if (isUserUpdated && argument is not null)
            {
                var taskObj = method.Invoke(clientProxy, [argument]);
                if (taskObj is Task task)
                    await task;
            }

            return isUserUpdated;
        } catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    private async Task SendMessageToChat(List<User> users,
    Message newMessage,
    User creator,
    SendMessageRespDto messageResp,
    Chat chat,
    bool isMessageBoxEmpty)
    {
        foreach (var user in users)
        {
            ChatListItemDto? chatItem = null;

            if (isMessageBoxEmpty)
            {
                User otherUser = users.FirstOrDefault(u => u.Id != user.Id) ?? user;

                var otherProfile = await _userService.GetProfile(otherUser.Id);

                var avatarUrl = (otherUser.AvatarUrl != null && (otherProfile?.IsShownAvatar ?? true))
                                ? otherUser.AvatarUrl
                                : string.Empty;

                chatItem = new ChatListItemDto
                {
                    Id = chat.Id.ToString(),
                    Name = otherUser.Username ?? "Unknown",
                    AvatarUrl = avatarUrl,
                };
            }

            var message = await GetMessageText(newMessage, user, creator, messageResp);
            if (message == null) continue;

            await Clients.User(user.Id.ToString()).ReceiveMessage(message, chatItem);
        }
    }

    private async Task SendMessageToGroup(List<User> users, Message newMessage, User creator, SendMessageRespDto messageResp)
    {
        foreach (var u in users)
        {
            var message = await GetMessageText(newMessage, u, creator, messageResp);

            if (message == null) continue;

            await Clients.User(u.Id.ToString()).ReceiveMessage(message);
        }
    }
    private async Task<SendMessageRespDto> GetMessageText(Message newMessage, User user, User creator, SendMessageRespDto message)
    {
        var messageText = newMessage.Content.FirstOrDefault(c => c.LanguageCode == user.Language)?.Text;

        if (string.IsNullOrEmpty(messageText))
        {
            messageText = await _messageService.TranslateText(creator.Language, user.Language, newMessage);
        }

        message.Content = messageText;

        return message;
    }
    private async Task NotifyUserStatusChange(string userId, bool activeStatus)
    {
        try
        {
            var profile = await _userService.GetProfile(ObjectId.Parse(userId)) ?? throw new Exception("Failed getting profile");

            if (profile.IsShownActivityStatus == false)
                await Clients.Others.UpdateUiSettings(userId);
            else
                await Clients.Others.GetUserActiveStatus(userId, activeStatus);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error notifying user status change: {ex.Message}");
            throw;
        }
    }

}