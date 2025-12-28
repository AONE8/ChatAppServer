using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ChatAppServer.Models;

public class Message
{
    public ObjectId Id { get; set; }

    [BsonElement("senser_id")]
    public ObjectId SenderId { get; set; }

    [BsonElement("chat_id")]
    public ObjectId ChatId { get; set; }

    [BsonElement("content")]
    public List<ContentMessage> Content { get; set; } = [];

    [BsonElement("is_read")]
    public bool IsRead { get; set; }

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updated_at")]
    public DateTime? UpdatedAt { get; set; }
}


public class ContentMessage
{
    public string LanguageCode { get; set; } = null!;
    public string Text { get; set; } = null!;
    public bool IsOriginal { get; set; }
}
