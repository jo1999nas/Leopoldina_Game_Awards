using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class EditionService(AppDbContext db, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<EditionResponse>> GetAllAsync() =>
        await db.AwardEditions
            .AsNoTracking()
            .OrderByDescending(e => e.Year)
            .Select(e => new EditionResponse(
                e.Id,
                e.Year,
                e.Name,
                e.CreatedAt,
                e.CategoryAwards
                    .OrderBy(ca => ca.Category.Name)
                    .Select(ca => new CategoryAwardResponse(
                        ca.Id,
                        ca.CategoryId,
                        ca.Category.Name,
                        ca.Category.GenreId,
                        ca.Category.Genre != null ? ca.Category.Genre.Name : null))
                    .ToList()))
            .ToListAsync();

    public async Task<EditionResponse?> GetByIdAsync(Guid id) =>
        await db.AwardEditions
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EditionResponse(
                e.Id,
                e.Year,
                e.Name,
                e.CreatedAt,
                e.CategoryAwards
                    .OrderBy(ca => ca.Category.Name)
                    .Select(ca => new CategoryAwardResponse(
                        ca.Id,
                        ca.CategoryId,
                        ca.Category.Name,
                        ca.Category.GenreId,
                        ca.Category.Genre != null ? ca.Category.Genre.Name : null))
                    .ToList()))
            .FirstOrDefaultAsync();

    public async Task<ServiceResult<EditionResponse>> CreateAsync(CreateEditionRequest request)
    {
        var duplicate = await db.AwardEditions.AnyAsync(e => e.Year == request.Year);
        if (duplicate)
            return ServiceResult<EditionResponse>.Fail(ServiceError.Conflict, "Já existe uma edição para este ano.");

        var edition = new AwardEdition
        {
            Year = request.Year,
            Name = request.Name.Trim(),
            CreatedAt = timeProvider.GetUtcNow()
        };

        db.AwardEditions.Add(edition);
        await db.SaveChangesAsync();

        return ServiceResult<EditionResponse>.Ok(
            new EditionResponse(edition.Id, edition.Year, edition.Name, edition.CreatedAt, []));
    }

    public async Task<ServiceResult<CategoryAwardResponse>> AddCategoryAsync(Guid editionId, Guid categoryId)
    {
        var editionExists = await db.AwardEditions.AnyAsync(e => e.Id == editionId);
        if (!editionExists)
            return ServiceResult<CategoryAwardResponse>.Fail(ServiceError.NotFound, "Edição não encontrada.");

        var category = await db.Categories
            .Include(c => c.Genre)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == categoryId);

        if (category is null)
            return ServiceResult<CategoryAwardResponse>.Fail(ServiceError.InvalidInput, "Categoria não encontrada.");

        if (!category.IsActive)
            return ServiceResult<CategoryAwardResponse>.Fail(ServiceError.InvalidInput, "Não é possível adicionar uma categoria inativa.");

        var alreadyLinked = await db.CategoryAwards
            .AnyAsync(ca => ca.AwardEditionId == editionId && ca.CategoryId == categoryId);
        if (alreadyLinked)
            return ServiceResult<CategoryAwardResponse>.Fail(ServiceError.Conflict, "Categoria já associada a esta edição.");

        var link = new CategoryAward
        {
            AwardEditionId = editionId,
            CategoryId = categoryId
        };

        db.CategoryAwards.Add(link);
        await db.SaveChangesAsync();

        return ServiceResult<CategoryAwardResponse>.Ok(new CategoryAwardResponse(
            link.Id, category.Id, category.Name, category.GenreId, category.Genre?.Name));
    }
}