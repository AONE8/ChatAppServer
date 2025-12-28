using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

using ChatAppServer.Models.Dtos;
using ChatAppServer.Models.Dtos.Chat;
using ChatAppServer.Services.ChatService;
using ChatAppServer.Services.GroupService;
using ChatAppServer.Services.UserService;
using ChatAppServer.Services.MessageService;
using ChatAppServer.Services.UserPresenceService;

namespace ChatAppServer.Controllers;

[ApiController]
[Route("Api/[controller]")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService ;
    private readonly IUserService _userService;
    private readonly IMessageService _messageService;
    private readonly IGroupService _groupService;
    private readonly IUserPresenceService _userPresenceService;

    private ObjectId UserId => ObjectId.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

    public ChatController(IChatService chatService, 
                          IUserService userService, 
                          IMessageService messageService, 
                          IGroupService groupService, 
                          IUserPresenceService userPresenceService)
    {
        _chatService = chatService;
        _userService = userService;
        _messageService = messageService;
        _groupService = groupService;
        _userPresenceService = userPresenceService;
    }

    [HttpGet("{chatId:objectId}", Name = nameof(GetChat))]
    [ProducesResponseType<GetChatRespDto>(200)]
    [ProducesResponseType<JustMessageResponse>(404)]
    public async Task<IActionResult> GetChat(ObjectId chatId)
    {
        var chat = await _chatService.GetChatById(chatId);

        if (chat == null)
            return NotFound(new JustMessageResponse("Chat not found"));

        var currentUserId = UserId;
        bool isChatMember = _chatService.IsChatMember(chat, currentUserId);

        if (!isChatMember)
            return NotFound(new JustMessageResponse("Chat Not Found"));

        var currentUser = await _userService.GetUser(currentUserId);
        var currentUserProfile = await _userService.GetProfile(currentUserId);

        var messages = currentUserProfile!.IsShownOriginalText 
            ? await _chatService.GetOriginalMessages(chat) 
            : await _chatService.GetMessages(chat, currentUser!.Language);

        var users = await _chatService.GetUsers(chat);
        var group = await _groupService.GetGroupByChatId(chat.Id);

        string? chatName = group?.Name;
        string? profileId = group?.Id.ToString();
        bool? isOnline = null;
        bool isGroup = group is not null;

        var deletedUsers = isGroup ? await _chatService.GetDeletedUsers(chat) : [];

        if (!isGroup)
        {
            var otherUser = users.FirstOrDefault(u => u.Id != currentUserId.ToString());
            chatName = otherUser?.Name ?? string.Empty;
            profileId = otherUser?.Id.ToString() ?? string.Empty;
            isOnline = otherUser != null ? await _userPresenceService.IsUserOnline(otherUser.Id) : null;
        }

        var response = new GetChatRespDto
        {
            Name = chatName!,
            Users = users,
            DeletedUsers = deletedUsers,
            Messages = messages,
            ProfileId = profileId!,
            IsGroup = isGroup,
            IsOnline = isOnline
        };

        return Ok(response);
    }

    [HttpGet]
    [Produces<GetChatsResponse>]
    public async Task<IActionResult> GetChats() => Ok(new GetChatsResponse(await _chatService.GetChats(UserId)));
    
    [HttpPost(nameof(CreateSimpleChat))]
    [ProducesResponseType<CreateSimpleChatResponse>(201)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(409)]
    public async Task<IActionResult> CreateSimpleChat([FromBody] CreateChatReqDto chatReq)
    {
        var creatorId = UserId;

        var receiverId = ObjectId.Parse(chatReq.ReceiverId);

        if (creatorId == receiverId)
            return Conflict(new JustMessageResponse("You cannot create chat for yourself"));

        var chat = await _chatService.GetChatByUserIds([creatorId, receiverId]);

        if (chat != null)
            return Conflict(new JustMessageResponse("Chat already exists"));

        var newChat = await _chatService.CreateChat(creatorId, [receiverId]);

        if (newChat is null)
            return BadRequest(new JustMessageResponse("Failed to create chat."));

        return CreatedAtRoute(nameof(GetChat), new { chatId = newChat.Id.ToString() }, new CreateSimpleChatResponse( newChat.Id.ToString(), "Chat created successfully"));
    }

    [HttpGet("GetMessage/{messageId:objectId}")]
    [ProducesResponseType<GetMessageResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> GetMessage(ObjectId messageId)
    {
        var message = await _messageService.GetMessage(messageId);
        
        if (message is null || message.SenderId != UserId)
            return NotFound(new JustMessageResponse("Message not found"));

        string content = message.Content.First(c => c.IsOriginal).Text;

        return Ok(new GetMessageResponse(content, message.Id.ToString())); 
    }
}


