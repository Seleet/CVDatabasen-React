using System.ComponentModel.DataAnnotations;

namespace CvDb.Api.Dtos.Requests;

public class UploadCvRequest
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Skills { get; set; } = string.Empty;

    [Required]
    public IFormFile? CvFile { get; set; }
}
