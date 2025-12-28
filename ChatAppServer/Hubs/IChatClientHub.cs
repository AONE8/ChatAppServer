using ChatAppServer.Models;
using ChatAppServer.Models.Dtos.Chat;
using ChatAppServer.Models.Dtos.Group;
using ChatAppServer.Models.Dtos.Message;

namespace ChatAppServer.Hubs;

public interface IChatClientHub
{
    Task ReceiveMessage(SendMessageRespDto message);
    Task ReceiveMessage(SendMessageRespDto message, ChatListItemDto? chatItem);
    Task ReceiveUpdatingResult(string messageId, string content, string chatId, bool isUpdated);
    Task ReceiveDeletingResult(string messageId, string chatId);
    Task GetUserActiveStatus(string userId);
    Task GetUserActiveStatus(string userId, bool activeStatus);
    Task UpdateUiSettings(string userId);
    Task UpdateUserName(string username);
    Task UpdateUserAlias(string alias);
    Task UpdateUserEmail(string email);
    Task UpdateUserPhoneNumber(string phoneNumber);
    Task UpdateUserDescription(string description);
    Task UpdateUserAvatar(string? avatarUrl, string userId);
    Task RemoveUserFromGroup(string userId, string groupId, string chatId);
    Task DeleteUser(string userId);
    Task DeleteGroup(string groupId, string chatId);
    Task ReceiveUpdatedAdminList(IEnumerable<string> admins, string groupId);
    Task RemoveUsersFromGroup(IEnumerable<string> userIdList, string groupId, string chatId);
    Task RemoveFromChatAndGroup(string groupId, string chatId);
    Task ReceiveAddedUsersInGroup(IEnumerable<UserGroupItemDto> userIdList, string groupId, string chatId);
    Task UpdateChatListBox();
    Task ReceiveUpdatedGroupData(string groupId, string chatId, string groupName, string? alias, string? description, string? avatarUrl);
    Task ReceiveNewGroup(string groupName, DateTime ctreatedAt, string chatId, string? groupAvatarUrl);
}
