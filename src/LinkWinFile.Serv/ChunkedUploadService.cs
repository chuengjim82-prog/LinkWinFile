using LinkWinFile.Dtos;
using LinkWinFile.Ent;
using LinkWinFile.Repo;

namespace LinkWinFile.Serv;

public interface IChunkedUploadService
{
    Task<InitiateUploadResultDto> InitiateAsync(InitiateUploadDto request, CancellationToken ct = default);
    Task<UploadChunkResultDto> UploadChunkAsync(string sessionKey, int partNumber, Stream content, long chunkSize, CancellationToken ct = default);
    Task<UploadStatusDto> GetStatusAsync(string sessionKey);
    Task<CompleteUploadResultDto> CompleteAsync(string sessionKey, CancellationToken ct = default);
    Task AbortAsync(string sessionKey, CancellationToken ct = default);
}

public class ChunkedUploadService : IChunkedUploadService
{
    private const int DefaultChunkSize = 2 * 1024 * 1024;
    private const int SessionMinutes = 60;

    private readonly FileRepository _repo;
    private readonly IObjectStore _store;
    private readonly FileService _files;

    public ChunkedUploadService(FileRepository repo, IObjectStore store, FileService files)
    {
        _repo = repo;
        _store = store;
        _files = files;
    }

    public async Task<InitiateUploadResultDto> InitiateAsync(InitiateUploadDto request, CancellationToken ct = default)
    {
        var bucket = await _files.RequireBucketByNameAsync(request.BucketName);
        FileService.ValidateOwner(request.AppName, request.AreaName, request.OwnerKey, request.OwnerId);
        if (string.IsNullOrWhiteSpace(request.FileName)) throw new BusinessException("FileName 不能为空");
        if (request.FileSize <= 0) throw new BusinessException("FileSize 必须大于 0");

        var chunkSize = request.ChunkSize is > 0 and <= 8 * 1024 * 1024 ? request.ChunkSize.Value : DefaultChunkSize;
        var totalChunks = (int)Math.Ceiling(request.FileSize / (double)chunkSize);
        if (totalChunks > 10000) throw new BusinessException("分片数量过多");

        var fileNameN = ObjectKeys.NewFileName(request.FileName);
        var objectKey = ObjectKeys.Build(request.AreaName, request.OwnerKey, request.OwnerId, fileNameN);
        var uploadId = await _store.BeginMultipartAsync(bucket.BucketName!, objectKey, ct);
        var now = DateTime.UtcNow;
        var session = new FileUploadSession
        {
            SessionKey = Guid.NewGuid().ToString("N"),
            OssUploadId = uploadId,
            BucketId = bucket.Id,
            ObjectKey = objectKey,
            AppName = request.AppName!.Trim(),
            AreaName = request.AreaName!.Trim(),
            OwnerKey = request.OwnerKey!.Trim(),
            OwnerId = request.OwnerId,
            FileNameOriginal = FileService.Trim(Path.GetFileName(request.FileName), 200),
            FileNameNew = fileNameN,
            FileType = FileService.Trim(request.FileType, 200),
            FileSize = request.FileSize,
            ChunkSize = chunkSize,
            TotalChunks = totalChunks,
            UploadedChunks = 0,
            Status = "InProgress",
            CreateTime = now,
            UpdateTime = now,
            ExpireTime = now.AddMinutes(SessionMinutes)
        };

        try
        {
            await _repo.InsertAsync(session);
        }
        catch
        {
            await _store.AbortMultipartAsync(bucket.BucketName!, objectKey, uploadId, ct);
            throw;
        }

        return new InitiateUploadResultDto
        {
            SessionKey = session.SessionKey,
            UploadId = uploadId,
            ObjectKey = objectKey,
            ChunkSize = chunkSize,
            TotalChunks = totalChunks,
            ExpireTime = session.ExpireTime
        };
    }

    public async Task<UploadChunkResultDto> UploadChunkAsync(string sessionKey, int partNumber, Stream content, long chunkSize, CancellationToken ct = default)
    {
        var session = await RequireSessionAsync(sessionKey);
        EnsureActive(session);
        if (partNumber < 1 || partNumber > session.TotalChunks)
            throw new BusinessException($"分片编号必须在 1 到 {session.TotalChunks} 之间");

        var existing = await _repo.Select<FileUploadChunk>()
            .Where(x => x.SessionId == session.Id && x.PartNumber == partNumber && x.Status == "Uploaded")
            .FirstAsync();
        if (existing != null)
        {
            return Result(session, partNumber, existing.ETag ?? "");
        }

        var bucket = await _files.RequireBucketAsync(session.BucketId);
        var etag = await _store.SavePartAsync(bucket.BucketName!, session.ObjectKey, session.OssUploadId, partNumber, content, ct);
        await _repo.InsertAsync(new FileUploadChunk
        {
            SessionId = session.Id,
            PartNumber = partNumber,
            ChunkSize = chunkSize,
            ETag = etag,
            Status = "Uploaded",
            UploadTime = DateTime.UtcNow
        });

        session.UploadedChunks = (int)await _repo.Select<FileUploadChunk>()
            .Where(x => x.SessionId == session.Id && x.Status == "Uploaded")
            .CountAsync();
        session.UpdateTime = DateTime.UtcNow;
        await _repo.UpdateAsync(session);
        return Result(session, partNumber, etag);
    }

