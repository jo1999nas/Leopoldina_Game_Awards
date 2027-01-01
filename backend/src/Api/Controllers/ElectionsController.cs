using System.Security.Claims;
using Api.Data;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("api/elections")]
public class ElectionsController(ElectionService elections, VotingService voting, ResultsService results) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ElectionResponse>>> GetAll([FromQuery] Guid? editionId) =>
        Ok(await elections.GetAllAsync(editionId));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ElectionResponse>> GetById(Guid id)
    {
        var election = await elections.GetByIdAsync(id);
        return election is null ? NotFound() : Ok(election);
    }

    [HttpGet("{id:guid}/options")]
    public async Task<ActionResult<IReadOnlyList<RoundOptionResponse>>> GetOptions(Guid id) =>
        ToActionResult(await elections.GetOptionsAsync(id));

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<ElectionResponse>> Create(CreateElectionRequest request)
    {
        var result = await elections.CreateNominationAsync(request);
        if (!result.Succeeded)
            return ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPut("{id:guid}/schedule")]
    public async Task<ActionResult<ElectionResponse>> Schedule(Guid id, ScheduleElectionRequest request) =>
        ToActionResult(await elections.ScheduleAsync(id, request));

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:guid}/refresh-options")]
    public async Task<ActionResult<ElectionResponse>> RefreshOptions(Guid id) =>
        ToActionResult(await elections.RefreshNominationOptionsAsync(id));

    [Authorize(Policy = "VoterOnly")]
    [HttpGet("{id:guid}/participation")]
    public async Task<ActionResult<ParticipationResponse>> GetParticipation(Guid id)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return ToActionResult(await voting.GetParticipationAsync(id, userId));
    }

    [Authorize(Policy = "VoterOnly")]
    [HttpPost("{id:guid}/vote")]
    public async Task<ActionResult<VoteConfirmationResponse>> Vote(Guid id, VoteRequest request)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await voting.VoteAsync(id, userId, request);
        if (!result.Succeeded)
            return ToActionResult(result);

        return Created($"/api/elections/{id}/participation", result.Value);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:guid}/tally")]
    public async Task<ActionResult<TallyResponse>> Tally(Guid id) =>
        ToActionResult(await results.TallyAsync(id));

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:guid}/publish-results")]
    public async Task<ActionResult<ElectionResponse>> PublishResults(Guid id) =>
        ToActionResult(await results.PublishResultsAsync(id));

    [HttpGet("{id:guid}/results")]
    public async Task<ActionResult<ElectionResultsResponse>> GetResults(Guid id) =>
        ToActionResult(await results.GetElectionResultsAsync(id));

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    [Authorize(Policy = "VoterOnly")]
    [HttpGet("my-participations")]
    public async Task<ActionResult<IReadOnlyList<ParticipationHistoryItem>>> GetMyParticipations()
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await voting.GetMyParticipationsAsync(userId));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("{id:guid}/stats")]
    public async Task<ActionResult<ElectionStatsResponse>> GetStats(Guid id) =>
        ToActionResult(await voting.GetElectionStatsAsync(id));
}