using System.Text.Json;
using FormBuilder.Common.Models;
namespace FormBuilder.Business.Validation;

public sealed class FormResponseValidator(IEnumerable<IFieldRule> rules)
{
    public Dictionary<string, string> Validate(FormDefinition definition, Dictionary<string, JsonElement> answers,
        out Dictionary<string, object?> sanitized)
    {
        sanitized = new(StringComparer.OrdinalIgnoreCase);
        var errors = new Dictionary<string, string>();
        var known = definition.Fields.Select(x => x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (answers.Keys.Any(k => !known.Contains(k)))
        { errors["_form"] = "Submission contains unknown fields."; return errors; }

        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in definition.Fields)
        {
            if (!answers.TryGetValue(field.Id, out var raw) || raw.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            { values[field.Id] = null; continue; }
            if (raw.ValueKind is not (JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False))
            { errors[field.Id] = "Invalid input format."; values[field.Id] = null; continue; }
            values[field.Id] = raw.ValueKind switch
            {
                JsonValueKind.String => raw.GetString(),
                JsonValueKind.True => "true", JsonValueKind.False => "false",
                _ => raw.GetRawText()
            };
            if (values[field.Id]?.Length > 5000) errors[field.Id] = "Value too long.";
        }
        foreach (var field in definition.Fields)
        {
            if (!IsVisible(field, values)) continue;
            var value = values.GetValueOrDefault(field.Id);
            if (errors.ContainsKey(field.Id)) continue;
            foreach (var rule in rules)
            {
                var problem = rule.Validate(field, value, values);
                if (problem is null) continue;
                errors[field.Id] = problem;
                break;
            }
            if (!errors.ContainsKey(field.Id))
                sanitized[field.Id] = field.Type == "checkbox" ? value == "true" : value;
        }
        return errors;
    }
    private static bool IsVisible(FormFieldDefinition field, IReadOnlyDictionary<string, string?> values) =>
        field.VisibleWhen is null ||
        (values.TryGetValue(field.VisibleWhen.Field, out var value) && value == field.VisibleWhen.ExpectedValue);
}
