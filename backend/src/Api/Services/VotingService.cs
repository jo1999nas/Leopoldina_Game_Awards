using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Services;

public class VotingService(AppDbContext db, TimeProvider timeProvider)
{
    public async Task<ServiceResult<ParticipationResponse>> GetParticipationAsync(Guid electionId, Guid userId)
    {
        var exists = await db.VotingRounds.AnyAsync(r => r.Id == electionId);
        if (!exists)
            return ServiceResult<ParticipationResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        var participation = await db.VoterParticipations
            .AsNoTracking()
            .Where(p => p.VotingRoundId == electionId && p.UserId == userId)
            .Select(p => new { p.SubmittedAt })
            .FirstOrDefaultAsync();

        return ServiceResult<ParticipationResponse>.Ok(
            participation is null
                ? new ParticipationResponse(false, null)
                : new ParticipationResponse(true, participation.SubmittedAt));
    }

    public async Task<IReadOnlyList<ParticipationHistoryItem>> GetMyParticipationsAsync(Guid userId) =>
        await db.VoterParticipations
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.SubmittedAt)
            .Select(p => new ParticipationHistoryItem(
                p.VotingRoundId,
                p.VotingRound.CategoryAward.AwardEdition.Year,
                p.VotingRound.CategoryAward.AwardEdition.Name,
                p.VotingRound.CategoryAward.Category.Name,
                p.VotingRound.Type.ToString(),
                p.SubmittedAt))
            .ToListAsync();

    public async Task<ServiceResult<ElectionStatsResponse>> GetElectionStatsAsync(Guid electionId)
    {
        var exists = await db.VotingRounds.AnyAsync(r => r.Id == electionId);
        if (!exists)
            return ServiceResult<ElectionStatsResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        var count = await db.VoterParticipations.CountAsync(p => p.VotingRoundId == electionId);
        return ServiceResult<ElectionStatsResponse>.Ok(new ElectionStatsResponse(electionId, count));
    }

    public async Task<ServiceResult<VoteConfirmationResponse>> VoteAsync(
        Guid electionId, Guid userId, VoteRequest request)
    {
        var now = timeProvider.GetUtcNow();

        var round = await db.VotingRounds
            .AsNoTracking()
            .Include(r => r.Options)
            .FirstOrDefaultAsync(r => r.Id == electionId);

        if (round is null)
            return ServiceResult<VoteConfirmationResponse>.Fail(ServiceError.NotFound, "Eleição não encontrada.");

        if (round.GetEffectiveStatus(now) != EffectiveRoundStatus.Open)
            return ServiceResult<VoteConfirmationResponse>.Fail(ServiceError.Conflict, "Esta eleição não está aberta para votação.");

        var expectedCount = round.Type == RoundType.Final ? 1 : Math.Min(5, round.Options.Count);
        var validationError = ValidateSelections(request.RankedOptionIds, round.Options, expectedCount);
        if (validationError is not null)
            return ServiceResult<VoteConfirmationResponse>.Fail(ServiceError.InvalidInput, validationError);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var participation = new VoterParticipation
            {
                VotingRoundId = electionId,
                UserId = userId,
                SubmittedAt = now
            };

            var ballot = new Ballot
            {
                Id = Guid.NewGuid(),
                VotingRoundId = electionId,
                Selections = request.RankedOptionIds
                    .Select((optionId, index) => new BallotSelection
                    {
                        VotingRoundId = electionId,
                        RoundOptionId = optionId,
                        Rank = (short)(index + 1)
                    })
                    .ToList()
            };

            db.VoterParticipations.Add(participation);
            db.Ballots.Add(ballot);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<VoteConfirmationResponse>.Ok(
                new VoteConfirmationResponse(electionId, now));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await tx.RollbackAsync();
            return ServiceResult<VoteConfirmationResponse>.Fail(ServiceError.Conflict, "Você já votou nesta eleição.");
        }
    }

    private static string? ValidateSelections(
        IReadOnlyList<Guid> rankedOptionIds,
        ICollection<RoundOption> validOptions,
        int expectedCount)
    {
        if (rankedOptionIds.Count != expectedCount)
            return $"Esta eleição exige exatamente {expectedCount} escolha(s).";

        if (rankedOptionIds.Distinct().Count() != expectedCount)
            return "Não é permitido repetir o mesmo jogo na cédula.";

        var validIds = validOptions.Select(o => o.Id).ToHashSet();
        if (rankedOptionIds.Any(id => !validIds.Contains(id)))
            return "Uma ou mais opções escolhidas não pertencem a esta eleição.";

        return null;
    }
}