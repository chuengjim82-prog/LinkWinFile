using Microsoft.AspNetCore.Mvc;
using LinkWinFile.Dtos;
using LinkWinFile.Serv;

namespace LinkWinFile.Api.Controllers;

[ApiController]
[Route("api/file/buckets")]
public class BucketsController : ControllerBase
{
    private readonly IBucketService _buckets;

    public BucketsController(IBucketService buckets) => _buckets = buckets;

    [HttpGet]
    public Task<PagedResult<BucketDto>> Page([FromQuery] PagedQuery query) => _buckets.PageAsync(query);

    [HttpGet("list")]
    public Task<List<BucketDto>> List() => _buckets.ListAsync();

    [HttpGet("{id:int}")]
    public async Task<BucketDto> Get(int id) =>
        await _buckets.GetAsync(id) ?? throw new BusinessException("存储桶不存在", 404);

    [HttpPost]
    public Task<int> Create([FromBody] BucketSaveDto dto) => _buckets.CreateAsync(dto);

    [HttpPut("{id:int}")]
    public Task Update(int id, [FromBody] BucketSaveDto dto) => _buckets.UpdateAsync(id, dto);

    [HttpDelete("{id:int}")]
    public Task SoftDelete(int id) => _buckets.SoftDeleteAsync(id);

    [HttpDelete("{id:int}/purge")]
    public Task Delete(int id) => _buckets.DeleteAsync(id);
}
