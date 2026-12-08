using FreeSql.DataAnnotations;

namespace LinkWinFile.Ent;

[Table(Name = "tb_File_FormFile")]
public class FileForm
{
    [Column(IsPrimary = true, IsIdentity = true)]
    public long Id { get; set; }

    public int? ButcketId { get; set; }

    [Column(StringLength = 100)]
    public string? AppName { get; set; }

    [Column(StringLength = 50)]
    public string? AreaName { get; set; }

    [Column(StringLength = 100)]
    public string? OwnerKey { get; set; }

    public long? OwnerId { get; set; }

    [Column(StringLength = 100)]
    public string? FileNameO { get; set; }

    [Column(StringLength = 100)]
    public string? FileNameN { get; set; }

    [Column(StringLength = 200)]
    public string? FileType { get; set; }

    public long? FileSize { get; set; }

    public bool? IsDeleted { get; set; }

    public DateTime? CreateTime { get; set; }

    public long? DeleterId { get; set; }

    [Column(StringLength = 100)]
    public string? DeleterNic { get; set; }

    public DateTime? DeleteTime { get; set; }
}
