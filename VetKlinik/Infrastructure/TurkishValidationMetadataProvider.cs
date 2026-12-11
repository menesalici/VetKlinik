using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VetKlinik.Infrastructure;

// int, decimal, TimeOnly gibi boş olamayan alanlara framework kendisi İngilizce mesajlı bir [Required] ekliyor.
// Ben bu alanlara Türkçe mesajlı [Required] ekliyorum, böylece framework kendi kuralını eklemiyor.
// Mesajı yazılmamış [Required] kurallarına da Türkçe mesaj veriyorum.
public class TurkishValidationMetadataProvider : IValidationMetadataProvider
{
    private const string RequiredMessage = "{0} alanı zorunludur.";

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        var validators = context.ValidationMetadata.ValidatorMetadata;
        var required = validators.OfType<RequiredAttribute>().ToList();

        foreach (var attribute in required)
        {
            if (string.IsNullOrEmpty(attribute.ErrorMessage) && attribute.ErrorMessageResourceType == null)
                attribute.ErrorMessage = RequiredMessage;
        }

        var type = context.Key.ModelType;
        var isNonNullableValueType = type.IsValueType && Nullable.GetUnderlyingType(type) == null;

        if (context.Key.MetadataKind == ModelMetadataKind.Property && isNonNullableValueType && required.Count == 0)
            validators.Add(new RequiredAttribute { ErrorMessage = RequiredMessage });
    }
}
