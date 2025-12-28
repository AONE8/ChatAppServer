namespace ChatAppServer.Models.Dtos.User;

public class UserProfileDto
{
    public string Name { get; set; } = null!;
    public string? Alias { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Email { get; set; } = null!;

    public string? PhoneNumber { get; set; }
    public string? Description { get; set; }
    public bool? IsOnline { get; set; }

    public string ChatId { get; set; } = null!;
}
