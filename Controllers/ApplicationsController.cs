using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ApplicationsController(AppDbContext db) => _db = db;

    [HttpPost("apply")]
    [Authorize(Roles = "Candidate")]
    public async Task<IActionResult> Apply([FromBody] ApplyDto model)
    {
        string? userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
        bool jobExists = await _db.Jobs.AnyAsync(j => j.Id == model.JobId);
        if (!jobExists) return NotFound("Job not found");

        bool alreadyApplied = await _db.Applications.AnyAsync(a =>
            a.JobId == model.JobId && a.CandidateEmail == userEmail);
        if (alreadyApplied) return BadRequest("You have already applied for this job");

        Application application = new Application
        {
            JobId = model.JobId,
            CandidateEmail = userEmail!,
            AppliedAt = DateTime.UtcNow
        };

        _db.Applications.Add(application);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Application submitted successfully!" });
    }

    [HttpGet("my-applicants")]
    [Authorize(Roles = "Company")]
    public async Task<IActionResult> GetDashboard()
    {
        string? companyId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var results = await _db.Jobs
            .Where(j => j.PostedByUserId == companyId)
            .Select(j => new
            {
                JobTitle = j.Title,
                TotalApplicants = _db.Applications.Count(a => a.JobId == j.Id),
                Applicants = _db.Applications
                    .Where(a => a.JobId == j.Id)
                    .Select(a => new { a.CandidateEmail, a.AppliedAt })
                    .ToList()
            })
            .ToListAsync();

        return Ok(results);
    }
}

public record ApplyDto(int JobId);