using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class ElectionService(AppDbContext db, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<ElectionResponse>> GetAllAsync(Guid? editionId)
    {
        var now = timeProvider.GetUtcNow();
        var query = db.VotingRounds
            .AsNoTracking()
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.AwardEdition)
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.Category)
            .Include(r => r.Options)
            .AsQueryable();

        if (editionId.HasValue)
            query = query.Where(r => r.CategoryAward.AwardEditionId == editionId.Value);

        var rounds = await query
            .OrderByDescending(r => r.CategoryAward.AwardEdition.Year)
            .ThenBy(r => r.CategoryAward.Category.Name)
            .ThenBy(r => r.Type)
            .ToListAsync();

        return rounds.Select(r => ToResponse(r, now)).ToList();
    }

    public async Task<ElectionResponse?> GetByIdAsync(Guid id)
    {
        var round = await db.VotingRounds
            .AsNoTracking()
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.AwardEdition)
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.Category)
            .Include(r => r.Options)
            .FirstOrDefaultAsync(r => r.Id == id);

        return round is null ? null : ToResponse(round, timeProvider.GetUtcNow());
    }

    public async Task<ServiceResult<IReadOnlyList<RoundOptionResponse>>> GetOptionsAsync(Guid electionId)
    {
        var exists = await db.VotingRounds.AnyAsync(r => r.Id == electionId);
        if (!exists)
            return ServiceResult<IReadOnlyList<RoundOptionResponse>>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        var options = await db.RoundOptions
            .AsNoTracking()
            .Where(o => o.VotingRoundId == electionId)
            .OrderBy(o => o.Game.Name)
            .Select(o => new RoundOptionResponse(
                o.Id, o.GameId, o.Game.Name, o.Game.ReleaseYear, o.Game.Genre.Name))
            .ToListAsync();

        return ServiceResult<IReadOnlyList<RoundOptionResponse>>.Ok(options);
    }

    public async Task<ServiceResult<ElectionResponse>> CreateNominationAsync(CreateElectionRequest request)
    {
        var now = timeProvider.GetUtcNow();
        var opensAt = request.OpensAt.ToUniversalTime();
        var closesAt = request.ClosesAt.ToUniversalTime();

        var scheduleError = ValidateSchedule(opensAt, closesAt, now);
        if (scheduleError is not null)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.InvalidInput, scheduleError);

        var ca = await db.CategoryAwards
            .Include(x => x.AwardEdition)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == request.CategoryAwardId);

        if (ca is null)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.InvalidInput, "Categoria da edição não encontrada.");

        var alreadyExists = await db.VotingRounds
            .AnyAsync(r => r.CategoryAwardId == ca.Id && r.Type == RoundType.Nomination);
        if (alreadyExists)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.Conflict, "Já existe uma eleição de indicação para esta categoria nesta edição.");

        var eligibleGameIds = await GetEligibleGameIdsAsync(ca.AwardEdition.Year, ca.Category.GenreId);
        if (eligibleGameIds.Count == 0)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.InvalidInput, "Nenhum jogo ativo elegível encontrado para esta categoria e edição.");

        var round = new VotingRound
        {
            CategoryAwardId = ca.Id,
            CategoryAward = ca,
            Type = RoundType.Nomination,
            OpensAt = opensAt,
            ClosesAt = closesAt,
            Status = RoundStatus.Scheduled,
            Options = eligibleGameIds.Select(gid => new RoundOption { GameId = gid }).ToList()
        };

        db.VotingRounds.Add(round);
        await db.SaveChangesAsync();

        return ServiceResult<ElectionResponse>.Ok(ToResponse(round, now));
    }

    public async Task<ServiceResult<ElectionResponse>> ScheduleAsync(Guid id, ScheduleElectionRequest request)
    {
        var now = timeProvider.GetUtcNow();
        var opensAt = request.OpensAt.ToUniversalTime();
        var closesAt = request.ClosesAt.ToUniversalTime();

        var round = await LoadRoundForUpdateAsync(id);
        if (round is null)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        if (round.Status != RoundStatus.Scheduled || (round.OpensAt.HasValue && now >= round.OpensAt.Value))            
            return ServiceResult<ElectionResponse>.Fail(ServiceError.Conflict, "Não é possível alterar datas após a abertura da eleição.");

        var scheduleError = ValidateSchedule(opensAt, closesAt, now);
        if (scheduleError is not null)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.InvalidInput, scheduleError);

        round.OpensAt = opensAt;
        round.ClosesAt = closesAt;
        await db.SaveChangesAsync();

        return ServiceResult<ElectionResponse>.Ok(ToResponse(round, now));
    }

    public async Task<ServiceResult<ElectionResponse>> RefreshNominationOptionsAsync(Guid id)
    {
        var now = timeProvider.GetUtcNow();
        var round = await LoadRoundForUpdateAsync(id);
        if (round is null)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        if (round.Type != RoundType.Nomination)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.InvalidInput, "Apenas eleições de indicação podem atualizar opções do catálogo.");

        if (round.Status != RoundStatus.Scheduled || (round.OpensAt.HasValue && now >= round.OpensAt.Value))
            return ServiceResult<ElectionResponse>.Fail(ServiceError.Conflict, "As opções ficam congeladas após a abertura da eleição.");

        var eligibleGameIds = await GetEligibleGameIdsAsync(
            round.CategoryAward.AwardEdition.Year,
            round.CategoryAward.Category.GenreId);

        if (eligibleGameIds.Count == 0)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.InvalidInput, "Nenhum jogo ativo elegível encontrado.");

        db.RoundOptions.RemoveRange(round.Options);
        round.Options = eligibleGameIds.Select(gid => new RoundOption
        {
            VotingRoundId = round.Id,
            GameId = gid
        }).ToList();

        await db.SaveChangesAsync();

        return ServiceResult<ElectionResponse>.Ok(ToResponse(round, now));
    }

    private Task<VotingRound?> LoadRoundForUpdateAsync(Guid id) =>
        db.VotingRounds
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.AwardEdition)
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.Category)
            .Include(r => r.Options)
            .FirstOrDefaultAsync(r => r.Id == id);

    private Task<List<Guid>> GetEligibleGameIdsAsync(int year, Guid? genreId) =>
        db.Games
            .AsNoTracking()
            .Where(g => g.IsActive && g.ReleaseYear == year && (!genreId.HasValue || g.GenreId == genreId.Value))
            .Select(g => g.Id)
            .ToListAsync();

    private static string? ValidateSchedule(DateTimeOffset opensAt, DateTimeOffset closesAt, DateTimeOffset now)
    {
        if (closesAt <= opensAt)
            return "A data de encerramento deve ser posterior à abertura.";
        if (closesAt <= now)
            return "A data de encerramento deve estar no futuro.";
        return null;
    }

    private static ElectionResponse ToResponse(VotingRound round, DateTimeOffset now) => new(
        round.Id,
        round.CategoryAwardId,
        round.CategoryAward.AwardEditionId,
        round.CategoryAward.AwardEdition.Year,
        round.CategoryAward.AwardEdition.Name,
        round.CategoryAward.CategoryId,
        round.CategoryAward.Category.Name,
        round.Type.ToString(),
        round.Status.ToString(),
        round.GetEffectiveStatus(now).ToString(),
        round.OpensAt,
        round.ClosesAt,
        round.TalliedAt,
        round.ResultsPublishedAt,
        round.Options.Count);
}