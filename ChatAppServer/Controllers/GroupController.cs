using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Bson;

using ChatAppServer.Hubs;
using ChatAppServer.Models.Dtos;
using ChatAppServer.Models.Dtos.Group;
using ChatAppServer.Services.ChatService;
using ChatAppServer.Services.GroupService;
using ChatAppServer.Services.UserService;
using ChatAppServer.Services.FileService;
using ChatAppServer.Services.MemoryDbService;

namespace ChatAppServer.Controllers;

[Authorize]
[ApiController]
[Route("Api/[controller]")]
public sealed class GroupController : ControllerBase
{
    private readonly IFileService _fileService;
    private readonly IChatService _chatService;
    private readonly IGroupService _groupService;
    private readonly IUserService _userService;
    private readonly IMemoryDbService _memoryDbService;
    private readonly IHubContext<ChatHub, IChatClientHub> _hubContext;

    private ObjectId UserId => ObjectId.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

    public GroupController(
        IFileService fileService, 
        IChatService chatService, 
        IGroupService groupService, 
        IUserService userService, 
        IHubContext<ChatHub, IChatClientHub> hubContext, 
        IMemoryDbService memoryDbService)
    {
        _fileService = fileService;
        _chatService = chatService;
        _groupService = groupService;
        _hubContext = hubContext;
        _userService = userService;
        _memoryDbService = memoryDbService;
    }

    [HttpGet("{groupId:objectId}", Name = nameof(GetGroup))]
    [ProducesResponseType<GetGroupResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(404)]
    public async Task<IActionResult> GetGroup(ObjectId groupId)
    {
        var group = await _groupService.GetGroupById(groupId);

        if (group is null)
        {
            return NotFound(new JustMessageResponse("Group not found"));
        }

        var userId = UserId;

        bool isGroupMember = await _chatService.IsChatMember(group.ChatId, userId);

        if (!isGroupMember)
        {
            return NotFound(new JustMessageResponse("Group not found"));
        }

        var members = await _chatService.GetUsers(groupId, group.ChatId);

        return Ok(new GetGroupResponse(group.Name, group.Description, group.Alias,  group.AvatarUrl, members, group.ChatId.ToString()));
    }

    [HttpPost]
    [ProducesResponseType<CreateGroupResponse>(201)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(409)]
    public async Task<IActionResult> CreateGroup([FromForm] CreateGroupReqDto groupReq)
    {
        var creatorId = UserId;

        var chat = await _chatService.CreateChat(creatorId, groupReq.Users.Select(u => ObjectId.Parse(u)));

        if (!string.IsNullOrEmpty(groupReq.GroupAlias) && await _groupService.AnyGroupAlias(groupReq.GroupAlias))
            return Conflict(new JustMessageResponse("Group already exist"));

        if (chat is null)
            return BadRequest(new JustMessageResponse("Group Chat not created"));

        string? imageUrl = groupReq.GroupAvatar is not null
                                        ? await _fileService.UploadImageAsync(groupReq.GroupAvatar)
                                        : null;

        /* if (groupReq.GroupAvatar != null)
        {
            var relativeUrl = await _fileService.ImageUploadAsync(groupReq.GroupAvatar);
            imageUrl = $"{Request.Scheme}://{Request.Host}{relativeUrl}";
        } */

        var group = await _groupService.CreateGroup(groupReq.GroupName,
                                                    groupReq.GroupAlias,
                                                    creatorId,
                                                    imageUrl,
                                                    groupReq.GroupDescription,
                                                    chat.Id
                                                    );

        if (group is null)
        {
            await _chatService.DeleteChat(chat.Id);
            return BadRequest(new JustMessageResponse("Group not created"));
        }

        await _hubContext.Clients
                            .Users([creatorId.ToString(), .. groupReq.Users])
                            .ReceiveNewGroup(group.Name, chat.CreatedAt, chat.Id.ToString(), group.AvatarUrl);


        return CreatedAtRoute(nameof(GetGroup), new { groupId = group.Id.ToString() }, new CreateGroupResponse("Group created successfully", group.Id.ToString()));
    }

