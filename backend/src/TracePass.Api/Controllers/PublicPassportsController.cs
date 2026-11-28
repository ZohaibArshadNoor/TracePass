using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TracePass.Application.Public;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/public/passports")]
[AllowAnonymous]
[EnableRateLimiting("PublicPassport")]
public class PublicPassportsController : ControllerBase
{
    private readonly IPublicPassportService _publicPassportService;

    public PublicPassportsController(IPublicPassportService publicPassportService)
    {
        _publicPassportService = publicPassportService;
    }

    [HttpGet("{code}")]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken = default)
    {
        var passport = await _publicPassportService.GetByPassportCodeAsync(code, cancellationToken);
        return passport is null
            ? NotFound(new { message = $"Published passport '{code}' was not found." })
            : Ok(passport);
    }
}
