using Api.Data;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("api/elections")]
public class ElectionsController(ElectionService elections) : ApiControllerBase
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
}