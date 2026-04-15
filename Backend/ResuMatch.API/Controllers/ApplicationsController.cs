using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResuMatch.Application;

namespace ResuMatch.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/applications")]
    public class ApplicationsController : ControllerBase
    {
        private readonly ApplicationService _service;

        public ApplicationsController(ApplicationService service)
        {
            _service = service;
        }

        public class CreateApplicationRequest
        {
            public string Profile { get; set; } = string.Empty;
            public string Jd { get; set; } = string.Empty;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateApplicationRequest req)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return Unauthorized("Invalid user token");
            }

            var result = await _service.Run(userId, req.Profile, req.Jd);

            return Ok(result);
        }
    }
}
