using FormBuilder.Common.Interfaces;
using FormBuilder.Common.Models;
using FormBuilder.Data.Context;
using FormBuilder.Data.Entities;
using Microsoft.EntityFrameworkCore;
namespace FormBuilder.DataAccess.Repositories;

// SRP: Sadece Form kayıtlarının okunması ve yazılması.
public sealed class FormRepository(AppDbContext db) : IFormRepository
{
    public async Task<IReadOnlyList<FormRecord>> ListAsync(string? search = null, bool? published = null, int? creatorId = null)
    {
        IQueryable<Form> query = db.Forms.AsNoTracking();
        if (published.HasValue) query = query.Where(x => x.IsPublished == published.Value);
        if (creatorId.HasValue) query = query.Where(x => x.CreatedById == creatorId.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Title.Contains(search.Trim()));
        return await query.OrderByDescending(x => x.UpdatedAt).Select(x => new FormRecord
        {
            Id = x.Id, Title = x.Title, Description = x.Description,
            DefinitionJson = x.DefinitionJson, Slug = x.Slug,
            IsPublished = x.IsPublished, AllowMultipleResponses = x.AllowMultipleResponses,
            CreatedAt = x.CreatedAt, UpdatedAt = x.UpdatedAt, CreatedById = x.CreatedById,
            ResponseCount = x.Responses.Count
        }).ToListAsync();
    }
    public Task<FormRecord?> FindAsync(int id) => Map(db.Forms.AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync();
    public Task<FormRecord?> FindBySlugAsync(string slug) => Map(db.Forms.AsNoTracking().Where(x => x.Slug == slug)).FirstOrDefaultAsync();
    private static IQueryable<FormRecord> Map(IQueryable<Form> query) => query.Select(x => new FormRecord
    {
        Id = x.Id, Title = x.Title, Description = x.Description, DefinitionJson = x.DefinitionJson,
        Slug = x.Slug, IsPublished = x.IsPublished, AllowMultipleResponses = x.AllowMultipleResponses,
        CreatedAt = x.CreatedAt, UpdatedAt = x.UpdatedAt, CreatedById = x.CreatedById,
        ResponseCount = x.Responses.Count
    });
    public async Task<FormRecord> CreateAsync(FormRecord record)
    {
        var entity = new Form
        {
            Title = record.Title, Description = record.Description,
            DefinitionJson = record.DefinitionJson, Slug = record.Slug,
            IsPublished = record.IsPublished, AllowMultipleResponses = record.AllowMultipleResponses,
            CreatedById = record.CreatedById, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.Forms.Add(entity);
        await db.SaveChangesAsync();
        record.Id = entity.Id; record.CreatedAt = entity.CreatedAt; record.UpdatedAt = entity.UpdatedAt;
        return record;
    }
    public async Task<bool> UpdateAsync(FormRecord record)
    {
        var entity = await db.Forms.FindAsync(record.Id);
        if (entity is null) return false;
        entity.Title = record.Title; entity.Description = record.Description;
        entity.DefinitionJson = record.DefinitionJson;
        entity.IsPublished = record.IsPublished;
        entity.AllowMultipleResponses = record.AllowMultipleResponses;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await db.Forms.FindAsync(id);
        if (entity is null) return false;
        db.Forms.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }
}
