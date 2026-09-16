namespace ChatAppServer.Services.FileService;

public interface IFileService
{
    Task<string> ImageUploadAsync(IFormFile file);
    Task<bool> RemoveImageAsync(string imageUrl);
    Task<string> UploadImageAsync(IFormFile file);
    
}
