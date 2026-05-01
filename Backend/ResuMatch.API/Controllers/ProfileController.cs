using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResuMatch.Application;
using ResuMatch.Application.DTOs;
using ResuMatch.Domain;

namespace ResuMatch.API.Controllers
{
    [ApiController]
    [Route("api/profile")]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly IAppDbContext _db;

        public ProfileController(IAppDbContext db)
        {
            _db = db;
        }

        // ── Private Helpers ──────────────────────────────────────────────────

        /// <summary>Extracts the authenticated user's Guid from the JWT claim.</summary>
        private Guid GetUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? throw new InvalidOperationException("User ID claim is missing from token.");
            return Guid.Parse(raw);
        }

        /// <summary>Maps a UserProfile entity (with navigation loaded) to its response DTO.</summary>
        private static UserProfileDto MapProfile(UserProfile profile) => new()
        {
            Id = profile.Id,
            FullName = profile.FullName,
            Email = profile.User?.Email ?? string.Empty,
            Phone = profile.Phone,
            Summary = profile.Summary,
            Skills = profile.Skills,
            WorkExperiences = profile.WorkExperiences
                .Select(w => new WorkExperienceDto
                {
                    Id = w.Id,
                    JobTitle = w.JobTitle,
                    CompanyName = w.CompanyName,
                    BulletPoints = w.BulletPoints,
                    StartMonth = w.StartMonth,
                    StartYear = w.StartYear,
                    EndMonth = w.EndMonth,
                    EndYear = w.EndYear,
                    IsCurrent = w.IsCurrent
                }).ToList(),
            Educations = profile.Educations
                .Select(e => new EducationDto
                {
                    Id = e.Id,
                    ProgrammeName = e.ProgrammeName,
                    InstitutionName = e.InstitutionName,
                    StartMonth = e.StartMonth,
                    StartYear = e.StartYear,
                    EndMonth = e.EndMonth,
                    EndYear = e.EndYear
                }).ToList()
        };

        // ── GET /api/profile ─────────────────────────────────────────────────

        /// <summary>
        /// Returns the full profile for the authenticated user, including all
        /// work experiences, education entries, and skills. Creates an empty
        /// profile automatically on first access — the frontend never gets a 404.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<UserProfileDto>> GetProfile()
        {
            var userId = GetUserId();

            var profile = await _db.Profiles
                .Include(p => p.User)
                .Include(p => p.WorkExperiences)
                .Include(p => p.Educations)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
            {
                // Auto-upsert: first login creates an empty profile
                profile = new UserProfile { Id = Guid.NewGuid(), UserId = userId };
                _db.Profiles.Add(profile);
                await _db.SaveChangesAsync();
            }

            return Ok(MapProfile(profile));
        }

        // ── PUT /api/profile/basic-info ───────────────────────────────────────

        /// <summary>Updates FullName, Phone, and Email.</summary>
        [HttpPut("basic-info")]
        public async Task<IActionResult> UpdateBasicInfo([FromBody] UpdateBasicInfoDto dto)
        {
            var userId = GetUserId();

            var profile = await _db.Profiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
                return NotFound(new { error = "Profile not found. Call GET /api/profile first." });

            profile.FullName = dto.FullName;
            profile.Phone = dto.Phone;
            
            if (profile.User != null)
            {
                profile.User.Email = dto.Email;
            }

            await _db.SaveChangesAsync();

            return Ok(new
            {
                fullName = profile.FullName,
                email = profile.User?.Email,
                phone = profile.Phone
            });
        }

        // ── PUT /api/profile/summary ──────────────────────────────────────────

        /// <summary>Replaces the professional summary text.</summary>
        [HttpPut("summary")]
        public async Task<IActionResult> UpdateSummary([FromBody] UpdateSummaryDto dto)
        {
            var userId = GetUserId();

            var profile = await _db.Profiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
                return NotFound(new { error = "Profile not found. Call GET /api/profile first." });

            profile.Summary = dto.Summary;
            await _db.SaveChangesAsync();

            return NoContent();
        }

        // ── PUT /api/profile/skills ───────────────────────────────────────────

        /// <summary>Replaces the entire skills list (simple string array).</summary>
        [HttpPut("skills")]
        public async Task<IActionResult> UpdateSkills([FromBody] UpdateSkillsDto dto)
        {
            var userId = GetUserId();

            var profile = await _db.Profiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
                return NotFound(new { error = "Profile not found. Call GET /api/profile first." });

            profile.Skills = dto.Skills;
            await _db.SaveChangesAsync();

            return NoContent();
        }

        // ── POST /api/profile/experiences ─────────────────────────────────────

        /// <summary>Adds a new work experience entry to the profile.</summary>
        [HttpPost("experiences")]
        public async Task<ActionResult<WorkExperienceDto>> AddExperience([FromBody] CreateWorkExperienceDto dto)
        {
            var userId = GetUserId();

            var profile = await _db.Profiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
                return NotFound(new { error = "Profile not found. Call GET /api/profile first." });

            var experience = new WorkExperience
            {
                Id           = Guid.NewGuid(),
                UserProfileId = profile.Id,
                JobTitle      = dto.JobTitle,
                CompanyName   = dto.CompanyName,
                BulletPoints  = dto.BulletPoints,
                StartMonth    = dto.StartMonth,
                StartYear     = dto.StartYear,
                IsCurrent     = dto.IsCurrent,
                // Nullify end date if the position is current
                EndMonth      = dto.IsCurrent ? null : dto.EndMonth,
                EndYear       = dto.IsCurrent ? null : dto.EndYear
            };

            _db.WorkExperiences.Add(experience);
            await _db.SaveChangesAsync();

            var result = new WorkExperienceDto
            {
                Id           = experience.Id,
                JobTitle     = experience.JobTitle,
                CompanyName  = experience.CompanyName,
                BulletPoints = experience.BulletPoints,
                StartMonth   = experience.StartMonth,
                StartYear    = experience.StartYear,
                EndMonth     = experience.EndMonth,
                EndYear      = experience.EndYear,
                IsCurrent    = experience.IsCurrent
            };

            return CreatedAtAction(nameof(GetProfile), result);
        }

        // ── PUT /api/profile/experiences/{id} ─────────────────────────────────

        /// <summary>
        /// Replaces a work experience entry by ID.
        /// Returns 404 for both missing and unauthorised entries (avoids leaking existence).
        /// </summary>
        [HttpPut("experiences/{id:guid}")]
        public async Task<IActionResult> UpdateExperience(Guid id, [FromBody] UpdateWorkExperienceDto dto)
        {
            var userId = GetUserId();

            // Ownership check: join through UserProfile to confirm this entry belongs to the caller
            var experience = await _db.WorkExperiences
                .Include(w => w.UserProfile)
                .FirstOrDefaultAsync(w => w.Id == id && w.UserProfile.UserId == userId);

            if (experience == null) return NotFound();

            experience.JobTitle     = dto.JobTitle;
            experience.CompanyName  = dto.CompanyName;
            experience.BulletPoints = dto.BulletPoints;
            experience.StartMonth   = dto.StartMonth;
            experience.StartYear    = dto.StartYear;
            experience.IsCurrent    = dto.IsCurrent;
            experience.EndMonth     = dto.IsCurrent ? null : dto.EndMonth;
            experience.EndYear      = dto.IsCurrent ? null : dto.EndYear;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ── DELETE /api/profile/experiences/{id} ──────────────────────────────

        /// <summary>Removes a work experience entry by ID.</summary>
        [HttpDelete("experiences/{id:guid}")]
        public async Task<IActionResult> DeleteExperience(Guid id)
        {
            var userId = GetUserId();

            var experience = await _db.WorkExperiences
                .Include(w => w.UserProfile)
                .FirstOrDefaultAsync(w => w.Id == id && w.UserProfile.UserId == userId);

            if (experience == null) return NotFound();

            _db.WorkExperiences.Remove(experience);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ── POST /api/profile/education ───────────────────────────────────────

        /// <summary>Adds a new education entry to the profile.</summary>
        [HttpPost("education")]
        public async Task<ActionResult<EducationDto>> AddEducation([FromBody] CreateEducationDto dto)
        {
            var userId = GetUserId();

            var profile = await _db.Profiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
                return NotFound(new { error = "Profile not found. Call GET /api/profile first." });

            var education = new Education
            {
                Id              = Guid.NewGuid(),
                UserProfileId   = profile.Id,
                ProgrammeName   = dto.ProgrammeName,
                InstitutionName = dto.InstitutionName,
                StartMonth      = dto.StartMonth,
                StartYear       = dto.StartYear,
                EndMonth        = dto.EndMonth,
                EndYear         = dto.EndYear
            };

            _db.Educations.Add(education);
            await _db.SaveChangesAsync();

            var result = new EducationDto
            {
                Id              = education.Id,
                ProgrammeName   = education.ProgrammeName,
                InstitutionName = education.InstitutionName,
                StartMonth      = education.StartMonth,
                StartYear       = education.StartYear,
                EndMonth        = education.EndMonth,
                EndYear         = education.EndYear
            };

            return CreatedAtAction(nameof(GetProfile), result);
        }

        // ── PUT /api/profile/education/{id} ──────────────────────────────────

        /// <summary>Replaces an education entry by ID.</summary>
        [HttpPut("education/{id:guid}")]
        public async Task<IActionResult> UpdateEducation(Guid id, [FromBody] UpdateEducationDto dto)
        {
            var userId = GetUserId();

            var education = await _db.Educations
                .Include(e => e.UserProfile)
                .FirstOrDefaultAsync(e => e.Id == id && e.UserProfile.UserId == userId);

            if (education == null) return NotFound();

            education.ProgrammeName   = dto.ProgrammeName;
            education.InstitutionName = dto.InstitutionName;
            education.StartMonth      = dto.StartMonth;
            education.StartYear       = dto.StartYear;
            education.EndMonth        = dto.EndMonth;
            education.EndYear         = dto.EndYear;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ── DELETE /api/profile/education/{id} ───────────────────────────────

        /// <summary>Removes an education entry by ID.</summary>
        [HttpDelete("education/{id:guid}")]
        public async Task<IActionResult> DeleteEducation(Guid id)
        {
            var userId = GetUserId();

            var education = await _db.Educations
                .Include(e => e.UserProfile)
                .FirstOrDefaultAsync(e => e.Id == id && e.UserProfile.UserId == userId);

            if (education == null) return NotFound();

            _db.Educations.Remove(education);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
