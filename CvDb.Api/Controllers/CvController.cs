using CvDb.Api.Dtos.Requests;
using CvDb.Api.Dtos.Responses;
using CvDb.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CvDb.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CvController(ICvService cvService) : ControllerBase
{
    [HttpPost("upload")]
    public async Task<ActionResult<CandidateCvResponse>> Upload([FromForm] UploadCvRequest request, CancellationToken cancellationToken)
    {
        var created = await cvService.UploadAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<CandidateCvResponse>>> Search([FromQuery] string skills, CancellationToken cancellationToken)
    {
        var matches = await cvService.SearchAsync(skills, cancellationToken);
        return Ok(matches);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CandidateCvResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var candidate = await cvService.GetByIdAsync(id, cancellationToken);
        return Ok(candidate);
    }
}
