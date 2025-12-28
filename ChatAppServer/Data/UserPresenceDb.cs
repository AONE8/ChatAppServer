using System.Collections.Concurrent;

namespace ChatAppServer.Data;

public class UserPresenceDb
{
    public ConcurrentDictionary<string, string> Users { get; } = new();
}
