using Api.Data;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("api/games")]
public class GamesController(CatalogService catalog) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GameResponse>>> GetAll(
        [FromQuery] int? releaseYear,
        [FromQuery] Guid? genreId,
        [FromQuery] bool activeOnly = false) =>
        Ok(await catalog.GetGamesAsync(releaseYear, genreId, activeOnly));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GameResponse>> GetById(Guid id)
    {
        var game = await catalog.GetGameByIdAsync(id);
        return game is null ? NotFound() : Ok(game);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<GameResponse>> Create(UpsertGameRequest request)
    {
        var result = await catalog.CreateGameAsync(request);
        if (!result.Succeeded)
            return ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<GameResponse>> Update(Guid id, UpsertGameRequest request) =>
        ToActionResult(await catalog.UpdateGameAsync(id, request));

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<GameResponse>> UpdateStatus(Guid id, UpdateStatusRequest request) =>
        ToActionResult(await catalog.UpdateGameStatusAsync(id, request.IsActive));
}