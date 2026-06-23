using System.ComponentModel.DataAnnotations;

namespace StudentPortal.Api.Models.DTOs.Requests;

public class UpdateScoresRequest
{
    [Range(0, 100, ErrorMessage = "Score must be between 0 and 100.")]
    public float? Week7Score { get; set; }

    [Range(0, 100, ErrorMessage = "Score must be between 0 and 100.")]
    public float? Week12Score { get; set; }

    [Range(0, 100, ErrorMessage = "Score must be between 0 and 100.")]
    public float? PrefinalScore { get; set; }

    [Range(0, 100, ErrorMessage = "Score must be between 0 and 100.")]
    public float? FinalScore { get; set; }

    [Required]
    public bool IsManualOverride { get; set; }

    public string? LetterGrade { get; set; }
}
