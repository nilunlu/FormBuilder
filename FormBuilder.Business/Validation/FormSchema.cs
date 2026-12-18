using System.Text.Json;
using System.Text.RegularExpressions;
using FormBuilder.Common.Models;
namespace FormBuilder.Business.Validation;

public static class FormSchema
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.Ordinal)
    { "text", "email", "number", "date", "textarea", "select", "radio", "checkbox" };
    private static readonly HashSet<string> AllowedTextRules = new(StringComparer.Ordinal)
    { "any", "letters", "digits", "alphanumeric" };

    public static bool TryRead(string json, out FormDefinition definition, out string error)
    {
        definition = new(); error = "";
        if (string.IsNullOrWhiteSpace(json) || json.Length > 60_000)
        { error = "JSON cannot be empty or larger than 60 KB."; return false; }
        try { definition = JsonSerializer.Deserialize<FormDefinition>(json, JsonOptions) ?? new(); }
        catch (JsonException) { error = "Invalid JSON syntax."; return false; }
        if (definition.Fields is null || definition.Fields.Count is < 1 or > 40)
        { error = "A form must contain 1 to 40 fields."; return false; }
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in definition.Fields)
        {
            if (field is null) { error = "Field cannot be null."; return false; }
            if (string.IsNullOrWhiteSpace(field.Id) || !Regex.IsMatch(field.Id, "^[A-Za-z][A-Za-z0-9_-]{0,49}$"))
            { error = "Field IDs must be unique letters/numbers and start with a letter."; return false; }
            if (!names.Add(field.Id)) { error = $"Duplicate field ID: {field.Id}"; return false; }
            if (string.IsNullOrWhiteSpace(field.Label) || field.Label.Length > 120)
            { error = $"Field '{field.Id}' needs a label (max 120 characters)."; return false; }
            if (!AllowedTypes.Contains(field.Type ?? ""))
            { error = $"Unsupported field type: {field.Type}"; return false; }
            if (!AllowedTextRules.Contains(field.TextRule ?? "") ||
                (field.TextRule != "any" && field.Type is not ("text" or "textarea")))
            { error = $"Invalid character rule on '{field.Id}'."; return false; }
            if ((field.Type == "select" || field.Type == "radio") &&
                (field.Options is null || field.Options.Count is < 1 or > 30 ||
                 field.Options.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 100)))
            { error = $"Field '{field.Id}' needs 1 to 30 valid options."; return false; }
            if (field.MinLength is < 0 or > 5000 || field.MaxLength is < 1 or > 5000 ||
                (field.MinLength.HasValue && field.MaxLength.HasValue && field.MinLength > field.MaxLength))
            { error = $"Invalid length rule on '{field.Id}'."; return false; }
            if (field.Min.HasValue && field.Max.HasValue && field.Min > field.Max)
            { error = $"Invalid numeric range on '{field.Id}'."; return false; }
        }
        foreach (var field in definition.Fields)
        {
            if (field.VisibleWhen is not null &&
                (string.IsNullOrWhiteSpace(field.VisibleWhen.Field) || string.Equals(field.VisibleWhen.Field, field.Id, StringComparison.OrdinalIgnoreCase) ||
                 !names.Contains(field.VisibleWhen.Field)))
            { error = $"Invalid visibility dependency on '{field.Id}'."; return false; }
            if (!string.IsNullOrWhiteSpace(field.EqualsField) &&
                (field.EqualsField.Equals(field.Id, StringComparison.OrdinalIgnoreCase) ||
                 !names.Contains(field.EqualsField)))
            { error = $"Invalid comparison field on '{field.Id}'."; return false; }
        }
        return true;
    }
}
