using Domain.Results;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult FromResult<T>(ResultsData<T> result) =>
        result.IsSuccess ? Ok(result) : BadRequest(result);
}
