using FormBuilder.Common.Interfaces;
using FormBuilder.Common.Models;
using FormBuilder.Data.Context;
using FormBuilder.Data.Entities;
using Microsoft.EntityFrameworkCore;
namespace FormBuilder.DataAccess.Repositories;

public sealed class ResponseRepository(AppDbContext db) : IResponseRepository
{
    public async Task<ResponseRecord> AddAsync(ResponseRecord response)
    {
        var entity = new FormResponse
        {
            FormId = response.FormId, UserId = response.UserId,
            AnswersJson = response.AnswersJson, SubmittedAt = DateTime.UtcNow
        };
        db.FormResponses.Add(entity);
        await db.SaveChangesAsync();
        response.Id = entity.Id; response.SubmittedAt = entity.SubmittedAt;
        return response;
    }
    public async Task<IReadOnlyList<ResponseRecord>> ForFormAsync(int formId) =>
        await Map(db.FormResponses.AsNoTracking().Where(x => x.FormId == formId))
            .OrderByDescending(x => x.SubmittedAt).ToListAsync();
    public async Task<IReadOnlyList<ResponseRecord>> ForUserAsync(int userId) =>
        await Map(db.FormResponses.AsNoTracking().Where(x => x.UserId == userId))
            .OrderByDescending(x => x.SubmittedAt).ToListAsync();
    public Task<bool> UserSubmittedAsync(int formId, int userId) =>
        db.FormResponses.AnyAsync(x => x.FormId == formId && x.UserId == userId);
    private static IQueryable<ResponseRecord> Map(IQueryable<FormResponse> query) => query.Select(x => new ResponseRecord
    {
        Id = x.Id, FormId = x.FormId, FormTitle = x.Form.Title,
        UserId = x.UserId, UserEmail = x.User != null ? x.User.Email : null,
        AnswersJson = x.AnswersJson, SubmittedAt = x.SubmittedAt
    });
}
