using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;
using FormBuilder.Common.Models;
namespace FormBuilder.Business.Validation;

// ISP: Her kural yalnızca doğrulama işlemini tanımlar.
// OCP: Yeni bir IFieldRule eklemek mevcut validator'u değiştirmeden mümkündür.
public interface IFieldRule
{
    string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues);
}
public sealed class RequiredRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues) =>
        field.Required && (string.IsNullOrWhiteSpace(value) ||
          (field.Type == "checkbox" && value != "true")) ? "This field is required." : null;
}
public sealed class EmailRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues) =>
        field.Type == "email" && !string.IsNullOrWhiteSpace(value) &&
        (!MailAddress.TryCreate(value, out var address) || address.Address != value || !value.Contains('.'))
            ? "Please enter a valid email address." : null;
}
public sealed class LengthRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (field.MinLength is int min && value.Length < min) return $"Minimum {min} characters.";
        if (field.MaxLength is int max && value.Length > max) return $"Maximum {max} characters.";
        return null;
    }
}
public sealed class NumberRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues)
    {
        if (field.Type != "number" || string.IsNullOrWhiteSpace(value)) return null;
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
            return "Please enter a valid number.";
        if (field.Min.HasValue && number < field.Min.Value) return $"Minimum value: {field.Min.Value}.";
        if (field.Max.HasValue && number > field.Max.Value) return $"Maximum value: {field.Max.Value}.";
        return null;
    }
}
public sealed class OptionsRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues) =>
        (field.Type == "select" || field.Type == "radio") && !string.IsNullOrWhiteSpace(value) &&
        !(field.Options?.Contains(value) ?? false) ? "Please choose a valid option." : null;
}
public sealed class MatchRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues) =>
        !string.IsNullOrWhiteSpace(field.EqualsField) && !string.IsNullOrWhiteSpace(value) &&
        allValues.TryGetValue(field.EqualsField, out var other) && value != other
            ? "Values do not match." : null;
}
public sealed class DateRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues) =>
        field.Type == "date" && !string.IsNullOrWhiteSpace(value) &&
        !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? "Please enter a valid date." : null;
}
public sealed class CheckboxRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues) =>
        field.Type == "checkbox" && value is not null && value is not ("true" or "false")
            ? "Invalid checkbox value." : null;
}

// OCP: Character restrictions live in their own independent rule.
// Unicode letters include Turkish characters and combining marks.
public sealed class CharacterRule : IFieldRule
{
    public string? Validate(FormFieldDefinition field, string? value, IReadOnlyDictionary<string, string?> allValues)
    {
        if (field.Type is not ("text" or "textarea") || string.IsNullOrEmpty(value)) return null;
        return field.TextRule switch
        {
            "any" => null,
            "letters" when !Regex.IsMatch(value, @"^[\p{L}\p{M} '\-’]+$") =>
                "Use letters, spaces, hyphens or apostrophes only.",
            "digits" when !Regex.IsMatch(value, @"^[0-9]+$") =>
                "Use digits (0–9) only.",
            "alphanumeric" when !Regex.IsMatch(value, @"^[\p{L}\p{M}0-9 ]+$") =>
                "Use letters, digits and spaces only.",
            _ => null
        };
    }
}
