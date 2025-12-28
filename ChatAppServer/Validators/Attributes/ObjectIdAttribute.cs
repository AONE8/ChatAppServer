using MongoDB.Bson;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Validators.Attributes;

public class ObjectIdAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string stringField)
        {
            if (stringField is null)
                return new ValidationResult(string.Format("{0} must not be null", validationContext.DisplayName));

            if (!ObjectId.TryParse(stringField, out _))
            {
                return new ValidationResult(string.Format("{0} must be valid ObjectId", validationContext.DisplayName));
            }
        }
        return ValidationResult.Success;
    }
}
