using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ChatAppServer.Models;

public class Chat
{
    public ObjectId Id { get; set; }

    [BsonElement("user_ids")]
    public List<ObjectId> UserIds { get; set; } = null!;

    [BsonElement("message_ids")]
    public List<ObjectId>? MessageIds { get; set; }

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updated_at")]
    public DateTime? UpdatedAt { get; set; }
}

