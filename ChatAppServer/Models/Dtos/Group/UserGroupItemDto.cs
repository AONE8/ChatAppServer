using MongoDB.Bson;

namespace ChatAppServer.Models.Dtos.Group;

public class UserGroupItemDto
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public string? Alias { get; set; }
    public string Role { get; set; } = GroupRoles.USER;
    public bool? IsOnline { get; set; }
}

public static class GroupRoles
{
    public const string OWNER = "owner";
    public const string ADMIN = "admin";
    public const string USER = "user";
}
