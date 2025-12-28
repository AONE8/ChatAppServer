namespace ChatAppServer.Models.Dtos.Message;

public class SendMessageRespDto
{
    public string Id { get; set; } = null!;
    public string Content { get; set; } = null!;
    public string ChatId { get; set; } = null!;
    public string SenderId { get; set; } = null!;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
