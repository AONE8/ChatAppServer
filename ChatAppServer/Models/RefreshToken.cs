using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ChatAppServer.Models;

public class RefreshToken
{
    public ObjectId Id { get; set; }

    [BsonElement("body")]
    public required string Body { get; set; }

    [BsonElement("expiry_date")]
    public required DateTime ExpiryDate { get; set; }

    [BsonElement("user_id")]
    public required ObjectId UserId { get; set; }
}
