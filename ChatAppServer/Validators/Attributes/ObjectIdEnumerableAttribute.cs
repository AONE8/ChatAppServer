using MongoDB.Bson;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Validators.Attributes;

public class ObjectIdEnumerableAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is IEnumerable<string> oidList)
        {
            if (oidList is null || !oidList.Any())
                return new ValidationResult(string.Format("{0} must not be null or empty", validationContext.DisplayName));

            foreach (var oid in  oidList)
            {
                if (!ObjectId.TryParse(oid, out _))
                {
                    return new ValidationResult(string.Format("{0} must be valid ObjectId enumerable (list, array etc.)", validationContext.DisplayName));
                }
            } 
        }
        return ValidationResult.Success;
    }
}
