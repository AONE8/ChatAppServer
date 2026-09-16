using System.Text.RegularExpressions;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;


namespace ChatAppServer.Services.FileService;

public class FileService : IFileService
{
    private readonly IWebHostEnvironment _hostingEnvironment;
    private readonly Cloudinary _cloudinary;

    public FileService(IWebHostEnvironment hostingEnvironment, Cloudinary cloudinary)
    {
        _hostingEnvironment = hostingEnvironment;
        _cloudinary = cloudinary;
    }

    public async Task<string> ImageUploadAsync(IFormFile file)
    {
        var rootPath = _hostingEnvironment.WebRootPath;
        var newFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var uploadsFolder = Path.Combine(rootPath, "uploads", "images");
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
           return false;
        
        string fileName = GetFileNameFromUrl(imageUrl);

        var deletionParams = new DeletionParams(fileName)
        {
            ResourceType = ResourceType.Image
        };

        var deletionResult = await _cloudinary.DestroyAsync(deletionParams);

        return deletionResult.Result == "ok";
    }

    public async Task<string> UploadImageAsync(IFormFile file)
    {
        using var stream = file.OpenReadStream();

        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(file.FileName, stream),
            Transformation = new Transformation()
                                   .Width(500)
                                   .Height(500)
                                   .Crop("fill")
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);

        if (uploadResult.SecureUrl is null)
        {
            var errorMessage = uploadResult.Error?.Message ?? "Cloudinary returned no image URL";
            throw new InvalidOperationException($"Image upload failed: {errorMessage}");
        }

        return uploadResult.SecureUrl.ToString();
    }


    private string GetFileNameFromUrl(string imageUrl)
    {
        var regex= new Regex(@"\/upload\/(?:v\d+/)?([^/]+)");

        var match = regex.Match(imageUrl);
        return match.Success && match.Groups.Count > 1 
               ? match.Groups[1].Value
               : throw new ArgumentException("Invalid image URL format", nameof(imageUrl));
    }
}
