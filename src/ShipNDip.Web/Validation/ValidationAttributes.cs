using System.ComponentModel.DataAnnotations;

namespace ShipNDip.Web.Validation;

/// <summary>Validates an uploaded image: allowed file types and maximum size.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AllowedImageAttribute(int maxSizeInMb = 2) : ValidationAttribute
{
    private static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFile file || file.Length == 0)
            return ValidationResult.Success; // optional field

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Extensions.Contains(extension))
            return new ValidationResult("Please upload a JPG, PNG, WEBP or GIF image.");

        if (file.Length > maxSizeInMb * 1024 * 1024)
            return new ValidationResult($"The image must be smaller than {maxSizeInMb} MB.");

        return ValidationResult.Success;
    }
}

/// <summary>The date must be in the future (used for coupon expiry dates).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FutureDateAttribute : ValidationAttribute
{
    public FutureDateAttribute() : base("The date must be in the future.") { }

    public override bool IsValid(object? value) =>
        value is not DateTime date || date > DateTime.Now;
}

/// <summary>Jordanian mobile numbers: 07XXXXXXXX or +9627XXXXXXXX.</summary>
public sealed class JordanPhoneAttribute : RegularExpressionAttribute
{
    public JordanPhoneAttribute() : base(@"^(\+9627|07)[789]\d{7}$")
    {
        ErrorMessage = "Enter a valid Jordanian mobile number, e.g. 0791234567.";
    }
}
