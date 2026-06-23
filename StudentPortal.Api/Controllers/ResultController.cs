using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentPortal.Api.Models.DTOs.Requests;
using StudentPortal.Api.Services.Interfaces;

namespace StudentPortal.Api.Controllers;

[ApiController]
[Route("api")]
public class ResultController : ControllerBase
{
    private readonly IResultService _resultService;

    public ResultController(IResultService resultService)
    {
        _resultService = resultService;
    }

    private string GetCurrentKeycloakId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
               ?? User.FindFirst("sub")?.Value 
               ?? throw new UnauthorizedAccessException("User identification claim is missing.");
    }

    [HttpGet("students/me/results")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> GetMyResults()
    {
        try
        {
            var keycloakId = GetCurrentKeycloakId();
            var response = await _resultService.GetMyResultsAsync(keycloakId);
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

    [HttpGet("students/me/results/{semesterId:guid}")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> GetMyResultsForSemester(Guid semesterId)
    {
        try
        {
            var keycloakId = GetCurrentKeycloakId();
            var response = await _resultService.GetMyResultsAsync(keycloakId, semesterId);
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

    [HttpGet("sections/{sectionId:guid}/results")]
    [Authorize(Policy = "InstructorOnly")]
    public async Task<IActionResult> GetSectionResults(Guid sectionId)
    {
        try
        {
            var keycloakId = GetCurrentKeycloakId();
            var response = await _resultService.GetSectionResultsAsync(keycloakId, sectionId);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("results/{enrollmentId:guid}")]
    [Authorize(Policy = "InstructorOnly")]
    public async Task<IActionResult> UpdateResult(Guid enrollmentId, [FromBody] UpdateScoresRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var keycloakId = GetCurrentKeycloakId();
            await _resultService.UpdateResultAsync(keycloakId, enrollmentId, request);
            return Ok(new { message = "Result updated successfully." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("results/{enrollmentId:guid}/publish")]
    [Authorize(Roles = "instructor,admin")]
    public async Task<IActionResult> PublishResult(Guid enrollmentId)
    {
        try
        {
            var keycloakId = GetCurrentKeycloakId();
            var role = User.IsInRole("admin") ? "admin" : "instructor";
            await _resultService.PublishResultAsync(keycloakId, role, enrollmentId);
            return Ok(new { message = "Result published successfully." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
