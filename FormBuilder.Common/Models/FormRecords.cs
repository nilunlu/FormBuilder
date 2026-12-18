namespace FormBuilder.Common.Models;
public sealed class FormRecord
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string DefinitionJson { get; set; } = "{}";
    public string Slug { get; set; } = "";
    public bool IsPublished { get; set; }
    public bool AllowMultipleResponses { get; set; } = true;
    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int ResponseCount { get; set; }
}
public sealed class FormWriteRequest
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string DefinitionJson { get; set; } = "{}";
    public bool IsPublished { get; set; }
    public bool AllowMultipleResponses { get; set; } = true;
}
public sealed class ResponseRecord
{
    public int Id { get; set; }
    public int FormId { get; set; }
    public string FormTitle { get; set; } = "";
    public int? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string AnswersJson { get; set; } = "{}";
    public DateTime SubmittedAt { get; set; }
}
public sealed class OperationResult<T>
{
    public bool Success { get; init; }
    public T? Value { get; init; }
    public string Error { get; init; } = "";
    public Dictionary<string, string> FieldErrors { get; init; } = new();
    public static OperationResult<T> Ok(T value) => new() { Success = true, Value = value };
    public static OperationResult<T> Fail(string error, Dictionary<string, string>? fieldErrors = null) =>
        new() { Success = false, Error = error, FieldErrors = fieldErrors ?? new() };
}
