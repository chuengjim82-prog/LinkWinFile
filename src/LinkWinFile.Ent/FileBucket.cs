using FreeSql.DataAnnotations;

namespace LinkWinFile.Ent;

[Table(Name = "tb_File_Bucket")]
public class FileBucket
{
    [Column(IsPrimary = true, IsIdentity = true)]
    public int Id { get; set; }

    [Column(StringLength = 50)]
    public string? BucketName { get; set; }

    [Column(StringLength = 100)]
    public string? BindDomain { get; set; }

    public bool? IsDeleted { get; set; }

    public DateTime? CreateTime { get; set; }

    public DateTime? DeleteTime { get; set; }
}
