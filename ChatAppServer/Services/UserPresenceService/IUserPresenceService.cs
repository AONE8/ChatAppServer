namespace ChatAppServer.Services.UserPresenceService;

public interface IUserPresenceService
{
    void SetOnline(string userId, string connectionId);
    void SetOffline(string userId);
    Task<bool?> IsUserOnline(string userId);
}