    public async Task<UploadStatusDto> GetStatusAsync(string sessionKey)
    {
        var session = await RequireSessionAsync(sessionKey);
        var parts = await _repo.Select<FileUploadChunk>()
            .Where(x => x.SessionId == session.Id && x.Status == "Uploaded")
            .ToListAsync(x => x.PartNumber);
        parts.Sort();
        var expired = DateTime.UtcNow > session.ExpireTime;
        return new UploadStatusDto
        {
            SessionKey = session.SessionKey,
            Status = expired && session.Status == "InProgress" ? "Expired" : session.Status,
            TotalChunks = session.TotalChunks,
            UploadedChunks = parts.Count,
            UploadedParts = parts,
            PercentComplete = session.TotalChunks == 0 ? 0 : parts.Count * 100d / session.TotalChunks,
            ExpireTime = session.ExpireTime,
            IsExpired = expired
        };
    }

    public async Task<CompleteUploadResultDto> CompleteAsync(string sessionKey, CancellationToken ct = default)
    {
        var session = await RequireSessionAsync(sessionKey);
        var bucket = await _files.RequireBucketAsync(session.BucketId);
        if (session.Status == "Completed")
        {
            var existing = await _repo.Select<FileForm>().Where(x => x.FileNameN == session.FileNameNew).FirstAsync();
            if (existing != null)
            {
                return new CompleteUploadResultDto
                {
                    Id = existing.Id,
                    FileNameO = existing.FileNameO ?? "",
                    FileNameN = existing.FileNameN ?? "",
                    FileUrl = ObjectKeys.PublicUrl(bucket.BindDomain, session.ObjectKey)
                };
            }
        }

        EnsureActive(session);
        var uploadedParts = await _repo.Select<FileUploadChunk>()
            .Where(x => x.SessionId == session.Id && x.Status == "Uploaded")
            .ToListAsync();
        if (uploadedParts.Count != session.TotalChunks)
            throw new BusinessException($"分片未完成，已上传 {uploadedParts.Count} 个，共 {session.TotalChunks} 个");

        var parts = uploadedParts
            .OrderBy(item => item.PartNumber)
            .Select(item => new ObjectPart(item.PartNumber, item.ETag ?? ""))
            .ToList();
        var etag = await _store.CompleteMultipartAsync(bucket.BucketName!, session.ObjectKey, session.OssUploadId, parts, ct);
        var fileId = await _repo.InsertAsync(new FileForm
        {
            ButcketId = session.BucketId,
            AppName = session.AppName,
            AreaName = session.AreaName,
            OwnerKey = session.OwnerKey,
            OwnerId = session.OwnerId,
            FileNameO = session.FileNameOriginal,
            FileNameN = session.FileNameNew,
            FileType = session.FileType,
            FileSize = session.FileSize,
            IsDeleted = false,
            CreateTime = DateTime.UtcNow
        });

        session.Status = "Completed";
        session.CompleteTime = DateTime.UtcNow;
        session.UpdateTime = DateTime.UtcNow;
        await _repo.UpdateAsync(session);

        return new CompleteUploadResultDto
        {
            Id = fileId,
            FileNameO = session.FileNameOriginal ?? "",
            FileNameN = session.FileNameNew ?? "",
            FileUrl = ObjectKeys.PublicUrl(bucket.BindDomain, session.ObjectKey),
            ETag = etag
        };
    }

    public async Task AbortAsync(string sessionKey, CancellationToken ct = default)
    {
        var session = await _repo.Select<FileUploadSession>().Where(x => x.SessionKey == sessionKey).FirstAsync();
        if (session == null) return;
        if (session.Status == "Completed") throw new BusinessException("已完成的上传不能取消");
        try
        {
            var bucket = await _repo.GetAsync<FileBucket>(session.BucketId);
            if (!string.IsNullOrWhiteSpace(bucket?.BucketName))
                await _store.AbortMultipartAsync(bucket.BucketName, session.ObjectKey, session.OssUploadId, ct);
        }
        catch { /* 云端分片清理失败不阻断状态更新 */ }
        await _repo.DeleteChunksAsync(session.Id);
        session.Status = "Aborted";
        session.UpdateTime = DateTime.UtcNow;
        await _repo.UpdateAsync(session);
    }

    private async Task<FileUploadSession> RequireSessionAsync(string sessionKey)
    {
        if (string.IsNullOrWhiteSpace(sessionKey)) throw new BusinessException("SessionKey 不能为空");
        return await _repo.Select<FileUploadSession>().Where(x => x.SessionKey == sessionKey).FirstAsync()
            ?? throw new BusinessException("上传会话不存在", 404);
    }

    private static void EnsureActive(FileUploadSession session)
    {
        if (session.Status != "InProgress") throw new BusinessException($"上传会话状态无效: {session.Status}");
        if (DateTime.UtcNow > session.ExpireTime) throw new BusinessException("上传会话已过期");
    }

    private static UploadChunkResultDto Result(FileUploadSession session, int partNumber, string etag) => new()
    {
        PartNumber = partNumber,
        ETag = etag,
        UploadedChunks = session.UploadedChunks,
        TotalChunks = session.TotalChunks,
        PercentComplete = session.TotalChunks == 0 ? 0 : session.UploadedChunks * 100d / session.TotalChunks
    };
}
