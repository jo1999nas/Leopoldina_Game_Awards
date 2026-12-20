using Api.Data;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("api/editions")]
public class EditionsController(EditionService editions, ResultsService results) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EditionResponse>>> GetAll() =>
        Ok(await editions.GetAllAsync());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EditionResponse>> GetById(Guid id)
    {
        var edition = await editions.GetByIdAsync(id);
        return edition is null ? NotFound() : Ok(edition);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<EditionResponse>> Create(CreateEditionRequest request)
    {
        var result = await editions.CreateAsync(request);
        if (!result.Succeeded)
            return ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:guid}/categories")]
    public async Task<ActionResult<CategoryAwardResponse>> AddCategory(Guid id, AddCategoryToEditionRequest request)
    {
        var result = await editions.AddCategoryAsync(id, request.CategoryId);
        if (!result.Succeeded)
            return ToActionResult(result);

        return Created($"/api/editions/{id}", result.Value);
    }

    [HttpGet("{id:guid}/results")]
    public async Task<ActionResult<IReadOnlyList<ElectionResultsResponse>>> GetResults(Guid id) =>
        ToActionResult(await results.GetEditionResultsAsync(id));
}