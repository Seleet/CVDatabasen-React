using CvDb.Api.Dtos.Requests;
using CvDb.Api.Dtos.Responses;

namespace CvDb.Api.Services.Interfaces;

public interface ICvService
{
    Task<CandidateCvResponse> UploadAsync(UploadCvRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CandidateCvResponse>> SearchAsync(string skills, CancellationToken cancellationToken = default);
    Task<CandidateCvResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
