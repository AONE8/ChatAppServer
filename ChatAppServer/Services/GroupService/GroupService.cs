using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

using ChatAppServer.Data;
using ChatAppServer.Models;
using ChatAppServer.Services.FileService;
using ChatAppServer.Services.MessageService;
using ChatAppServer.Models.Dtos.Group;


namespace ChatAppServer.Services.GroupService;

public class GroupService : IGroupService
{
    private readonly IFileService _fileService;
    private readonly IMessageService _messageService;
    private readonly ChatAppDbContext _context;
    public GroupService(IFileService fileService, ChatAppDbContext context, IMessageService messageService)
    {
        _fileService = fileService;
        _context = context;
        _messageService = messageService;
    }

    public Task<Group?> GetGroupById(ObjectId groupId) => _context.Groups.FirstOrDefaultAsync(g => g.Id == groupId);
    public Task<Group?> GetGroupByChatId(ObjectId chatId) => _context.Groups.FirstOrDefaultAsync(g => g.ChatId == chatId);
    public Task<bool> AnyGroupAlias(string alias) => _context.Groups.AnyAsync(g => g.Alias == alias);
    public async Task<Group?> CreateGroup(string name, string? alias, ObjectId creatorId, string? avatarUrl, string? description, ObjectId chatId)
    {
        var group = new Group
        {
            Name = name,
            Alias = alias,
            AvatarUrl = avatarUrl,
            Description = description,
            ChatId = chatId,
            CreatorId = creatorId,
            CreatedAt = DateTime.UtcNow,
        };

        _context.Groups.Add(group);

        return await _context.SaveChangesAsync() > 0 ? group : null;
    }
    public async Task<Group?> UpdateGroup(Group group, string name, string? alias, string? description, string? avatarUrl)
    {
        if (!string.IsNullOrEmpty(group.AvatarUrl) 
            && !string.IsNullOrEmpty(avatarUrl) 
            && !await _fileService.RemoveImageAsync(group.AvatarUrl))
        {
            return null;
        }

        group.Name = name;
        group.Alias = alias ?? group.Alias;
        group.Description = description ?? group.Description;
        group.AvatarUrl = avatarUrl ?? group.AvatarUrl;
        group.UpdatedAt = DateTime.UtcNow;

        _context.Groups.Update(group);

        return await _context.SaveChangesAsync() > 0 ? group : null;
    }
    public async Task<bool> DeleteGroup(Group group)
    {
        const bool NotDeleted = false;

        if (!string.IsNullOrEmpty(group.AvatarUrl) && !await _fileService.RemoveImageAsync(group.AvatarUrl))
        {
            return NotDeleted;
        }

        var chat = await _context.Chats.FirstAsync(c => c.Id == group.ChatId);

        if (chat!.MessageIds is not null && chat!.MessageIds.Count != 0)
        {
            var messages = _messageService.GetMessages(chat.MessageIds);

            _context.Messages.RemoveRange(messages);
        }

        _context.Chats.Remove(chat);

        _context.Groups.Remove(group);

        return await _context.SaveChangesAsync() > 0;
    }
    public Task<bool> IsOwnerGroup(ObjectId userId, ObjectId groupId) => _context.Groups
        .Where(g => g.Id == groupId)
        .Select(g => g.CreatorId == userId)
        .FirstAsync();
    public Task<bool> IsAdminGroup(ObjectId userId, ObjectId groupId) => _context.Groups
        .Where(g => g.Id == groupId)
        .Select(g => g.AdminList.Contains(userId))
        .FirstAsync();
    public Task<bool> AddUsersToGroup(IEnumerable<ObjectId> userIdList, ObjectId groupId) => UpdateUsersList(groupId,
            (chat) => chat.UserIds.Intersect(userIdList).Count() == userIdList.Count(),
            (chat) => chat.UserIds.AddRange(userIdList));
    public Task<bool> RemoveUsersFromGroup(IEnumerable<ObjectId> userIdList, ObjectId groupId)
    {
        return UpdateUsersList(groupId, 
            (chat) => chat.UserIds.Intersect(userIdList).Count() - userIdList.Count() != 0, 
            (chat) => chat.UserIds.RemoveAll(uid => userIdList.Contains(uid)));
    }
    public async Task<bool> UpdateAdminList(IEnumerable<ObjectId> adminIdList, Group group)
    {
        var chat = _context.Chats.First(c => c.Id == group.ChatId);

        bool isValidUsers = adminIdList.All(aid => chat.UserIds.Contains(aid) && aid != group.CreatorId);

        if (!isValidUsers)
            return false;

        group.AdminList = [..adminIdList];

        _context.Groups.Update(group);

        int result = await _context.SaveChangesAsync();

        return result > 0;
    }
    public async Task<IEnumerable<DeleteGroupsDto>> DeleteGroupsByCreatorId(ObjectId creatorId)
    {
        var groups = await _context.Groups
            .Where(g => g.CreatorId == creatorId)
            .ToListAsync();

        if (!groups.Any()) return [];

        var chatIds = groups.Select(g => g.ChatId).ToList();
        var chats = await _context.Chats
            .Where(c => chatIds.Contains(c.Id))
            .ToListAsync();

        var deletedGroups = groups.Select(group =>
        {
            var chat = chats.FirstOrDefault(c => c.Id == group.ChatId);
            return new DeleteGroupsDto
            {
                ChatId = group.ChatId.ToString(),
                GroupId = group.Id.ToString(),
                UserIds = chat?.UserIds.Except([creatorId]).Select(uid => uid.ToString())
                          ?? [],
                AvatarUrl = group.AvatarUrl,
            };
        }).ToList();

        _context.Chats.RemoveRange(chats);
        _context.Groups.RemoveRange(groups);

        return deletedGroups;
    }

    public async Task<(IEnumerable<Group>, IEnumerable<Chat>)> GetGroupsIncludeUser(ObjectId userId)
    {
        var chats = await _context.Chats
                .Where(c => c.UserIds.Contains(userId))
                .ToListAsync();

        var chatIds = chats.Select(c => c.Id).ToList();

        var groups = await _context.Groups
            .Where(g => chatIds.Contains(g.ChatId))
            .ToListAsync();

        return (groups, chats);
    }

    private async Task<bool> UpdateUsersList(ObjectId groupId, Predicate<Chat> conditionPredicate, Action<Chat> chatAction)
    {
        var group = await _context.Groups.FirstAsync(g => g.Id == groupId);
        var chat = await _context.Chats.FirstAsync(c => c.Id == group.ChatId);

        if (conditionPredicate(chat))
            return false;

        chatAction(chat);
        chat.UpdatedAt = DateTime.UtcNow;
        _context.Chats.Update(chat);

        group.UpdatedAt = DateTime.UtcNow;
        _context.Groups.Update(group);

        int result = await _context.SaveChangesAsync();
        return result > 0;
    }
}
