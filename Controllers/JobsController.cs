using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPlatform.backend.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class JobsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public JobsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetJobs([FromQuery] string? search, [FromQuery] string? category)
        {
            IQueryable<Job> query = _db.Jobs.AsQueryable();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(j => j.Title.Contains(search) || j.CompanyName.Contains(search));
            }

            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                query = query.Where(j => j.Category == category);
            }

            List<Job> jobs = await query.OrderByDescending(j => j.CreatedAt).ToListAsync();
            return Ok(jobs);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetJob(int id)
        {
            Job? job = await _db.Jobs.FindAsync(id);
            if (job == null)
            {
                return NotFound();
            }

            return Ok(job);
        }

        [HttpPost]
        [Authorize(Roles = "Company")]
        public async Task<IActionResult> CreateJob([FromBody] JobDto model)
        {
            string? userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            Job job = new Job
            {
                Title = model.Title,
                Description = model.Description,
                CompanyName = model.CompanyName,
                Category = model.Category,
                PostedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _db.Jobs.Add(job);
            await _db.SaveChangesAsync();
            return Ok(job);
        }
    }

    public record JobDto(string Title, string Description, string CompanyName, string Category);