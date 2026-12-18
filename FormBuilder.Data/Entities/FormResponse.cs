namespace FormBuilder.Data.Entities;
public sealed class FormResponse
{
    public int Id { get; set; }
    public int FormId { get; set; }
    public Form Form { get; set; } = null!;
    public int? UserId { get; set; }
    public AppUser? User { get; set; }
    public string AnswersJson { get; set; } = "{}";
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
