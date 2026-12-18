using System.Text.Json.Serialization;
namespace FormBuilder.Common.Models;

// JSON belgesi doğrudan bu modele dönüştürülür; veritabanına özgü değildir.
public sealed class FormDefinition
{
    public List<FormFieldDefinition> Fields { get; set; } = new();
}
public sealed class FormFieldDefinition
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string Type { get; set; } = "text";
    public string Placeholder { get; set; } = "";
    // any | letters | digits | alphanumeric; only applies to text / textarea.
    public string TextRule { get; set; } = "any";
    public bool Required { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public List<string> Options { get; set; } = new();
    public string? EqualsField { get; set; }
    public VisibleWhenDefinition? VisibleWhen { get; set; }
}
public sealed class VisibleWhenDefinition
{
    public string Field { get; set; } = "";
    [JsonPropertyName("equals")]
    public string ExpectedValue { get; set; } = "";
}
