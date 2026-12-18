using System.Text.Json;
using FormBuilder.Common.Models;
namespace FormBuilder.Common.Interfaces;

public interface IFormService
{
    Task<IReadOnlyList<FormRecord>> ListAsync(string? search = null, bool? published = null, int? creatorId = null);
    Task<FormRecord?> FindForManagementAsync(int id, int userId, bool isAdmin);
    Task<FormRecord?> FindAsync(int id);
    Task<FormRecord?> FindBySlugAsync(string slug);
    Task<OperationResult<FormRecord>> CreateAsync(FormWriteRequest input, int creatorId);
    Task<OperationResult<FormRecord>> UpdateAsync(int id, FormWriteRequest input, int userId, bool isAdmin);
    Task<bool> DeleteAsync(int id, int userId, bool isAdmin);
    Task<OperationResult<ResponseRecord>> SubmitAsync(string slug, Dictionary<string, JsonElement> answers, int? userId);
    Task<IReadOnlyList<ResponseRecord>> GetResponsesAsync(int formId);
    Task<IReadOnlyList<ResponseRecord>> GetUserResponsesAsync(int userId);
}
