using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using ResuMatch.Application;
using ResuMatch.Application.DTOs;
using ResuMatch.Application.Exceptions;
using ResuMatch.Domain;

namespace ResuMatch.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/applications")]
    public class ApplicationsController : ControllerBase
    {
        private readonly ApplicationService _service;
        private readonly IStatusNotifier _notifier;

        /// <summary>Initialises the controller with its required dependencies.</summary>
        public ApplicationsController(ApplicationService service, IStatusNotifier notifier)
        {
            _service  = service;
            _notifier = notifier;
        }

        // ── Helper ────────────────────────────────────────────────────────────

        private Guid GetUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? throw new InvalidOperationException("User ID claim is missing from token.");
            return Guid.Parse(raw);
        }

        // ── POST /api/applications ────────────────────────────────────────────

        /// <summary>
        /// Creates a new job application with Status = "Pending".
        /// Returns the applicationId immediately — AI generation is a separate step.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<CreateJobApplicationResponse>> Create(
            [FromBody] CreateJobApplicationRequest request)
        {
            var userId = GetUserId();
            try
            {
                var result = await _service.CreateAsync(userId, request);
                return CreatedAtAction(nameof(GetById), new {id = result.ApplicationId}, result);
            }
            catch (DailyLimitExceededException ex)
            {
                return StatusCode(429, new { error = ex.Message });
            }
        }

        // ── POST /api/applications/{id}/generate ──────────────────────────────

        /// <summary>
        /// Triggers AI generation for an existing Pending application.
        /// Fetches the user's profile from the database — profile is never trusted from the frontend.
        /// Updates Status to "Completed" on success, "Failed" on error.
        /// </summary>
        [HttpPost("{id:guid}/generate")]
        public async Task<ActionResult<GenerateResponse>> Generate(Guid id)
        {
            var userId = GetUserId();

            try
            {
                var result = await _service.GenerateAsync(userId, id);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                // application not found or does not belong to this user
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                // e.g. profile not set up yet
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                // AI call failed — status already set to "Failed" in the service
                return StatusCode(502, new { error = "AI generation failed.", detail = ex.Message });
            }
        }

        // ── GET /api/applications ─────────────────────────────────────────────

        /// <summary>
        /// Returns all job applications for the authenticated user,
        /// ordered by most recent first. Lightweight — no AI content included.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<JobApplicationListDto>>> GetAll()
        {
            var userId = GetUserId();
            var result = await _service.ListAsync(userId);
            return Ok(result);
        }

        // ── GET /api/applications/usage/today ──────────────────────────────────

        /// <summary>
        /// Returns the user's application usage status for today.
        /// </summary>
        [HttpGet("usage/today")]
        public async Task<ActionResult<UsageStatusDto>> GetTodayUsage()
        {
            var userId = GetUserId();
            var result = await _service.GetTodayUsageAsync(userId);
            return Ok(result);
        }

        // ── GET /api/applications/{id} ────────────────────────────────────────
        
        /// <summary>
        /// Returns the full details of a specific application.
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<JobApplicationDetailDto>> GetById(Guid id)
        {
            var userId = GetUserId();
            var result = await _service.GetDetailAsync(userId, id);

            if (result is null)
                return NotFound(new { error = $"Application {id} not found." });

            return Ok(result);
        }

        // ── GET /api/applications/{id}/status ─────────────────────────────────

        /// <summary>
        /// Polls the current status of an application.
        /// Returns 200 with an <see cref="ApplicationStatusResponse"/> payload,
        /// or 404 if the application does not exist / does not belong to the caller.
        /// </summary>
        [HttpGet("{id:guid}/status")]
        public async Task<ActionResult<ApplicationStatusResponse>> GetStatus(Guid id)
        {
            var userId = GetUserId();
            var result = await _service.GetStatusAsync(userId, id);

            if (result is null)
                return NotFound(new { error = $"Application {id} not found." });

            return Ok(result);
        }

        // ── GET /api/applications/{id}/status/stream (SSE) ────────────────────

        /// <summary>
        /// Server-Sent Events endpoint. The client opens a persistent GET request
        /// and receives a single <c>data:</c> event when the background job finishes.
        /// <para>Event format: <c>data: {"applicationId":"...","status":"Completed"}\n\n</c></para>
        /// <para>If the job is already terminal (Completed / Failed) when the client
        /// connects, the event is sent immediately and the stream closes.</para>
        /// </summary>
        [HttpGet("{id:guid}/status/stream")]
        public async Task StreamStatus(Guid id, CancellationToken ct)
        {
            var userId = GetUserId();
            var current = await _service.GetStatusAsync(userId, id);

            if (current is null)
            {
                Response.StatusCode = 404;
                return;
            }

            // Disable response buffering so each event is flushed to the client immediately.
            HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

            Response.Headers["Content-Type"]      = "text/event-stream";
            Response.Headers["Cache-Control"]      = "no-cache";
            Response.Headers["X-Accel-Buffering"]  = "no";   // nginx / reverse proxy

            var isTerminal = current.Status is
                JobApplicationStatus.Completed or JobApplicationStatus.Failed;

            if (isTerminal)
            {
                // Job finished before the client connected — reply immediately.
                await WriteEventAsync(current, ct);
                return;
            }

            // Wait for the background service to call IStatusNotifier.Notify.
            try
            {
                var finalStatus = await _notifier.WaitForCompletionAsync(id, ct);
                await WriteEventAsync(
                    new ApplicationStatusResponse { ApplicationId = id, Status = finalStatus }, ct);
            }
            catch (OperationCanceledException)
            {
                // Client disconnected — nothing to write.
            }
        }

        // ── GET /api/applications/{id}/resume/download ───────────────────────────

        /// <summary>
        /// Streams the generated PDF resume as an attachment.
        /// Returns 409 Conflict if the AI is still processing.
        /// </summary>
        [HttpGet("{id:guid}/resume/download")]
        public Task<ActionResult> DownloadResume(Guid id) => DeliverFileAsync(id, isResume: true, inline: false);

        // ── GET /api/applications/{id}/cover-letter/download ─────────────────

        /// <summary>
        /// Streams the generated DOCX cover letter as an attachment.
        /// Returns 409 Conflict if the AI is still processing.
        /// </summary>
        [HttpGet("{id:guid}/cover-letter/download")]
        public Task<ActionResult> DownloadCoverLetter(Guid id) => DeliverFileAsync(id, isResume: false, inline: false);

        // ── GET /api/applications/{id}/resume/view ───────────────────────────

        /// <summary>
        /// Streams the generated PDF resume inline for browser preview.
        /// Returns 409 Conflict if the AI is still processing.
        /// </summary>
        [HttpGet("{id:guid}/resume/view")]
        public Task<ActionResult> ViewResume(Guid id) => DeliverFileAsync(id, isResume: true, inline: true);

        // ── Private helpers ───────────────────────────────────────────────────

        /// <summary>Shared file delivery logic enforcing status checks and auth.</summary>
        private async Task<ActionResult> DeliverFileAsync(Guid id, bool isResume, bool inline)
        {
            var userId = GetUserId();
            var application = await _service.GetApplicationAsync(userId, id);

            if (application is null)
                return NotFound(new { error = $"Application {id} not found." });

            if (application.Status is JobApplicationStatus.Pending or JobApplicationStatus.Processing)
                return StatusCode(409, new { error = "File not ready yet.", retryAfter = 5 });

            if (application.Status != JobApplicationStatus.Completed)
                return NotFound(new { error = "Files were not generated successfully for this application." });

            var filePath = isResume ? application.ResumePath : application.CoverLetterPath;

            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
                return NotFound(new { error = "File not found on disk." });

            var contentType = isResume 
                ? "application/pdf" 
                : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            var fileName = isResume ? "resume.pdf" : "cover-letter.docx";

            var stream = new System.IO.FileStream(filePath, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read);

            if (inline)
            {
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
                return File(stream, contentType);
            }

            return File(stream, contentType, fileName);
        }

        /// <summary>Writes a single SSE <c>data:</c> event and flushes the response.</summary>
        private async Task WriteEventAsync(ApplicationStatusResponse payload, CancellationToken ct)
        {
            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            await Response.WriteAsync($"data: {json}\n\n", ct);
            await Response.Body.FlushAsync(ct);
        }
    }
}
