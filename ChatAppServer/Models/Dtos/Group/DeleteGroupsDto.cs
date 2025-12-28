using MongoDB.Bson;

namespace ChatAppServer.Models.Dtos.Group;

public class DeleteGroupsDto
{
    public required IEnumerable<string> UserIds { get; set; }
    public required string ChatId { get; set; }
    public required string GroupId { get; set; }
    public string? AvatarUrl { get; set; }
}
