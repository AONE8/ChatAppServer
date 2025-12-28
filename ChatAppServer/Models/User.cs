using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Models;

public class User
{
    public ObjectId Id { get; set; }

    [BsonElement("username")]
    [MaxLength(20)]
    [Required]
    public string Username { get; set; } = null!;

    [BsonElement("alias")]
    [MaxLength(50)]
    public string? Alias { get; set; }

    [BsonElement("email")]
    [MaxLength(75)]
    [Required]
    public string Email { get; set; } = null!;

    [BsonElement("phone_number")]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [BsonElement("password")]
    [Required]
    public byte[] Password { get; set; } = null!;

    [BsonElement("password_salt")]
    [Required]
    public byte[] PasswordSalt { get; set; } = null!;

    [BsonElement("avatar_url")]
    public string? AvatarUrl { get; set; }

    [BsonElement("description")]
    [MaxLength(200)]
    public string? Description { get; set; }

    [BsonElement("contacts")]
    public List<ObjectId>? Contacts { get; set; }

    [BsonElement("language")]
    public string Language { get; set; } = LanguageType.EN;

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updated_at")]
    public DateTime? UpdatedAt { get; set; }

}

public static class LanguageType
{
    public const string EN = "en";
    public const string UK = "uk";
}
