using Microsoft.AspNetCore.Mvc;
using LinkWinFile.Dtos;
using LinkWinFile.Serv;

namespace LinkWinFile.Api.Controllers;

[ApiController]
[Route("api/file/files")]
public class FilesController : ControllerBase
{
    private readonly IFileService _files;
    private readonly IObjectStore _store;

    public FilesController(IFileService files, IObjectStore store)
    {
        _files = files;
        _store = store;
    }

    [HttpGet]
    public Task<PagedResult<FileDto>> Page([FromQuery] FileQueryDto query) => _files.PageAsync(query);

    [HttpGet("{id:long}")]
    public async Task<FileDto> Get(long id) =>
        await _files.GetAsync(id) ?? throw new BusinessException("文件不存在", 404);

    [HttpGet("{id:long}/url")]
    public Task<string> Address(long id) => _files.GetUrlAsync(id);

    [HttpGet("{id:long}/content")]
    public async Task<IActionResult> Content(long id)
    {
        var (file, bucket, objectKey) = await _files.OpenAsync(id);
        var stream = await _store.OpenReadAsync(bucket.BucketName!, objectKey);
        return File(stream, string.IsNullOrWhiteSpace(file.FileType) ? "application/octet-stream" : file.FileType, file.FileNameO);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(128 * 1024 * 1024)]
    public async Task<UploadResultDto> Upload([FromForm] UploadFileDto meta, IFormFile? file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) throw new BusinessException("上传的文件不能为空");
        await using var stream = file.OpenReadStream();
        return await _files.UploadAsync(meta, file.FileName, file.ContentType, stream, ct);
    }

    [HttpPost("{id:long}/delete")]
    public Task Delete(long id, [FromBody] DeleteFileDto dto) => _files.DeleteAsync(id, dto);
}
