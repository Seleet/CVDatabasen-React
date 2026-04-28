using CvDb.Api.Data;
using CvDb.Api.Dtos.Requests;
using CvDb.Api.Dtos.Responses;
using CvDb.Api.Entities;
using CvDb.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CvDb.Api.Services.Implementations;

public class CvService(AppDbContext dbContext, IFileStorageService fileStorageService) : ICvService
{
    public async Task<CandidateCvResponse> UploadAsync(UploadCvRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CvFile is null || request.CvFile.Length == 0)
        {
            throw new ArgumentException("CvFile is required.");
        }

        var normalizedSkills = NormalizeSkills(request.Skills);
        if (normalizedSkills.Count == 0)
        {
            throw new ArgumentException("At least one skill is required.");
        }

        var fileUrl = await fileStorageService.SaveAsync(request.CvFile, cancellationToken);

        var candidateCv = new CandidateCv
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Skills = string.Join(",", normalizedSkills),
            FileUrl = fileUrl,
            OriginalFileName = Path.GetFileName(request.CvFile.FileName)
        };

        dbContext.CandidateCvs.Add(candidateCv);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(candidateCv);
    }

    public async Task<IReadOnlyList<CandidateCvResponse>> SearchAsync(string skills, CancellationToken cancellationToken = default)
    {
        var requestedSkills = NormalizeSkills(skills);
        if (requestedSkills.Count == 0)
        {
            throw new ArgumentException("skills query parameter is required, for example: ?skills=azure,c#");
        }

        var allCandidates = await dbContext.CandidateCvs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return allCandidates
            .Where(candidate =>
            {
                var candidateSkills = NormalizeSkills(candidate.Skills);
                return requestedSkills.All(candidateSkills.Contains);
            })
            .Select(ToResponse)
            .ToList();
    }

    public async Task<CandidateCvResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var candidateCv = await dbContext.CandidateCvs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (candidateCv is null)
        {
            throw new KeyNotFoundException($"No candidate CV found with id {id}.");
        }

        return ToResponse(candidateCv);
    }

    private static HashSet<string> NormalizeSkills(string? skills)
    {
        if (string.IsNullOrWhiteSpace(skills))
        {
            return [];
        }

        return skills
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToLowerInvariant())
            .ToHashSet();
    }

    private static CandidateCvResponse ToResponse(CandidateCv candidateCv)
    {
        return new CandidateCvResponse
        {
            Id = candidateCv.Id,
            FirstName = candidateCv.FirstName,
            LastName = candidateCv.LastName,
            Email = candidateCv.Email,
            Phone = candidateCv.Phone,
            Skills = candidateCv.Skills,
            FileUrl = candidateCv.FileUrl,
            OriginalFileName = candidateCv.OriginalFileName,
            CreatedAtUtc = candidateCv.CreatedAtUtc
        };
    }
}
