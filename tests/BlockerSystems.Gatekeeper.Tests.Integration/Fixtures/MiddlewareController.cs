using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Perimeter;
using Microsoft.AspNetCore.Mvc;

namespace BlockerSystems.Gatekeeper.Tests.Integration.Fixtures;

[ApiController]
[Route("controller")]
[Bouncer<MarkerMiddleware>]
public sealed class MiddlewareController : ControllerBase
{
    [HttpGet("inherited")]
    public IActionResult Inherited() => Ok();

    [HttpGet("denied")]
    [Bouncer<MarkerMiddleware>(Permission = Permission.Deny)]
    public IActionResult Denied() => Ok();

    [HttpGet("post-only")]
    [HttpPost("post-only")]
    [Bouncer<MarkerMiddleware>(Method = Method.Post)]
    public IActionResult PostOnly() => Ok();
}
