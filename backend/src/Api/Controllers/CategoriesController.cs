using Api.Data;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("api/categories")]
public class CategoriesController(CatalogService catalog, ResultsService results) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetAll([FromQuery] bool activeOnly = false) =>
        Ok(await catalog.GetCategoriesAsync(activeOnly));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> GetById(Guid id)
    {
        var category = await catalog.GetCategoryByIdAsync(id);
        return category is null ? NotFound() : Ok(category);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> Create(UpsertCategoryRequest request)
    {
        var result = await catalog.CreateCategoryAsync(request);
        if (!result.Succeeded)
            return ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Update(Guid id, UpsertCategoryRequest request) =>
        ToActionResult(await catalog.UpdateCategoryAsync(id, request));

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<CategoryResponse>> UpdateStatus(Guid id, UpdateStatusRequest request) =>
        ToActionResult(await catalog.UpdateCategoryStatusAsync(id, request.IsActive));
    
    [HttpGet("{id:guid}/winners")]
    public async Task<ActionResult<IReadOnlyList<CategoryWinnerResponse>>> GetWinners(Guid id) =>
        ToActionResult(await results.GetCategoryWinnersAsync(id));
}