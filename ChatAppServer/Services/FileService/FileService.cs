namespace ChatAppServer.Services.FileService;

public class FileService : IFileService
{
    private readonly IWebHostEnvironment _hostingEnvironment;

    public FileService(IWebHostEnvironment hostingEnvironment)
    {
        _hostingEnvironment = hostingEnvironment;
    }

    public async Task<string> ImageUploadAsync(IFormFile file)
    {
        var rootPath = _hostingEnvironment.WebRootPath;
        var newFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var uploadsFolder = Path.Combine(_hostingEnvironment.WebRootPath, "uploads", "images");
        Directory.CreateDirectory(uploadsFolder);
        var newFilePath = Path.Combine(uploadsFolder, newFileName);

        using (var stream = new FileStream(newFilePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var now = DateTime.Now;
        File.SetCreationTime(newFilePath, now);
        File.SetLastWriteTime(newFilePath, now);

        return $"/uploads/images/{newFileName}";
    }

    public async Task<bool> RemoveImageAsync(string imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl))
        {
            return false;
        }

        string potentialFileName = imageUrl.Split('/').Last();

        string fileName = Path.GetFileName(potentialFileName);

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var filePath = Path.Combine(_hostingEnvironment.WebRootPath, "uploads", "images", fileName);

        return await Task.Run(() =>
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return false;
                }

                File.Delete(filePath);
                return true; 
            }
            catch (Exception)
            {
                return false;
            }
        });
    }
}
