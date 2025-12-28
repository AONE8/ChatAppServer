using MongoDB.Bson;

using ChatAppServer.Models;
using ChatAppServer.Models.Dtos.Group;

namespace ChatAppServer.Services.GroupService;

public interface IGroupService
{
    Task<Group?> GetGroupById(ObjectId groupId);
    Task<Group?> GetGroupByChatId(ObjectId chatId);
    Task<bool> AnyGroupAlias(string alias);
    Task<(IEnumerable<Group>, IEnumerable<Chat>)> GetGroupsIncludeUser(ObjectId userId);
    Task<Group?> CreateGroup(string name, string? alias, ObjectId creatorId, string? avatarUrl, string? description, ObjectId chatId);
    Task<Group?> UpdateGroup(Group group, string name, string? alias, string? description, string? avatarUrl);
    Task<bool> DeleteGroup(Group group);
    Task<IEnumerable<DeleteGroupsDto>> DeleteGroupsByCreatorId(ObjectId creatorId);
    Task<bool> IsOwnerGroup(ObjectId userId, ObjectId groupId);
    Task<bool> IsAdminGroup(ObjectId userId, ObjectId groupId);
    Task<bool> AddUsersToGroup(IEnumerable<ObjectId> userIdList, ObjectId groupId);
    Task<bool> RemoveUsersFromGroup(IEnumerable<ObjectId> userIdList, ObjectId groupId);
    Task<bool> UpdateAdminList(IEnumerable<ObjectId> adminIdList, Group group);
}
