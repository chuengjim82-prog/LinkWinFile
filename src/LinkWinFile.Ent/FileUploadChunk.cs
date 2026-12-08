using FreeSql.DataAnnotations;

namespace LinkWinFile.Ent;

[Table(Name = "tb_File_UploadChunk")]
public class FileUploadChunk
{
    [Column(IsPrimary = true, IsIdentity = true)]
    public long Id { get; set; }

    public long SessionId { get; set; }

    public int PartNumber { get; set; }

    public long ChunkSize { get; set; }

    [Column(StringLength = 100)]
    public string? ETag { get; set; }

    [Column(StringLength = 20, IsNullable = false)]
    public string Status { get; set; } = "Pending";

    public DateTime? UploadTime { get; set; }
}
