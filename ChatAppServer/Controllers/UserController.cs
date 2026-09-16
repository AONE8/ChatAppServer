using ChatAppServer.Data;
using ChatAppServer.Hubs;
using ChatAppServer.Models.Dtos;
using ChatAppServer.Models.Dtos.User;
using ChatAppServer.Services.AuthService;
using ChatAppServer.Services.ChatService;
using ChatAppServer.Services.FileService;
using ChatAppServer.Services.GroupService;
using ChatAppServer.Services.UserPresenceService;
using ChatAppServer.Services.UserService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Bson;

namespace ChatAppServer.Controllers;

[ApiController]
[Route("Api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IFileService _fileService;
    private readonly IHubContext<ChatHub, IChatClientHub> _hubContext;
    private readonly IUserPresenceService _userPresenceService;
    private readonly IGroupService _groupService;
    private readonly IAuthService _authService;
    private readonly IChatService _chatService;
    private readonly ChatAppDbContext _context;

    private ObjectId GetUserId => ObjectId.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

    public UserController(IUserService userService, 
        IFileService fileService, 
        IHubContext<ChatHub, IChatClientHub> hubContext, 
        IUserPresenceService userPresenceService, 
        IGroupService groupService, 
        IAuthService authService,
        IChatService chatService,
        ChatAppDbContext context
        )
    {
        _userService = userService;
        _fileService = fileService;
        _hubContext = hubContext;
        _userPresenceService = userPresenceService;
        _groupService = groupService;
        _authService = authService;
        _chatService = chatService;
        _context = context;
    }

    [HttpGet("{userId:objectId}", Name = "GetUserById")]
    [ProducesResponseType<UserProfileDto>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(404)]
    [ProducesResponseType<JustMessageResponse>(409)]
    public async Task<IActionResult> GetUser(ObjectId userId)
    {
        var selfId = GetUserId;
        
        if (userId == selfId)
        {
            return Conflict(new JustMessageResponse("The same user"));
        }

        var user = await _userService.GetUser(userId);

        if (user is null)
            return NotFound(new JustMessageResponse("User not found"));

        var chatId = await _userService.GetRelatedChatId(selfId, user.Id);
        var profile = await _userService.GetProfile(user.Id);

        if (profile is null)
            return BadRequest(new JustMessageResponse("User not found"));

        bool? isOnline = await _userPresenceService.IsUserOnline(user.Id.ToString());

        UserProfileDto userProfile = new ()
        {
            Name = user.Username,
            Alias = user.Alias,
            PhoneNumber = profile.IsShownPhoneNumber ? user.PhoneNumber : null,
            Email = user.Email,
            Description = profile.IsShownDescription ? user.Description : null,
            AvatarUrl = profile.IsShownAvatar ? user.AvatarUrl : null,
            ChatId = chatId,
            IsOnline = isOnline
        };

        return Ok(new {User = userProfile });
    }

    [HttpGet]
    [ProducesResponseType<UserRespDto>(200)]
    [ProducesResponseType<JustMessageResponse>(404)]
    public async Task<IActionResult> GetUser()
    {
        var userId = GetUserId;

        var user = await _userService.GetUser(userId);

        if (user is null)
            return NotFound(new JustMessageResponse("User not found"));

        var profile = (await _userService.GetProfile(userId))!;

        var contacts = _userService.GetContacts(user.Contacts);

        bool? isOnline = await _userPresenceService.IsUserOnline(user.Id.ToString());

        var userRespDto = new UserRespDto
        {
            Profile = new(user.Username, user.Alias, user.AvatarUrl, user.Email, user.Language, user.PhoneNumber, user.Description, isOnline, contacts),

            UiSettings = new(profile.IsShownActivityStatus,
                             profile.IsShownPhoneNumber,
                             profile.IsShownDescription,
                             profile.IsShownAvatar,
                             profile.IsShownOriginalText,
                             profile.IsTranslatedDocs,
                             profile.IsDarkMode
                            )
        };

        return Ok(userRespDto);
    }

    [HttpGet(nameof(SearchUser))]
    [ProducesResponseType<SearchUserResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(404)]
    public async Task<IActionResult> SearchUser([FromQuery] SearchUserDto searchUserDto)
    {
        var(username, alias) = searchUserDto;
        List<ContactDto> users;

        if (!string.IsNullOrEmpty(username))
        {
            users = await _userService.SearchUsersByName(username);

            return users.Count > 0
                ? Ok(new SearchUserResponse(users))
                : NotFound(new JustMessageResponse("No users found with the specified name"));
        }

        if (!string.IsNullOrEmpty(alias))
        {
            users = await _userService.SearchUserByAlias(alias);
            return users.Count > 0
                ? Ok(new SearchUserResponse(users))
                : NotFound(new JustMessageResponse("No users found with the specified alias"));
        }

        return BadRequest(new JustMessageResponse("No provided user name or alias"));
    }

    [HttpPost(nameof(SearchUser))]
    [ProducesResponseType<SearchUserResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(404)]
    public async Task<IActionResult> SearchUserWithException([FromBody] SearchUserBodyDto body, [FromQuery] SearchUserDto searchUserDto)
    {
        var (username, alias) = searchUserDto;
        List<ContactDto> users;

        if (!string.IsNullOrEmpty(username))
        {
            users = await _userService.SearchUsersByName(username, body.Exceptions);

            return users.Count > 0
                ? Ok(new SearchUserResponse(users))
                : NotFound(new JustMessageResponse("No users found with the specified name"));
        }

        if (!string.IsNullOrEmpty(alias))
        {
            users = await _userService.SearchUserByAlias(alias, body.Exceptions);

            return users.Count > 0
                ? Ok(new SearchUserResponse(users))
                : NotFound(new JustMessageResponse("No users found with the specified alias"));
        }

        return BadRequest(new JustMessageResponse("No provided user name or alias"));
    }

    [HttpPost(nameof(ConfirmDeleting))]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> ConfirmDeleting([FromBody] ConfirmDeletingUserDto confirmDeleting)
    {
        var userId = GetUserId;
        var user = (await _userService.GetUser(userId))!;
        var userAvatarUrl = user.AvatarUrl;

        if (!_authService.VerifyPassword(confirmDeleting.Password, user.Password, user.PasswordSalt))
            return BadRequest(new JustMessageResponse("User not confirmed"));

        var deletedGroups = await _groupService.DeleteGroupsByCreatorId(userId);

        if (!await _userService.DeleteUser(userId))
            return BadRequest(new JustMessageResponse("User not deleted"));

        var (groups, chats) = await _groupService.GetGroupsIncludeUser(user.Id);

        if (!_chatService.RemoveUserFromChats(userId, chats))
        {
            return BadRequest(new JustMessageResponse("User not deleted from groups"));
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            return BadRequest(new JustMessageResponse("User not deleted"));
        }

        if (!string.IsNullOrEmpty(userAvatarUrl))  await _fileService.RemoveImageAsync(userAvatarUrl);

        var deleteGroupHubTask = deletedGroups.Select(dg => _hubContext.Clients.Users(dg.UserIds).DeleteGroup(dg.GroupId, dg.ChatId));

        await _hubContext.Clients.All.DeleteUser(userId.ToString());

        await Task.WhenAll(deleteGroupHubTask);

        var removeUserFromGroupTask = groups.Select(async group =>
        {
            var chat = chats.First(c => c.Id == group.ChatId);
            string[] userIds = [.. chat.UserIds.Select(uid => uid.ToString())];

            await _hubContext.Clients.Users(userIds).RemoveUserFromGroup(userId.ToString(), group.Id.ToString(), chat.Id.ToString());
        });
        
        await Task.WhenAll(removeUserFromGroupTask);

        var deletedImageTasks = deletedGroups
            .Where(g => !string.IsNullOrEmpty(g.AvatarUrl))
            .Select(g => _fileService.RemoveImageAsync(g.AvatarUrl!));

        await Task.WhenAll(deletedImageTasks);

        return NoContent();
    }

    [HttpPost(nameof(AddContact))]
    [ProducesResponseType<AddContactResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> AddContact([FromBody] AddContactDto addContactDto)
    {
        var userId = GetUserId;
        var contactId = addContactDto.ContactId;

        var contacts = await _userService.AddContact(userId, ObjectId.Parse(contactId));

        if (!contacts.Any())
            return BadRequest(new JustMessageResponse("Failed to add contact"));

        return Ok(new AddContactResponse("Contact added successfully", contacts));
    }

    [HttpDelete("RemoveContact/{contactId:objectId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> RemoveContact(ObjectId contactId)
    {
        var userId = GetUserId;

        if(!await _userService.RemoveContact(userId, contactId))
            return BadRequest(new JustMessageResponse("Failed to remove contact"));

        return NoContent();
    }

    [HttpPut(nameof(UpdateLanguage))]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> UpdateLanguage([FromBody] UpdLangDto dto )
    {
        var userId = GetUserId;

        if (!await _userService.UpdateUser(userId, dto))
            return BadRequest(new JustMessageResponse("Language not updated"));
        
        return NoContent();
    }

    [HttpPut(nameof(UpdateAvatar))]
    [ProducesResponseType<UpdateAvatarResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> UpdateAvatar([FromForm] UpdateAvatarDto body)
    {
        if (body.Avatar is null)
            return BadRequest(new {Message = "Avatar not updated"});

        var userId = GetUserId;

        var user = await _userService.GetUser(userId);

        if (user is null)
            return NotFound(new JustMessageResponse("User not found"));

        string? imageUrl =  await _fileService.UploadImageAsync(body.Avatar);

        if (string.IsNullOrWhiteSpace(imageUrl))
            return BadRequest(new JustMessageResponse("Avatar upload failed"));

        if(user.AvatarUrl is not null && !await _fileService.RemoveImageAsync(user.AvatarUrl))
        {
            return BadRequest(new JustMessageResponse("User's avatar not updated"));
        }

        user.AvatarUrl = imageUrl;

        if(!await _userService.UpdateUser(user))
        {
            return BadRequest(new JustMessageResponse("Avatar not updated"));
        }

        var profile = await _userService.GetProfile(user.Id);

        if (profile is null)
            return BadRequest(new JustMessageResponse("User profile not found"));

        string? avatarUrl = profile.IsShownAvatar ? user.AvatarUrl : null;

        await _hubContext.Clients.All.UpdateUserAvatar(avatarUrl, user.Id.ToString());

        return Ok(new UpdateAvatarResponse("Avatar updated successfully", user.AvatarUrl));
    }
}




