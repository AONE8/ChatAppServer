using MongoDB.Bson;

using ChatAppServer.Data;
using ChatAppServer.Services.UserService;

namespace ChatAppServer.Services.UserPresenceService;

public class UserPresenceService : IUserPresenceService
{
    private readonly UserPresenceDb _userPresenceDb;
    private readonly IUserService _userService;

    public UserPresenceService(UserPresenceDb userPresenceDb, IUserService userService)
    {
        _userPresenceDb = userPresenceDb;
        _userService = userService;
    }

    public void SetOnline(string userId, string connectionId)
    {
        if (!_userPresenceDb.Users.TryAdd(userId, connectionId))
        {
            throw new Exception("Failed to set user online.");
        }
    }

    public void SetOffline(string userId)
    {
      if (!_userPresenceDb.Users.TryRemove(userId, out _))
        {
            throw new Exception("Failed to set user offline.");
        }
    }

    public async Task<bool?> IsUserOnline(string userId) 
    {
        var profile = await _userService.GetProfile(ObjectId.Parse(userId));
        bool? result = profile != null && profile.IsShownActivityStatus ? _userPresenceDb.Users.ContainsKey(userId) : null;

        return result;
    }


}
