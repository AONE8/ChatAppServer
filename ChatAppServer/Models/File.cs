using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ChatAppServer.Models;

public class File
{
    public ObjectId Id { get; set; }

    [BsonElement("url")]
    public string Url { get; set; } = null!;

    [BsonElement("userId")]
    public ObjectId UserId { get; set; }

    [BsonElement("chatId")]
    public ObjectId ChatId { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }
}
