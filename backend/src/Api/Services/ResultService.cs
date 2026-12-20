using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class ResultsService(AppDbContext db, TimeProvider timeProvider)
{
    public async Task<ServiceResult<TallyResponse>> TallyAsync(Guid electionId)
    {
        var now = timeProvider.GetUtcNow();
        var round = await db.VotingRounds
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.AwardEdition)
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.Category)
            .Include(r => r.Options).ThenInclude(o => o.Game).ThenInclude(g => g.Genre)
            .FirstOrDefaultAsync(r => r.Id == electionId);

        if (round is null)
            return ServiceResult<TallyResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        if (round.GetEffectiveStatus(now) != EffectiveRoundStatus.Closed)
            return ServiceResult<TallyResponse>.Fail(ServiceError.Conflict, "A apuração só pode ocorrer após o encerramento da eleição.");

        var scored = await ComputeScoredOptionsAsync(round);

        if (scored.Count == 0)
        {
            round.Status = RoundStatus.Voided;
            round.TalliedAt = now;
            await db.SaveChangesAsync();

            return ServiceResult<TallyResponse>.Ok(new TallyResponse(
                round.Id, round.Type.ToString(), round.Status.ToString(), now, null, []));
        }

        if (round.Type == RoundType.Nomination)
        {
            var finalists = SelectNominationFinalists(scored);
            await using var tx = await db.Database.BeginTransactionAsync();

            var finalRound = new VotingRound
            {
                CategoryAwardId = round.CategoryAwardId,
                Type = RoundType.Final,
                OpensAt = null,
                ClosesAt = null,
                Status = RoundStatus.Scheduled,
                Options = finalists.Select(f => new RoundOption { GameId = f.GameId }).ToList()
            };

            db.VotingRounds.Add(finalRound);
            round.Status = RoundStatus.Tallied;
            round.TalliedAt = now;

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var entries = finalists
                .Select((f, i) => new ResultEntryResponse(
                    f.GameId, f.GameName, f.ReleaseYear, f.GenreName, f.Points, f.VoteCount, i + 1, false))
                .ToList();

            return ServiceResult<TallyResponse>.Ok(new TallyResponse(
                round.Id, round.Type.ToString(), round.Status.ToString(), now, finalRound.Id, entries));
        }
        else
        {
            var entries = BuildFinalEntries(scored);
            round.Status = RoundStatus.Tallied;
            round.TalliedAt = now;
            await db.SaveChangesAsync();

            return ServiceResult<TallyResponse>.Ok(new TallyResponse(
                round.Id, round.Type.ToString(), round.Status.ToString(), now, null, entries));
        }
    }

    public async Task<ServiceResult<ElectionResponse>> PublishResultsAsync(Guid electionId)
    {
        var now = timeProvider.GetUtcNow();
        var round = await db.VotingRounds
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.AwardEdition)
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.Category)
            .Include(r => r.Options)
            .FirstOrDefaultAsync(r => r.Id == electionId);

        if (round is null)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        if (round.Status != RoundStatus.Tallied)
            return ServiceResult<ElectionResponse>.Fail(ServiceError.Conflict, "Somente eleições apuradas podem ter os resultados publicados.");

        round.Status = RoundStatus.Published;
        round.ResultsPublishedAt = now;
        await db.SaveChangesAsync();

        return ServiceResult<ElectionResponse>.Ok(new ElectionResponse(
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
            round.Options.Count));
    }

    public async Task<ServiceResult<ElectionResultsResponse>> GetElectionResultsAsync(Guid electionId)
    {
        var round = await db.VotingRounds
            .AsNoTracking()
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.AwardEdition)
            .Include(r => r.CategoryAward).ThenInclude(ca => ca.Category)
            .Include(r => r.Options).ThenInclude(o => o.Game).ThenInclude(g => g.Genre)
            .FirstOrDefaultAsync(r => r.Id == electionId);

        if (round is null || round.Status != RoundStatus.Published || !round.ResultsPublishedAt.HasValue)
            return ServiceResult<ElectionResultsResponse>.Fail(ServiceError.NotFound, "Resultados não disponíveis.");

        var scored = await ComputeScoredOptionsAsync(round);
        IReadOnlyList<ResultEntryResponse> entries;

        if (round.Type == RoundType.Nomination)
        {
            // Q7: indicação pública exibe apenas os finalistas, sem contagem de pontos/votos
            entries = SelectNominationFinalists(scored)
                .OrderBy(f => f.GameName)
                .Select(f => new ResultEntryResponse(
                    f.GameId, f.GameName, f.ReleaseYear, f.GenreName, null, null, null, false))
                .ToList();
        }
        else
        {
            entries = BuildFinalEntries(scored);
        }

        return ServiceResult<ElectionResultsResponse>.Ok(new ElectionResultsResponse(
            round.Id,
            round.CategoryAward.AwardEdition.Year,
            round.CategoryAward.AwardEdition.Name,
            round.CategoryAward.CategoryId,
            round.CategoryAward.Category.Name,
            round.Type.ToString(),
            round.ResultsPublishedAt.Value,
            entries));
    }

    public async Task<ServiceResult<IReadOnlyList<ElectionResultsResponse>>> GetEditionResultsAsync(Guid editionId)
    {
        var exists = await db.AwardEditions.AnyAsync(e => e.Id == editionId);
        if (!exists)
            return ServiceResult<IReadOnlyList<ElectionResultsResponse>>.Fail(ServiceError.NotFound, "Edição não encontrada.");

        var roundIds = await db.VotingRounds
            .AsNoTracking()
            .Where(r => r.CategoryAward.AwardEditionId == editionId
                && r.Type == RoundType.Final
                && r.Status == RoundStatus.Published)
            .OrderBy(r => r.CategoryAward.Category.Name)
            .Select(r => r.Id)
            .ToListAsync();

        var results = new List<ElectionResultsResponse>();
        foreach (var id in roundIds)
        {
            var res = await GetElectionResultsAsync(id);
            if (res.Succeeded && res.Value is not null)
                results.Add(res.Value);
        }

        return ServiceResult<IReadOnlyList<ElectionResultsResponse>>.Ok(results);
    }

    public async Task<ServiceResult<IReadOnlyList<CategoryWinnerResponse>>> GetCategoryWinnersAsync(Guid categoryId)
    {
        var exists = await db.Categories.AnyAsync(c => c.Id == categoryId);
        if (!exists)
            return ServiceResult<IReadOnlyList<CategoryWinnerResponse>>.Fail(ServiceError.NotFound, "Categoria não encontrada.");

        var roundIds = await db.VotingRounds
            .AsNoTracking()
            .Where(r => r.CategoryAward.CategoryId == categoryId
                && r.Type == RoundType.Final
                && r.Status == RoundStatus.Published)
            .OrderByDescending(r => r.CategoryAward.AwardEdition.Year)
            .Select(r => r.Id)
            .ToListAsync();

        var winners = new List<CategoryWinnerResponse>();
        foreach (var id in roundIds)
        {
            var res = await GetElectionResultsAsync(id);
            if (res.Succeeded && res.Value is not null)
            {
                winners.Add(new CategoryWinnerResponse(
                    res.Value.EditionYear,
                    res.Value.EditionName,
                    res.Value.VotingRoundId,
                    res.Value.Entries.Where(e => e.IsWinner).ToList()));
            }
        }

        return ServiceResult<IReadOnlyList<CategoryWinnerResponse>>.Ok(winners);
    }

    private sealed record ScoredOption(
        Guid GameId,
        string GameName,
        int ReleaseYear,
        string GenreName,
        int Points,
        int VoteCount);

    private async Task<List<ScoredOption>> ComputeScoredOptionsAsync(VotingRound round)
    {
        var rawScores = await db.BallotSelections
            .AsNoTracking()
            .Where(s => s.VotingRoundId == round.Id)
            .GroupBy(s => s.RoundOptionId)
            .Select(g => new
            {
                RoundOptionId = g.Key,
                Points = round.Type == RoundType.Nomination ? g.Sum(s => 6 - s.Rank) : g.Count(),
                VoteCount = g.Count()
            })
            .ToDictionaryAsync(x => x.RoundOptionId);

        return round.Options
            .Select(o =>
            {
                rawScores.TryGetValue(o.Id, out var score);
                return new ScoredOption(
                    o.GameId,
                    o.Game.Name,
                    o.Game.ReleaseYear,
                    o.Game.Genre.Name,
                    score?.Points ?? 0,
                    score?.VoteCount ?? 0);
            })
            .Where(s => s.Points > 0) // Jogo com 0 pontos nunca avança
            .OrderByDescending(s => s.Points)
            .ThenBy(s => s.GameName)
            .ToList();
    }

    private static List<ScoredOption> SelectNominationFinalists(List<ScoredOption> scored)
    {
        if (scored.Count <= 5)
            return scored;

        var fifthScore = scored[4].Points;
        return scored.Where(s => s.Points >= fifthScore).ToList();
    }

    private static List<ResultEntryResponse> BuildFinalEntries(List<ScoredOption> scored)
    {
        if (scored.Count == 0)
            return [];

        var topVotes = scored[0].VoteCount;
        var entries = new List<ResultEntryResponse>(scored.Count);
        var currentRank = 1;

        for (var i = 0; i < scored.Count; i++)
        {
            if (i > 0 && scored[i].VoteCount < scored[i - 1].VoteCount)
                currentRank = i + 1;

            var s = scored[i];
            entries.Add(new ResultEntryResponse(
                s.GameId, s.GameName, s.ReleaseYear, s.GenreName,
                null, s.VoteCount, currentRank, s.VoteCount == topVotes));
        }

        return entries;
    }
}