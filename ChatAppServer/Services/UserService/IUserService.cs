using MongoDB.Bson;

using ChatAppServer.Controllers;
using ChatAppServer.Models;
using ProfileModel = ChatAppServer.Models.Profile;
using ChatAppServer.Models.Dtos.User;

namespace ChatAppServer.Services.UserService;

public interface IUserService
{
    Task<User?> GetUser(ObjectId userId);
    Task<List<User>> GetUsers(List<ObjectId> userIdList);
    Task<List<ContactDto>> SearchUsersByName(string userName);
    Task<List<ContactDto>> SearchUsersByName(string userName, string[] exceptions);
    Task<List<ContactDto>> SearchUserByAlias(string alias);
    Task<List<ContactDto>> SearchUserByAlias(string alias, string[] exceptions);
    Task<string> GetRelatedChatId(ObjectId selfId, ObjectId userId);
    Task<IEnumerable<ContactDto>> AddContact(ObjectId userId, ObjectId contactId);
    Task<bool> RemoveContact(ObjectId userId, ObjectId contactId);
    IEnumerable<ContactDto> GetContacts(List<ObjectId>? contactIds);
    Task<bool> DeleteUser(ObjectId userId);
    Task<ProfileModel?> GetProfile(ObjectId userId);
    Task<bool> UpdateUser(ObjectId userId, UpdLangDto dto);
    Task<bool> UpdateUser(User user);
}
