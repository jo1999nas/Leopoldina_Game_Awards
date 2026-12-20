using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class CatalogService(AppDbContext db)
{
    // --- Genres ---

    public async Task<IReadOnlyList<GenreResponse>> GetGenresAsync() =>
        await db.Genres
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GenreResponse(g.Id, g.Name))
            .ToListAsync();

    public async Task<ServiceResult<GenreResponse>> CreateGenreAsync(CreateGenreRequest request)
    {
        var name = request.Name.Trim();
        var exists = await db.Genres.AnyAsync(g => g.Name.ToLower() == name.ToLower());
        if (exists)
            return ServiceResult<GenreResponse>.Fail(ServiceError.Conflict, "Já existe um gênero com esse nome.");

        var genre = new Genre { Name = name };
        db.Genres.Add(genre);
        await db.SaveChangesAsync();

        return ServiceResult<GenreResponse>.Ok(new GenreResponse(genre.Id, genre.Name));
    }

    // --- Games ---

    public async Task<IReadOnlyList<GameResponse>> GetGamesAsync(int? releaseYear, Guid? genreId, bool activeOnly)
    {
        var query = db.Games.AsNoTracking();

        if (releaseYear.HasValue)
            query = query.Where(g => g.ReleaseYear == releaseYear.Value);
        if (genreId.HasValue)
            query = query.Where(g => g.GenreId == genreId.Value);
        if (activeOnly)
            query = query.Where(g => g.IsActive);

        return await query
            .OrderByDescending(g => g.ReleaseYear)
            .ThenBy(g => g.Name)
            .Select(g => new GameResponse(g.Id, g.Name, g.ReleaseYear, g.GenreId, g.Genre.Name, g.IsActive))
            .ToListAsync();
    }

    public async Task<GameResponse?> GetGameByIdAsync(Guid id) =>
        await db.Games
            .AsNoTracking()
            .Where(g => g.Id == id)
            .Select(g => new GameResponse(g.Id, g.Name, g.ReleaseYear, g.GenreId, g.Genre.Name, g.IsActive))
            .FirstOrDefaultAsync();

    public async Task<ServiceResult<GameResponse>> CreateGameAsync(UpsertGameRequest request)
    {
        var name = request.Name.Trim();
        var genre = await db.Genres.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.GenreId);
        if (genre is null)
            return ServiceResult<GameResponse>.Fail(ServiceError.InvalidInput, "Gênero não encontrado.");

        var duplicate = await db.Games.AnyAsync(g =>
            g.ReleaseYear == request.ReleaseYear && g.Name.ToLower() == name.ToLower());
        if (duplicate)
            return ServiceResult<GameResponse>.Fail(ServiceError.Conflict, "Já existe um jogo com esse nome neste ano.");

        var game = new Game
        {
            Name = name,
            ReleaseYear = request.ReleaseYear,
            GenreId = genre.Id,
            IsActive = true
        };

        db.Games.Add(game);
        await db.SaveChangesAsync();

        return ServiceResult<GameResponse>.Ok(
            new GameResponse(game.Id, game.Name, game.ReleaseYear, game.GenreId, genre.Name, game.IsActive));
    }

    public async Task<ServiceResult<GameResponse>> UpdateGameAsync(Guid id, UpsertGameRequest request)
    {
        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == id);
        if (game is null)
            return ServiceResult<GameResponse>.Fail(ServiceError.NotFound, "Jogo não encontrado.");

        var name = request.Name.Trim();
        var genre = await db.Genres.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.GenreId);
        if (genre is null)
            return ServiceResult<GameResponse>.Fail(ServiceError.InvalidInput, "Gênero não encontrado.");

        var duplicate = await db.Games.AnyAsync(g =>
            g.Id != id && g.ReleaseYear == request.ReleaseYear && g.Name.ToLower() == name.ToLower());
        if (duplicate)
            return ServiceResult<GameResponse>.Fail(ServiceError.Conflict, "Já existe outro jogo com esse nome neste ano.");

        game.Name = name;
        game.ReleaseYear = request.ReleaseYear;
        game.GenreId = genre.Id;
        await db.SaveChangesAsync();

        return ServiceResult<GameResponse>.Ok(
            new GameResponse(game.Id, game.Name, game.ReleaseYear, game.GenreId, genre.Name, game.IsActive));
    }

    public async Task<ServiceResult<GameResponse>> UpdateGameStatusAsync(Guid id, bool isActive)
    {
        var game = await db.Games.Include(g => g.Genre).FirstOrDefaultAsync(g => g.Id == id);
        if (game is null)
            return ServiceResult<GameResponse>.Fail(ServiceError.NotFound, "Jogo não encontrado.");

        game.IsActive = isActive;
        await db.SaveChangesAsync();

        return ServiceResult<GameResponse>.Ok(
            new GameResponse(game.Id, game.Name, game.ReleaseYear, game.GenreId, game.Genre.Name, game.IsActive));
    }

    // --- Categories ---

    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(bool activeOnly)
    {
        var query = db.Categories.AsNoTracking();
        if (activeOnly)
            query = query.Where(c => c.IsActive);

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(
                c.Id, c.Name, c.Description, c.GenreId, c.Genre != null ? c.Genre.Name : null, c.IsActive))
            .ToListAsync();
    }

    public async Task<CategoryResponse?> GetCategoryByIdAsync(Guid id) =>
        await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryResponse(
                c.Id, c.Name, c.Description, c.GenreId, c.Genre != null ? c.Genre.Name : null, c.IsActive))
            .FirstOrDefaultAsync();

    public async Task<ServiceResult<CategoryResponse>> CreateCategoryAsync(UpsertCategoryRequest request)
    {
        var name = request.Name.Trim();
        var duplicate = await db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower());
        if (duplicate)
            return ServiceResult<CategoryResponse>.Fail(ServiceError.Conflict, "Já existe uma categoria com esse nome.");

        Genre? genre = null;
        if (request.GenreId.HasValue)
        {
            genre = await db.Genres.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.GenreId.Value);
            if (genre is null)
                return ServiceResult<CategoryResponse>.Fail(ServiceError.InvalidInput, "Gênero não encontrado.");
        }

        var category = new Category
        {
            Name = name,
            Description = request.Description.Trim(),
            GenreId = genre?.Id,
            IsActive = true
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return ServiceResult<CategoryResponse>.Ok(
            new CategoryResponse(category.Id, category.Name, category.Description, category.GenreId, genre?.Name, category.IsActive));
    }

    public async Task<ServiceResult<CategoryResponse>> UpdateCategoryAsync(Guid id, UpsertCategoryRequest request)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category is null)
            return ServiceResult<CategoryResponse>.Fail(ServiceError.NotFound, "Categoria não encontrada.");

        var name = request.Name.Trim();
        var duplicate = await db.Categories.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower());
        if (duplicate)
            return ServiceResult<CategoryResponse>.Fail(ServiceError.Conflict, "Já existe outra categoria com esse nome.");

        Genre? genre = null;
        if (request.GenreId.HasValue)
        {
            genre = await db.Genres.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.GenreId.Value);
            if (genre is null)
                return ServiceResult<CategoryResponse>.Fail(ServiceError.InvalidInput, "Gênero não encontrado.");
        }

        category.Name = name;
        category.Description = request.Description.Trim();
        category.GenreId = genre?.Id;
        await db.SaveChangesAsync();

        return ServiceResult<CategoryResponse>.Ok(
            new CategoryResponse(category.Id, category.Name, category.Description, category.GenreId, genre?.Name, category.IsActive));
    }

    public async Task<ServiceResult<CategoryResponse>> UpdateCategoryStatusAsync(Guid id, bool isActive)
    {
        var category = await db.Categories.Include(c => c.Genre).FirstOrDefaultAsync(c => c.Id == id);
        if (category is null)
            return ServiceResult<CategoryResponse>.Fail(ServiceError.NotFound, "Categoria não encontrada.");

        category.IsActive = isActive;
        await db.SaveChangesAsync();

        return ServiceResult<CategoryResponse>.Ok(
            new CategoryResponse(category.Id, category.Name, category.Description, category.GenreId, category.Genre?.Name, category.IsActive));
    }
}