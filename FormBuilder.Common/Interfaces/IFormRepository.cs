using FormBuilder.Common.Models;
namespace FormBuilder.Common.Interfaces;

// DIP: Business katmanı EF Core'u bilmeden bu sözleşme üzerinden konuşur.
public interface IFormRepository
{
    Task<IReadOnlyList<FormRecord>> ListAsync(string? search = null, bool? published = null, int? creatorId = null);
    Task<FormRecord?> FindAsync(int id);
    Task<FormRecord?> FindBySlugAsync(string slug);
    Task<FormRecord> CreateAsync(FormRecord record);
    Task<bool> UpdateAsync(FormRecord record);
    Task<bool> DeleteAsync(int id);
}
public interface IResponseRepository
{
    Task<ResponseRecord> AddAsync(ResponseRecord response);
    Task<IReadOnlyList<ResponseRecord>> ForFormAsync(int formId);
    Task<IReadOnlyList<ResponseRecord>> ForUserAsync(int userId);
    Task<bool> UserSubmittedAsync(int formId, int userId);
}
