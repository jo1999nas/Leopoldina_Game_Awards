using Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> ToActionResult<T>(ServiceResult<T> result) => result.Error switch
    {
        null => Ok(result.Value),
        ServiceError.NotFound => Problem(title: result.ErrorMessage, statusCode: StatusCodes.Status404NotFound),
        ServiceError.Conflict => Problem(title: result.ErrorMessage, statusCode: StatusCodes.Status409Conflict),
        ServiceError.InvalidInput => Problem(title: result.ErrorMessage, statusCode: StatusCodes.Status400BadRequest),
        _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
}