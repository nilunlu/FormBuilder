using System.Text.Json;
using FormBuilder.Business.Validation;
using FormBuilder.Common.Interfaces;
using FormBuilder.Common.Models;
namespace FormBuilder.Business.Services;

// SRP: Form yaşam döngüsünü koordine eder, SQL kodu içermez (DIP).
public sealed class FormService(IFormRepository forms, IResponseRepository responses,
    FormResponseValidator responseValidator) : IFormService
{
    public Task<IReadOnlyList<FormRecord>> ListAsync(string? search = null, bool? published = null,
        int? creatorId = null) => forms.ListAsync(search, published, creatorId);
    public Task<FormRecord?> FindAsync(int id) => forms.FindAsync(id);
    // Security: enforce the owner rule in the business layer, not only in the UI.
    public async Task<FormRecord?> FindForManagementAsync(int id, int userId, bool isAdmin)
    {
        var record = await forms.FindAsync(id);
        return record is not null && (isAdmin || record.CreatedById == userId) ? record : null;
    }
    public Task<FormRecord?> FindBySlugAsync(string slug) => forms.FindBySlugAsync(slug);

    public async Task<OperationResult<FormRecord>> CreateAsync(FormWriteRequest input, int creatorId)
    {
        var error = ValidateInput(input);
        if (error != "") return OperationResult<FormRecord>.Fail(error);
        var record = new FormRecord
        {
            Title = input.Title.Trim(), Description = input.Description.Trim(),
            DefinitionJson = input.DefinitionJson, IsPublished = input.IsPublished,
            AllowMultipleResponses = input.AllowMultipleResponses,
            Slug = Guid.NewGuid().ToString("N")[..12], CreatedById = creatorId
        };
        return OperationResult<FormRecord>.Ok(await forms.CreateAsync(record));
    }
    public async Task<OperationResult<FormRecord>> UpdateAsync(int id, FormWriteRequest input,
        int userId, bool isAdmin)
    {
        var record = await FindForManagementAsync(id, userId, isAdmin);
        if (record is null) return OperationResult<FormRecord>.Fail("Form not found.");
        var error = ValidateInput(input);
        if (error != "") return OperationResult<FormRecord>.Fail(error);
        record.Title = input.Title.Trim(); record.Description = input.Description.Trim();
        record.DefinitionJson = input.DefinitionJson;
        record.IsPublished = input.IsPublished;
        record.AllowMultipleResponses = input.AllowMultipleResponses;
        await forms.UpdateAsync(record);
        return OperationResult<FormRecord>.Ok(record);
    }
    public async Task<bool> DeleteAsync(int id, int userId, bool isAdmin)
    {
        var record = await FindForManagementAsync(id, userId, isAdmin);
        return record is not null && await forms.DeleteAsync(id);
    }
    public async Task<OperationResult<ResponseRecord>> SubmitAsync(string slug,
        Dictionary<string, JsonElement> answers, int? userId)
    {
        var form = await forms.FindBySlugAsync(slug);
        if (form is null || !form.IsPublished)
            return OperationResult<ResponseRecord>.Fail("This form is not available.");
        if (!form.AllowMultipleResponses)
        {
            if (userId is null)
                return OperationResult<ResponseRecord>.Fail("Please sign in to submit this single-response form.");
            if (await responses.UserSubmittedAsync(form.Id, userId.Value))
                return OperationResult<ResponseRecord>.Fail("You already submitted this form.");
        }
        if (!FormSchema.TryRead(form.DefinitionJson, out var definition, out _))
            return OperationResult<ResponseRecord>.Fail("The form definition is invalid.");
        var fieldErrors = responseValidator.Validate(definition, answers, out var cleanAnswers);
        if (fieldErrors.Count > 0)
            return OperationResult<ResponseRecord>.Fail("Please check the highlighted fields.", fieldErrors);
        var result = await responses.AddAsync(new ResponseRecord
        {
            FormId = form.Id, FormTitle = form.Title, UserId = userId,
            AnswersJson = JsonSerializer.Serialize(cleanAnswers)
        });
        return OperationResult<ResponseRecord>.Ok(result);
    }
    public Task<IReadOnlyList<ResponseRecord>> GetResponsesAsync(int id) => responses.ForFormAsync(id);
    public Task<IReadOnlyList<ResponseRecord>> GetUserResponsesAsync(int id) => responses.ForUserAsync(id);
    private static string ValidateInput(FormWriteRequest input)
    {
        if (input.Title is null || input.Title.Trim().Length is < 2 or > 160)
            return "Title must contain 2 to 160 characters.";
        if (input.Description?.Length > 1500) return "Description is too long.";
        return FormSchema.TryRead(input.DefinitionJson, out _, out var error) ? "" : error;
    }
}
