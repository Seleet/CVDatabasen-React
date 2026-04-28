using System.ComponentModel.DataAnnotations;

namespace CvDb.Api.Entities;

public class CandidateCv
{
    public int Id { get; set; }

    [MaxLength(100)]
    public required string FirstName { get; set; }

    [MaxLength(100)]
    public required string LastName { get; set; }

    [MaxLength(150)]
    public required string Email { get; set; }

    [MaxLength(50)]
    public required string Phone { get; set; }

    [MaxLength(1000)]
    public required string Skills { get; set; }

    [MaxLength(500)]
    public required string FileUrl { get; set; }

    [MaxLength(255)]
    public required string OriginalFileName { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
