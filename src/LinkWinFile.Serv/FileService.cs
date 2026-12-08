using LinkWinFile.Dtos;
using LinkWinFile.Ent;
using LinkWinFile.Repo;

namespace LinkWinFile.Serv;

public interface IFileService
{
    Task<PagedResult<FileDto>> PageAsync(FileQueryDto query);
    Task<FileDto?> GetAsync(long id);
    Task<string> GetUrlAsync(long id);
    Task<UploadResultDto> UploadAsync(UploadFileDto meta, string originalName, string? contentType, Stream content, CancellationToken ct = default);
    Task<(FileForm file, FileBucket bucket, string objectKey)> OpenAsync(long id);
    Task DeleteAsync(long id, DeleteFileDto dto, CancellationToken ct = default);
}

public class FileService : IFileService
{
    private readonly FileRepository _repo;
    private readonly IObjectStore _store;

    public FileService(FileRepository repo, IObjectStore store)
    {
        _repo = repo;
        _store = store;
    }

    public async Task<PagedResult<FileDto>> PageAsync(FileQueryDto query)
    {
        var select = _repo.Select<FileForm, FileBucket>()
            .LeftJoin((file, bucket) => file.ButcketId == bucket.Id)
            .Where((file, _) => file.IsDeleted != true);

        if (query.BucketId is > 0)
            select = select.Where((file, _) => file.ButcketId == query.BucketId);

        var keyword = query.Keyword?.Trim();
        if (!string.IsNullOrEmpty(keyword))
        {
            select = select.Where((file, bucket) =>
                (file.FileNameO != null && file.FileNameO.Contains(keyword)) ||
                (file.AppName != null && file.AppName.Contains(keyword)) ||
                (file.OwnerKey != null && file.OwnerKey.Contains(keyword)) ||
                (bucket.BucketName != null && bucket.BucketName.Contains(keyword)));
        }

        var total = await select.CountAsync();
        var rows = await select.OrderByDescending((file, _) => file.Id).Page(query.Page, query.Size).ToListAsync((file, bucket) => new { file, bucket });
        return new PagedResult<FileDto>
        {
            Total = total,
            Items = rows.Select(row => Map(row.file, row.bucket)).ToList()
        };
    }

    public async Task<FileDto?> GetAsync(long id)
    {
        var file = await _repo.GetAsync<FileForm>(id);
        if (file == null) return null;
        var bucket = file.ButcketId is > 0 ? await _repo.GetAsync<FileBucket>(file.ButcketId.Value) : null;
        return Map(file, bucket);
    }

    public async Task<string> GetUrlAsync(long id)
    {
        var file = await RequireFileAsync(id);
        var bucket = await RequireBucketAsync(file.ButcketId);
        return ObjectKeys.PublicUrl(bucket.BindDomain, ObjectKeys.Build(file.AreaName, file.OwnerKey, file.OwnerId, file.FileNameN));
    }

    public async Task<UploadResultDto> UploadAsync(UploadFileDto meta, string originalName, string? contentType, Stream content, CancellationToken ct = default)
    {
        var bucket = await RequireBucketByNameAsync(meta.BucketName);
        ValidateOwner(meta.AppName, meta.AreaName, meta.OwnerKey, meta.OwnerId);
        var fileNameO = string.IsNullOrWhiteSpace(originalName) ? "file" : Path.GetFileName(originalName);
        var fileNameN = ObjectKeys.NewFileName(fileNameO);
        var objectKey = ObjectKeys.Build(meta.AreaName, meta.OwnerKey, meta.OwnerId, fileNameN);

        var entity = new FileForm
        {
            ButcketId = bucket.Id,
            AppName = meta.AppName!.Trim(),
            AreaName = meta.AreaName!.Trim(),
            OwnerKey = meta.OwnerKey!.Trim(),
            OwnerId = meta.OwnerId,
            FileNameO = Trim(fileNameO, 100),
            FileNameN = fileNameN,
            FileType = Trim(contentType, 200),
            FileSize = content.CanSeek ? content.Length : null,
            IsDeleted = false,
            CreateTime = DateTime.UtcNow
        };
        var id = await _repo.InsertAsync(entity);
        if (id == 0) throw new BusinessException("保存文件记录失败");

        try
        {
            await _store.SaveAsync(bucket.BucketName!, objectKey, content, ct);
            if (entity.FileSize == null && content.CanSeek)
            {
                entity.Id = id;
                entity.FileSize = content.Length;
                await _repo.UpdateAsync(entity);
            }
        }
        catch
        {
            await _repo.DeleteAsync<FileForm>(id);
            throw;
        }

        return new UploadResultDto
        {
            Id = id,
            FileNameO = entity.FileNameO,
            FileNameN = entity.FileNameN,
            FileUrl = ObjectKeys.PublicUrl(bucket.BindDomain, objectKey)
        };
    }

