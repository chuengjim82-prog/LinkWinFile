using FreeSql.DataAnnotations;

namespace LinkWinFile.Ent;

[Table(Name = "tb_File_UploadSession")]
public class FileUploadSession
{
    [Column(IsPrimary = true, IsIdentity = true)]
    public long Id { get; set; }

    [Column(StringLength = 64, IsNullable = false)]
    public string SessionKey { get; set; } = "";

    [Column(StringLength = 200, IsNullable = false)]
    public string OssUploadId { get; set; } = "";

    public int BucketId { get; set; }

    [Column(StringLength = 500, IsNullable = false)]
    public string ObjectKey { get; set; } = "";

    [Column(StringLength = 100)]
    public string? AppName { get; set; }

    [Column(StringLength = 50)]
    public string? AreaName { get; set; }

    [Column(StringLength = 100)]
    public string? OwnerKey { get; set; }

    public long? OwnerId { get; set; }

    [Column(StringLength = 200)]
    public string? FileNameOriginal { get; set; }

    [Column(StringLength = 100)]
    public string? FileNameNew { get; set; }

    [Column(StringLength = 200)]
    public string? FileType { get; set; }

    public long FileSize { get; set; }

    public int ChunkSize { get; set; }

    public int TotalChunks { get; set; }

    public int UploadedChunks { get; set; }

    [Column(StringLength = 20, IsNullable = false)]
    public string Status { get; set; } = "Pending";

    public DateTime CreateTime { get; set; }

    public DateTime UpdateTime { get; set; }

    public DateTime ExpireTime { get; set; }

    public DateTime? CompleteTime { get; set; }
}
