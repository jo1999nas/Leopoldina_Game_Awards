using Api.Data;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("api/genres")]
public class GenresController(CatalogService catalog) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GenreResponse>>> GetAll() =>
        Ok(await catalog.GetGenresAsync());

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<GenreResponse>> Create(CreateGenreRequest request)
    {
        var result = await catalog.CreateGenreAsync(request);
        if (!result.Succeeded)
            return ToActionResult(result);

        return Created($"/api/genres/{result.Value!.Id}", result.Value);
    }
}