    public async Task<(FileForm file, FileBucket bucket, string objectKey)> OpenAsync(long id)
    {
        var file = await RequireFileAsync(id);
        var bucket = await RequireBucketAsync(file.ButcketId);
        var objectKey = ObjectKeys.Build(file.AreaName, file.OwnerKey, file.OwnerId, file.FileNameN);
        return (file, bucket, objectKey);
    }

    public async Task DeleteAsync(long id, DeleteFileDto dto, CancellationToken ct = default)
    {
        var file = await _repo.GetAsync<FileForm>(id) ?? throw new BusinessException("文件不存在", 404);
        if (file.ButcketId is > 0)
        {
            var bucket = await _repo.GetAsync<FileBucket>(file.ButcketId.Value);
            if (bucket?.BucketName != null && file.IsDeleted != true)
            {
                var objectKey = ObjectKeys.Build(file.AreaName, file.OwnerKey, file.OwnerId, file.FileNameN);
                if (await _store.ExistsAsync(bucket.BucketName, objectKey, ct))
                    await _store.DeleteAsync(bucket.BucketName, objectKey, ct);
            }
        }

        file.IsDeleted = true;
        file.DeleterId = dto.DeleterId;
        file.DeleterNic = Trim(dto.DeleterNic, 100);
        file.DeleteTime = DateTime.UtcNow;
        await _repo.UpdateAsync(file);
    }

    internal async Task<FileBucket> RequireBucketByNameAsync(string? bucketName)
    {
        var name = bucketName?.Trim();
        if (string.IsNullOrEmpty(name)) throw new BusinessException("BucketName 不能为空");
        var bucket = await _repo.Select<FileBucket>().Where(x => x.BucketName == name && x.IsDeleted != true).FirstAsync()
            ?? throw new BusinessException($"存储桶 {name} 不存在");
        return bucket;
    }

    internal async Task<FileForm> RequireFileAsync(long id) =>
        await _repo.GetAsync<FileForm>(id) ?? throw new BusinessException("文件不存在", 404);

    internal async Task<FileBucket> RequireBucketAsync(int? bucketId)
    {
        if (bucketId is not > 0) throw new BusinessException("文件对应的存储桶不存在", 404);
        var bucket = await _repo.GetAsync<FileBucket>(bucketId.Value);
        if (bucket == null || string.IsNullOrEmpty(bucket.BucketName))
            throw new BusinessException("文件对应的存储桶不存在", 404);
        return bucket;
    }

    internal static void ValidateOwner(string? appName, string? areaName, string? ownerKey, long ownerId)
    {
        if (string.IsNullOrWhiteSpace(appName)) throw new BusinessException("AppName 不能为空");
        if (string.IsNullOrWhiteSpace(areaName)) throw new BusinessException("AreaName 不能为空");
        if (string.IsNullOrWhiteSpace(ownerKey)) throw new BusinessException("OwnerKey 不能为空");
        if (ownerId == 0) throw new BusinessException("OwnerId 不能为 0");
        if (appName.Trim().Length > 100) throw new BusinessException("AppName 不能超过 100 个字符");
        if (areaName.Trim().Length > 50) throw new BusinessException("AreaName 不能超过 50 个字符");
        if (ownerKey.Trim().Length > 100) throw new BusinessException("OwnerKey 不能超过 100 个字符");
    }

    internal static string? Trim(string? value, int max)
    {
        if (string.IsNullOrEmpty(value)) return value;
        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }

    private static FileDto Map(FileForm file, FileBucket? bucket)
    {
        string? objectKey = null;
        string? url = null;
        if (bucket != null && file.AreaName != null && file.OwnerKey != null && file.OwnerId != null && file.FileNameN != null)
        {
            objectKey = $"{file.AreaName}/{file.OwnerKey}/{file.OwnerId}/{file.FileNameN}";
            url = ObjectKeys.PublicUrl(bucket.BindDomain, objectKey);
        }

        return new FileDto
        {
            Id = file.Id,
            ButcketId = file.ButcketId,
            BucketName = bucket?.BucketName,
            AppName = file.AppName,
            AreaName = file.AreaName,
            OwnerKey = file.OwnerKey,
            OwnerId = file.OwnerId,
            FileNameO = file.FileNameO,
            FileNameN = file.FileNameN,
            FileType = file.FileType,
            FileSize = file.FileSize,
            IsDeleted = file.IsDeleted,
            CreateTime = file.CreateTime,
            DeleterId = file.DeleterId,
            DeleterNic = file.DeleterNic,
            DeleteTime = file.DeleteTime,
            ObjectKey = objectKey,
            FileUrl = url
        };
    }
}
