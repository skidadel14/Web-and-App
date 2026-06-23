using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentPortal.Api.Data;
using StudentPortal.Api.Models.Entities;
using StudentPortal.Api.Services.Interfaces;

namespace StudentPortal.Api.Controllers;

[ApiController]
[Route("api/sections")]
public class SectionController : ControllerBase
{
    private readonly AppDbContext _context;

    public SectionController(AppDbContext context)
    {
        _context = context;
    }

    private string GetCurrentKeycloakId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
               ?? User.FindFirst("sub")?.Value 
               ?? throw new UnauthorizedAccessException("User identification claim is missing.");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetSections([FromQuery] Guid? semesterId, [FromServices] IRegistrationService registrationService)
    {
        var keycloakId = GetCurrentKeycloakId();
        
        if (User.IsInRole("student"))
        {
            if (semesterId == null)
            {
                return BadRequest(new { message = "semesterId query parameter is required for students." });
            }
            try
            {
                var response = await registrationService.GetAvailableSectionsAsync(keycloakId, semesterId.Value);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        if (User.IsInRole("admin"))
        {
            var sections = await _context.Sections
                .Include(s => s.Course)
                .Include(s => s.Instructor)
                .Include(s => s.Semester)
                .ToListAsync();
            return Ok(sections);
        }
        else if (User.IsInRole("instructor"))
        {
            var instructor = await _context.Instructors.FirstOrDefaultAsync(i => i.KeycloakId == keycloakId);
            if (instructor == null)
            {
                return Forbid("Instructor record not found.");
            }

            var sections = await _context.Sections
                .Include(s => s.Course)
                .Include(s => s.Instructor)
                .Include(s => s.Semester)
                .Where(s => s.InstructorId == instructor.Id)
                .ToListAsync();
            return Ok(sections);
        }

        return Forbid();
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreateSection([FromBody] Section model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // Validate InstructorId exists
        var instructorExists = await _context.Instructors.AnyAsync(i => i.Id == model.InstructorId);
        if (!instructorExists)
        {
            return BadRequest(new { message = "Instructor does not exist." });
        }

        // Validate CourseId exists
        var courseExists = await _context.Courses.AnyAsync(c => c.Id == model.CourseId);
        if (!courseExists)
        {
            return BadRequest(new { message = "Course does not exist." });
        }

        // Validate SemesterId exists
        var semesterExists = await _context.Semesters.AnyAsync(s => s.Id == model.SemesterId);
        if (!semesterExists)
        {
            return BadRequest(new { message = "Semester does not exist." });
        }

        model.Id = Guid.NewGuid();
        model.IsActive = true;

        await _context.Sections.AddAsync(model);
        await _context.SaveChangesAsync();

        return Created($"/api/sections/{model.Id}", model);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateSection(Guid id, [FromBody] Section model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var section = await _context.Sections.FindAsync(id);
        if (section == null)
        {
            return NotFound(new { message = "Section not found." });
        }

        // Validate InstructorId exists
        var instructorExists = await _context.Instructors.AnyAsync(i => i.Id == model.InstructorId);
        if (!instructorExists)
        {
            return BadRequest(new { message = "Instructor does not exist." });
        }

        // Validate CourseId exists
        var courseExists = await _context.Courses.AnyAsync(c => c.Id == model.CourseId);
        if (!courseExists)
        {
            return BadRequest(new { message = "Course does not exist." });
        }

        // Validate SemesterId exists
        var semesterExists = await _context.Semesters.AnyAsync(s => s.Id == model.SemesterId);
        if (!semesterExists)
        {
            return BadRequest(new { message = "Semester does not exist." });
        }

        section.CourseId = model.CourseId;
        section.InstructorId = model.InstructorId;
        section.SemesterId = model.SemesterId;
        section.ScheduleJson = model.ScheduleJson;
        section.Capacity = model.Capacity;
        section.IsActive = model.IsActive;

        _context.Sections.Update(section);
        await _context.SaveChangesAsync();

        return Ok(section);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteSection(Guid id)
    {
        var section = await _context.Sections.FindAsync(id);
        if (section == null)
        {
            return NotFound(new { message = "Section not found." });
        }

        section.IsActive = false;
        _context.Sections.Update(section);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Section soft-deleted successfully." });
    }
}
