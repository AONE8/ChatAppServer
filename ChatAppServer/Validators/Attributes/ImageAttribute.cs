using MongoDB.Bson;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Validators.Attributes;

public class ImageAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is IFormFile file)
        {
            if (file is null)
                return new ValidationResult(string.Format("{0} must not be null", validationContext.DisplayName));

           if (!file.ContentType.StartsWith("image/"))
           {
               return new ValidationResult(string.Format("{0} must be an image file ('image/png', 'image/jpeg', 'image/webp', 'image/gif')", validationContext.DisplayName));
            }
        }
        return ValidationResult.Success;
    }
}
