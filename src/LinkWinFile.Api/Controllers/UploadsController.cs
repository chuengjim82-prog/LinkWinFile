using Microsoft.AspNetCore.Mvc;
using LinkWinFile.Dtos;
using LinkWinFile.Serv;

namespace LinkWinFile.Api.Controllers;

[ApiController]
[Route("api/file/uploads")]
public class UploadsController : ControllerBase
{
    private readonly IChunkedUploadService _uploads;

    public UploadsController(IChunkedUploadService uploads) => _uploads = uploads;

    [HttpPost("initiate")]
    public Task<InitiateUploadResultDto> Initiate([FromBody] InitiateUploadDto dto, CancellationToken ct) =>
        _uploads.InitiateAsync(dto, ct);

    [HttpPost("chunk")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<UploadChunkResultDto> Chunk([FromForm] string sessionKey, [FromForm] int partNumber, IFormFile? chunk, CancellationToken ct)
    {
        if (chunk == null || chunk.Length == 0) throw new BusinessException("分片数据不能为空");
        await using var stream = chunk.OpenReadStream();
        return await _uploads.UploadChunkAsync(sessionKey, partNumber, stream, chunk.Length, ct);
    }

    [HttpGet("{sessionKey}")]
    public Task<UploadStatusDto> Status(string sessionKey) => _uploads.GetStatusAsync(sessionKey);

    [HttpPost("complete")]
    public Task<CompleteUploadResultDto> Complete([FromBody] SessionKeyDto dto, CancellationToken ct) =>
        _uploads.CompleteAsync(dto.SessionKey, ct);

    [HttpPost("abort")]
    public Task Abort([FromBody] SessionKeyDto dto, CancellationToken ct) =>
        _uploads.AbortAsync(dto.SessionKey, ct);
}
