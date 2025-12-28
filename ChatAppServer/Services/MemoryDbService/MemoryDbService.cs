using ChatAppServer.Data;

namespace ChatAppServer.Services.MemoryDbService;

public class MemoryDbService : IMemoryDbService
{
    private readonly ConnectionDictionary _connection;
    public MemoryDbService(ConnectionDictionary connection)
    {
       _connection = connection;
    }

    public bool TrySetConnection(string chatId, HashSet<string> userIds) => _connection.Connections.TryAdd(chatId, userIds);

    public bool TryGetConnection(string chatId, out HashSet<string> userIds) => _connection.Connections.TryGetValue(chatId, out userIds!);

}
