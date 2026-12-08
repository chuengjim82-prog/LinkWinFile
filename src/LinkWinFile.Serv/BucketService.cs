using LinkWinFile.Dtos;
using LinkWinFile.Ent;
using LinkWinFile.Repo;

namespace LinkWinFile.Serv;

public interface IBucketService
{
    Task<BucketDto?> GetAsync(int id);
    Task<List<BucketDto>> ListAsync();
    Task<PagedResult<BucketDto>> PageAsync(PagedQuery query);
    Task<int> CreateAsync(BucketSaveDto dto);
    Task UpdateAsync(int id, BucketSaveDto dto);
    Task SoftDeleteAsync(int id);
    Task DeleteAsync(int id);
}

public class BucketService : IBucketService
{
    private readonly FileRepository _repo;

    public BucketService(FileRepository repo) => _repo = repo;

    public async Task<BucketDto?> GetAsync(int id)
    {
        var entity = await _repo.GetAsync<FileBucket>(id);
        return entity == null ? null : Map(entity);
    }

    public async Task<List<BucketDto>> ListAsync()
    {
        var items = await _repo.Select<FileBucket>().Where(x => x.IsDeleted != true).OrderByDescending(x => x.Id).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<PagedResult<BucketDto>> PageAsync(PagedQuery query)
    {
        var select = _repo.Select<FileBucket>().Where(x => x.IsDeleted != true);
        var keyword = query.Keyword?.Trim();
        if (!string.IsNullOrEmpty(keyword))
            select = select.Where(x => (x.BucketName != null && x.BucketName.Contains(keyword)) || (x.BindDomain != null && x.BindDomain.Contains(keyword)));

        var total = await select.CountAsync();
        var items = await select.OrderByDescending(x => x.Id).Page(query.Page, query.Size).ToListAsync();
        return new PagedResult<BucketDto> { Total = total, Items = items.Select(Map).ToList() };
    }

    public async Task<int> CreateAsync(BucketSaveDto dto)
    {
        var name = RequireName(dto.BucketName);
        var domain = NormalizeDomain(dto.BindDomain);
        var exists = await _repo.Select<FileBucket>().Where(x => x.BucketName == name && x.IsDeleted != true).AnyAsync();
        if (exists) throw new BusinessException("存储桶名称已存在");

        var id = await _repo.InsertAsync(new FileBucket
        {
            BucketName = name,
            BindDomain = domain,
            IsDeleted = false,
            CreateTime = DateTime.Now
        });
        return (int)id;
    }

    public async Task UpdateAsync(int id, BucketSaveDto dto)
    {
        var entity = await _repo.GetAsync<FileBucket>(id) ?? throw new BusinessException("存储桶不存在", 404);
        var name = RequireName(dto.BucketName);
        var duplicated = await _repo.Select<FileBucket>()
            .Where(x => x.Id != id && x.BucketName == name && x.IsDeleted != true)
            .AnyAsync();
        if (duplicated) throw new BusinessException("存储桶名称已存在");
        entity.BucketName = name;
        entity.BindDomain = NormalizeDomain(dto.BindDomain);
        await _repo.UpdateAsync(entity);
    }

    public async Task SoftDeleteAsync(int id)
    {
        var entity = await _repo.GetAsync<FileBucket>(id) ?? throw new BusinessException("存储桶不存在", 404);
        entity.IsDeleted = true;
        entity.DeleteTime = DateTime.Now;
        await _repo.UpdateAsync(entity);
    }

    public async Task DeleteAsync(int id)
    {
        var used = await _repo.Select<FileForm>().Where(x => x.ButcketId == id && x.IsDeleted != true).AnyAsync();
        if (used) throw new BusinessException("存储桶下仍有文件，不能物理删除");
        var rows = await _repo.DeleteAsync<FileBucket>(id);
        if (rows == 0) throw new BusinessException("存储桶不存在", 404);
    }

    public static string RequireName(string? name)
    {
        var value = name?.Trim() ?? "";
        if (value.Length is < 2 or > 50) throw new BusinessException("存储桶名称长度为 2 到 50 个字符");
        return value;
    }

    private static string? NormalizeDomain(string? domain)
    {
        var value = domain?.Trim();
        if (string.IsNullOrEmpty(value)) throw new BusinessException("请填写绑定域名");
        if (value.Length > 100) throw new BusinessException("绑定域名不能超过 100 个字符");
        return value;
    }

    private static BucketDto Map(FileBucket entity) => new()
    {
        Id = entity.Id,
        BucketName = entity.BucketName,
        BindDomain = entity.BindDomain,
        IsDeleted = entity.IsDeleted,
        CreateTime = entity.CreateTime,
        DeleteTime = entity.DeleteTime
    };
}