    [HttpPut("{groupId:objectId}")]
    [ProducesResponseType<JustMessageResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(404)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> UpdateGroup([FromRoute] ObjectId groupId, [FromForm] UpdateGroupDto body)
    {
        var userId = UserId;

        var group = await _groupService.GetGroupById(groupId);

        if (group == null)
            return NotFound(new JustMessageResponse("Group not found"));

        var(isAdmin, isOwner) = (await _groupService.IsAdminGroup(userId, group.Id), await _groupService.IsOwnerGroup(userId, group.Id));

        if (!isAdmin && !isOwner)
            return Forbid("Admins or owners can add users to group");

        string? imageUrl = body.Avatar is not null
                                    ? await _fileService.UploadImageAsync(body.Avatar)
                                    : group.AvatarUrl;

        var updatedGroup = await _groupService.UpdateGroup(group, body.Name, body.Alias, body.Description, imageUrl);

        if (updatedGroup == null)
            return BadRequest(new JustMessageResponse("Failed to update group"));

        var chat = await _chatService.GetChatById(group.ChatId);

        await _hubContext
                .Clients
                .Users(chat!.UserIds.Select(uid => uid.ToString()))
                .ReceiveUpdatedGroupData(
                            groupId.ToString(),
                            chat.Id.ToString(),
                            updatedGroup.Name,
                            updatedGroup.Alias,
                            updatedGroup.Description,
                            updatedGroup.AvatarUrl);

        return Ok(new JustMessageResponse("Group updated successfully!"));
    }

    [HttpDelete("{groupId:objectId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(404)]
    public async Task<IActionResult> DeleteGroup(ObjectId groupId, [FromQuery] string groupName)
    {
        var group = await _groupService.GetGroupById(groupId);

        if (group is null || !string.Equals(group.Name, groupName))
            return NotFound(new JustMessageResponse("Group not found"));

        var chat = (await _chatService.GetChatById(group.ChatId))!;
        var userIdList = chat.UserIds.Select(uid => uid.ToString());

        if (!await _groupService.DeleteGroup(group))
            return BadRequest(new JustMessageResponse("Group not deleted"));

        await _hubContext.Clients.Users(userIdList)
                            .DeleteGroup(group.Id.ToString(), group.ChatId.ToString());

        return NoContent();
    }

    [HttpPost(nameof(AddUsersToGroup))]
    [ProducesResponseType(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> AddUsersToGroup([FromBody] AddRemoveUsersToGroupDto body)
    {
        var user = await _userService.GetUser(UserId);
        var group = await _groupService.GetGroupById(ObjectId.Parse(body.GroupId));

        if (user is null || group is null)
            return Unauthorized(new JustMessageResponse("User not found"));

        if (body.UserIdList.Length == 0)
            return BadRequest(new JustMessageResponse("No user to add"));

        var (isAdmin, isOwner) = (await _groupService.IsAdminGroup(user.Id, group.Id), await _groupService.IsOwnerGroup(user.Id, group.Id));

        if (!isAdmin && !isOwner)
            return Forbid("Admins Or Owners Can Add Users To Group");

        if (!await _groupService.AddUsersToGroup(body.UserIdList.Select(u => ObjectId.Parse(u)), ObjectId.Parse(body.GroupId)))
            return BadRequest(new JustMessageResponse("User Not Added"));

        var users = await _chatService.GetUsers(ObjectId.Parse(body.GroupId), group.ChatId);

        await Task.WhenAll(_hubContext.Clients
            .Users(users.Select(u => u.Id))
            .ReceiveAddedUsersInGroup(users, group.Id.ToString(), group.ChatId.ToString()),
        _hubContext.Clients
            .Users(body.UserIdList)
            .UpdateChatListBox());

        return Ok();
    }

    [HttpPost(nameof(RemoveUsersFromGroup))]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> RemoveUsersFromGroup([FromBody] AddRemoveUsersToGroupDto body)
    {
        var user = await _userService.GetUser(UserId);
        var group = await _groupService.GetGroupById(ObjectId.Parse(body.GroupId));

        if (user is null || group is null)
            return Unauthorized(new JustMessageResponse("User Not Found"));

        if (body.UserIdList.Length == 0)
            return BadRequest(new JustMessageResponse("No Users To Remove"));

        var (isAdmin, isOwner) = (await _groupService.IsAdminGroup(user.Id, group.Id), await _groupService.IsOwnerGroup(user.Id, group.Id));

        if (!isAdmin && !isOwner)
            return Forbid("Admins Or Owners Can Remove Users To Group");

        if (!await _groupService.RemoveUsersFromGroup(body.UserIdList.Select(u => ObjectId.Parse(u)), ObjectId.Parse(body.GroupId)))
        {
            return BadRequest(new JustMessageResponse("User Not Removed"));
        }

        var userIdList = ( await _chatService.GetChatById(group.ChatId))!.UserIds;

        await Task.WhenAll(_hubContext.Clients
            .Users(userIdList.Select(u => u.ToString()))
            .RemoveUsersFromGroup(body.UserIdList, group.Id.ToString(), group.ChatId.ToString()),
            _hubContext.Clients
            .Users(body.UserIdList)
            .RemoveFromChatAndGroup(group.ChatId.ToString(), group.Id.ToString()));

        return NoContent();
    }

    [HttpPost(nameof(AddToAdminList))]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(401)]
    [ProducesResponseType(403)]
    public  Task<IActionResult> AddToAdminList([FromBody] AddToAdminListDto body) => 
        UpdateAdminListInternal(
            body.GroupId,
            [body.User],
            (current, toAdd) => current.Concat(toAdd).Distinct().ToList()
        );


    [HttpDelete(nameof(RemoveFromAdminList))]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    [ProducesResponseType<JustMessageResponse>(401)]
    [ProducesResponseType(403)]
    public Task<IActionResult> RemoveFromAdminList([FromQuery] RemoveFromAdminListDto body) => 
        UpdateAdminListInternal(
            body.GroupId,
            body.Admins,
            (current, toRemove) => current.Where(aid => !toRemove.Contains(aid)).ToList()
        );

    private async Task<IActionResult> UpdateAdminListInternal(string groupId, string[] userList, Func<IEnumerable<ObjectId>, IEnumerable<ObjectId>, IEnumerable<ObjectId>> updateFunc)
    {
        var user = await _userService.GetUser(UserId);
        var group = await _groupService.GetGroupById(ObjectId.Parse(groupId));

        if (user is null || group is null)
            return Unauthorized(new JustMessageResponse("User not found"));

        if (userList.Length == 0)
            return BadRequest(new JustMessageResponse("No user present"));

        var isOwner = await _groupService.IsOwnerGroup(user.Id, group.Id);

        if (!isOwner)
            return Forbid("Only owners can manage an admin list");

        var newAdminList = updateFunc(group.AdminList, userList.Select(u => ObjectId.Parse(u)));

        if (!await _groupService.UpdateAdminList(newAdminList, group))
            return BadRequest(new JustMessageResponse("Admin List Not Updated"));

        var admins = newAdminList.Select(aid => aid.ToString())!;

        if (!_memoryDbService.TryGetConnection(group.ChatId.ToString(), out var connectionIds))
        {
            var chat = (await _chatService.GetChatById(group.ChatId))!;
            connectionIds = chat.UserIds.Select(uid => uid.ToString()).ToHashSet();
        }

        await _hubContext.Clients.Users(connectionIds)
            .ReceiveUpdatedAdminList(admins, group.Id.ToString());

        return NoContent();
    }
}

