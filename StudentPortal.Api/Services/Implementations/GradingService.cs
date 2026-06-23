using Microsoft.EntityFrameworkCore;
using StudentPortal.Api.Data;
using StudentPortal.Api.Models.Entities;
using StudentPortal.Api.Services.Interfaces;

namespace StudentPortal.Api.Services.Implementations;

public class GradingService : IGradingService
{
    private readonly AppDbContext _context;

    public GradingService(AppDbContext context)
    {
        _context = context;
    }

    public async Task RecalculateResultAsync(Guid resultId)
    {
        var result = await _context.Results
            .Include(r => r.Enrollment)
                .ThenInclude(e => e!.Section)
                    .ThenInclude(s => s!.Course)
            .FirstOrDefaultAsync(r => r.Id == resultId);

        if (result == null)
        {
            throw new ArgumentException("Result not found.", nameof(resultId));
        }

        if (result.IsManualOverride)
        {
            return;
        }

        var enrollment = result.Enrollment;
        if (enrollment == null || enrollment.Section == null)
        {
            throw new InvalidOperationException("Enrollment or Section is missing for the result.");
        }

        var courseId = enrollment.Section.CourseId;

        // Find policy: course-specific first, fallback to default (CourseId is null)
        var policy = await _context.GradingPolicies.FirstOrDefaultAsync(p => p.CourseId == courseId)
                     ?? await _context.GradingPolicies.FirstOrDefaultAsync(p => p.CourseId == null);

        if (policy == null)
        {
            throw new InvalidOperationException("No grading policy found (default policy must be seeded).");
        }

        // Calculate total score
        float w7 = result.Week7Score ?? 0f;
        float w12 = result.Week12Score ?? 0f;
        float wpf = result.PrefinalScore ?? 0f;
        float wf = result.FinalScore ?? 0f;

        float totalScore = (w7 * policy.Week7Weight) + 
                           (w12 * policy.Week12Weight) + 
                           (wpf * policy.PrefinalWeight) + 
                           (wf * policy.FinalWeight);

        result.TotalScore = totalScore;

        // Lookup LetterGrade from GradeScale where totalScore falls within [MinPercent, MaxPercent]
        var scales = await _context.GradeScales.ToListAsync();
        var matchingScale = scales.FirstOrDefault(gs => 
            gs.MinPercent.HasValue && 
            gs.MaxPercent.HasValue && 
            totalScore >= gs.MinPercent.Value && 
            totalScore <= gs.MaxPercent.Value);

        if (matchingScale != null)
        {
            result.LetterGrade = matchingScale.Letter;
        }
        else
        {
            result.LetterGrade = "F";
        }

        _context.Results.Update(result);
        await _context.SaveChangesAsync();
    }

    public (bool IsValid, string? Reason) ValidatePolicyWeights(float w7, float w12, float wpf, float wf)
    {
        var sum = w7 + w12 + wpf + wf;
        if (Math.Abs(sum - 1.0f) > 0.001f)
        {
            return (false, $"Weights must sum to 1.0. Current sum: {sum}");
        }
        return (true, null);
    }

    public async Task<double> CalculateCumulativeGpaAsync(Guid studentId)
    {
        var results = await _context.Results
            .Include(r => r.Enrollment)
                .ThenInclude(e => e!.Section)
                    .ThenInclude(s => s!.Course)
            .Where(r => r.Enrollment!.StudentId == studentId && r.Published)
            .ToListAsync();

        double totalPoints = 0.0;
        int totalCredits = 0;

        foreach (var result in results)
        {
            if (string.IsNullOrEmpty(result.LetterGrade))
            {
                continue;
            }

            var scale = await _context.GradeScales
                .FirstOrDefaultAsync(gs => gs.Letter == result.LetterGrade);

            if (scale != null && scale.CountsTowardGpa && scale.GpaPoints.HasValue)
            {
                var creditHours = result.Enrollment?.Section?.Course?.CreditHours ?? 0;
                totalPoints += scale.GpaPoints.Value * creditHours;
                totalCredits += creditHours;
            }
        }

        if (totalCredits == 0)
        {
            return 0.0;
        }

        return totalPoints / totalCredits;
    }

    public string GetAcademicStanding(double gpa)
    {
        if (gpa >= 3.70) return "Excellent";
        if (gpa >= 3.30) return "Very Good";
        if (gpa >= 2.70) return "Good";
        if (gpa >= 2.00) return "Pass";
        return "Fail";
    }
}
