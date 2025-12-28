using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ChatAppServer.Models;

public class Profile
{
    public ObjectId Id { get; set; }

    [BsonElement("is_shown_activity_status")]
    public bool IsShownActivityStatus { get; set; } = true;

    [BsonElement("is_shown_phone_number")]
    public bool IsShownPhoneNumber { get; set; } = true;

    [BsonElement("is_shown_description")]
    public bool IsShownDescription { get; set; } = true;

    [BsonElement("is_shown_avatar")]
    public bool IsShownAvatar { get; set; } = true;

    [BsonElement("is_shown_original_text")]
    public bool IsShownOriginalText { get; set; } = false;

    [BsonElement("is_translated_text")]
    public bool IsTranslatedDocs { get; set; } = true;

    [BsonElement("is_dark_mode")]
    public bool IsDarkMode { get; set; } = false;

    [BsonElement("user_id")]
    public ObjectId UserId { get; set; }
}
