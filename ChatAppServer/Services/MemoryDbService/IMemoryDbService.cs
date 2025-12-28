namespace ChatAppServer.Services.MemoryDbService;

public interface IMemoryDbService
{
    bool TrySetConnection(string chatId, HashSet<string> userIds);
    bool TryGetConnection(string chatId, out HashSet<string> userIds);
}
