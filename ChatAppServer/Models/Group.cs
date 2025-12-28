using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Models;

public class Group
{
    public ObjectId Id { get; set; }
    [BsonElement("name")]
    [MaxLength(20)]
    [Required]
    public required string Name { get; set; } = null!;
    [BsonElement("alias")]
    [MaxLength(50)]
    public string? Alias { get; set; }
    [BsonElement("avatar_url")]
    public string? AvatarUrl { get; set; }
    [BsonElement("description")]
    [MaxLength(200)]
    public string? Description { get; set; }
    [BsonElement("chat_id")]
    public required ObjectId ChatId { get; set; }
    [BsonElement("creator_id")]
    public required ObjectId CreatorId { get; set; }
    [BsonElement("admin_list")]
    public List<ObjectId> AdminList { get; set; } = [];
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }
    [BsonElement("updated_at")]
    public DateTime? UpdatedAt { get; set; }
}
