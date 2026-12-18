namespace FormBuilder.Data.Entities;
public sealed class Form
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string DefinitionJson { get; set; } = "{}";
    public string Slug { get; set; } = "";
    public bool IsPublished { get; set; }
    public bool AllowMultipleResponses { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;
    public List<FormResponse> Responses { get; set; } = new();
}
