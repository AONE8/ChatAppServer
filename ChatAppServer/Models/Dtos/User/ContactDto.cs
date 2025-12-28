namespace ChatAppServer.Models.Dtos.User;

public class ContactDto
{
    public string Id { get; set; } = null!; 
    public string Name { get; set; } = null!;
    public string? Alias { get; set; }
    public string? AvatarUrl { get; set; }
}
