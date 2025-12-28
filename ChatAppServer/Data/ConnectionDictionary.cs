using System.Collections.Concurrent;

namespace ChatAppServer.Data;

public class ConnectionDictionary
{
    public ConcurrentDictionary<string, HashSet<string>> Connections { get; } = [];
}
