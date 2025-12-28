using MongoDB.Bson;
using Microsoft.EntityFrameworkCore;

using ChatAppServer.Controllers;
using ChatAppServer.Data;
using ChatAppServer.Models;
using ProfileModel = ChatAppServer.Models.Profile;
using ChatAppServer.Models.Dtos.User;

namespace ChatAppServer.Services.UserService;

public class UserService : IUserService
{
    private readonly IConfiguration _config;
    private readonly ChatAppDbContext _context;

    public UserService(IConfiguration config, ChatAppDbContext context)
    {
        _config = config;
        _context = context;
    }

    public Task<User?> GetUser(ObjectId userId) => _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
    public Task<List<User>> GetUsers(List<ObjectId> userIdList) => _context.Users.Where(u => userIdList.Contains(u.Id)).ToListAsync();
    public Task<ProfileModel?> GetProfile(ObjectId userId) => _context.Profiles.FirstOrDefaultAsync(p => p.UserId == userId);
    public async Task<string> GetRelatedChatId(ObjectId selfId, ObjectId userId)
    {
        bool[] usersExistance = await Task.WhenAll(IsUserExisting(selfId), IsUserExisting(userId));

        if (usersExistance.Any(ue => !ue))
            return string.Empty;

        List<ObjectId> chatIdList = await _context.Chats
            .Where(c => c.UserIds.Count == 2
                        && c.UserIds.Contains(selfId)
                        && c.UserIds.Contains(userId))
            .Select(c => c.Id)
            .ToListAsync();

        List<ObjectId> groupChatIdList = await _context.Groups
            .Where(g => chatIdList.Contains(g.ChatId))
            .Select(g => g.ChatId)
            .ToListAsync();

        string chatId = chatIdList
            .Except(groupChatIdList)
            .Select(cid => cid.ToString())
            .FirstOrDefault() ?? string.Empty;

        return chatId;
    }
    public Task<List<ContactDto>> SearchUsersByName(string userName) => _context.Users
            .Where(u => u.Username.Contains(userName, StringComparison.CurrentCultureIgnoreCase))
            .Select(u => new ContactDto { Id = u.Id.ToString(), Name = u.Username, Alias = u.Alias, AvatarUrl = u.AvatarUrl })
            .ToListAsync();
    public Task<List<ContactDto>> SearchUserByAlias(string alias) => _context.Users
            .Where(u => u.Alias != null && u.Alias.ToLower().Contains(alias.ToLower()))
            .Select(u => new ContactDto { Id = u.Id.ToString(), Name = u.Username, Alias = u.Alias, AvatarUrl = u.AvatarUrl })
            .ToListAsync();
    public Task<List<ContactDto>> SearchUsersByName(string userName, string[] exceptions) => _context.Users
            .Where(u => u.Username.Contains(userName, StringComparison.CurrentCultureIgnoreCase) && !exceptions.Contains(u.Id.ToString()))
            .Select(u => new ContactDto { Id = u.Id.ToString(), Name = u.Username, Alias = u.Alias, AvatarUrl = u.AvatarUrl })
            .ToListAsync();
    public Task<List<ContactDto>> SearchUserByAlias(string alias, string[] exceptions) => _context.Users
            .Where(u => u.Alias != null && u.Alias.Contains(alias, StringComparison.CurrentCultureIgnoreCase) && !exceptions.Contains(u.Id.ToString()))
            .Select(u => new ContactDto { Id = u.Id.ToString(), Name = u.Username, Alias = u.Alias, AvatarUrl = u.AvatarUrl })
            .ToListAsync();
    public async Task<bool> DeleteUser(ObjectId userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        var profile = await _context.Profiles.FirstOrDefaultAsync(p => p.UserId == userId);

        if (user == null || profile == null)
        {
            return false;
        }

        _context.Users.Remove(user);
        _context.Profiles.Remove(profile);

        return true;
    }
    public IEnumerable<ContactDto> GetContacts(List<ObjectId>? contactIds) => !(contactIds == null || contactIds.Count == 0)
        ? _context.Users
            .Where(u => contactIds.Contains(u.Id))
            .Select(u => new ContactDto { Id = u.Id.ToString(), Name = u.Username, Alias = u.Alias, AvatarUrl = u.AvatarUrl })
        : [];
    public async Task<IEnumerable<ContactDto>> AddContact(ObjectId userId, ObjectId contactId)
    {
        IEnumerable<ContactDto> contacts = [];

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null || !await IsUserExisting(contactId) || user.Contacts != null && user.Contacts.Contains(contactId))
            return contacts;

        user.Contacts ??= [];

        user.Contacts.Add(contactId);
        _context.Users.Update(user);
        int result = await _context.SaveChangesAsync();

        contacts = result > 0 ? GetContacts(user.Contacts) : contacts;

        return contacts;
    }
    public async Task<bool> RemoveContact(ObjectId userId, ObjectId contactId)
    {
        var userTask = _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        var isExistingTask = IsUserExisting(contactId);

        await Task.WhenAll(userTask, isExistingTask);

        var (user, isExisting) = (userTask.Result, isExistingTask.Result);

        if (user == null || !isExisting || user.Contacts is null)
            return false;

        user.Contacts.Remove(contactId);
        _context.Users.Update(user);

        var result = await _context.SaveChangesAsync() > 0;

        return result;
    }
    public async Task<bool> UpdateUser(ObjectId userId, UpdLangDto dto)
    {
        var user = await GetUser(userId);

        if (user == null) return false;

        user.Language = dto.Lang;

        _context.Users.Update(user);

        int result = _context.SaveChanges();

        return result > 0;
    }
    public async Task<bool> UpdateUser(User user)
    {
        try
        {
            _context.Users.Update(user);
            int result = await _context.SaveChangesAsync();
            return result > 0;
        } catch
        {
            return false;
        }
    }

    private Task<bool> IsUserExisting(ObjectId userId) => _context.Users.AnyAsync(u => u.Id == userId);
}
