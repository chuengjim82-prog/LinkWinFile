namespace LinkWinFile.Dtos;

public class BucketDto
{
    public int Id { get; set; }
    public string? BucketName { get; set; }
    public string? BindDomain { get; set; }
    public bool? IsDeleted { get; set; }
    public DateTime? CreateTime { get; set; }
    public DateTime? DeleteTime { get; set; }
}

public class BucketSaveDto
{
    public string? BucketName { get; set; }
    public string? BindDomain { get; set; }
}

public class FileDto
{
    public long Id { get; set; }
    public int? ButcketId { get; set; }
    public string? BucketName { get; set; }
    public string? AppName { get; set; }
    public string? AreaName { get; set; }
    public string? OwnerKey { get; set; }
    public long? OwnerId { get; set; }
    public string? FileNameO { get; set; }
    public string? FileNameN { get; set; }
    public string? FileType { get; set; }
    public long? FileSize { get; set; }
    public bool? IsDeleted { get; set; }
    public DateTime? CreateTime { get; set; }
    public long? DeleterId { get; set; }
    public string? DeleterNic { get; set; }
    public DateTime? DeleteTime { get; set; }
    public string? ObjectKey { get; set; }
    public string? FileUrl { get; set; }
}

public class FileQueryDto : PagedQuery
{
    public int? BucketId { get; set; }
}

public class UploadFileDto
{
    public string? BucketName { get; set; }
    public string? AppName { get; set; }
    public string? AreaName { get; set; }
    public string? OwnerKey { get; set; }
    public long OwnerId { get; set; }
}

public class UploadResultDto
{
    public long Id { get; set; }
    public string? FileNameO { get; set; }
    public string? FileNameN { get; set; }
    public string? FileUrl { get; set; }
}

public class DeleteFileDto
{
    public long? DeleterId { get; set; }
    public string? DeleterNic { get; set; }
}

public class InitiateUploadDto
{
    public string? BucketName { get; set; }
    public string? AppName { get; set; }
    public string? AreaName { get; set; }
    public string? OwnerKey { get; set; }
    public long OwnerId { get; set; }
    public string? FileName { get; set; }
    public long FileSize { get; set; }
    public string? FileType { get; set; }
    public int? ChunkSize { get; set; }
}

public class InitiateUploadResultDto
{
    public string SessionKey { get; set; } = "";
    public string UploadId { get; set; } = "";
    public string ObjectKey { get; set; } = "";
    public int ChunkSize { get; set; }
    public int TotalChunks { get; set; }
    public DateTime ExpireTime { get; set; }
}

public class UploadChunkResultDto
{
    public int PartNumber { get; set; }
    public string ETag { get; set; } = "";
    public int UploadedChunks { get; set; }
    public int TotalChunks { get; set; }
    public double PercentComplete { get; set; }
}

public class UploadStatusDto
{
    public string SessionKey { get; set; } = "";
    public string Status { get; set; } = "";
    public int TotalChunks { get; set; }
    public int UploadedChunks { get; set; }
    public List<int> UploadedParts { get; set; } = new();
    public double PercentComplete { get; set; }
    public DateTime ExpireTime { get; set; }
    public bool IsExpired { get; set; }
}

public class SessionKeyDto
{
    public string SessionKey { get; set; } = "";
}

public class CompleteUploadResultDto
{
    public long Id { get; set; }
    public string FileNameO { get; set; } = "";
    public string FileNameN { get; set; } = "";
    public string FileUrl { get; set; } = "";
    public string ETag { get; set; } = "";
}
