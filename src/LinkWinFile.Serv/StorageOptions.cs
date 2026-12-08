namespace LinkWinFile.Serv;

public class StorageOptions
{
    public string Root { get; set; } = "storage";

    /// <summary>键是 tb_File_Bucket.BucketName。未出现的桶使用本地目录。</summary>
    public Dictionary<string, StorageProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class StorageProviderOptions
{
    /// <summary>Aliyun、Tencent 或 Local。</summary>
    public string? Kind { get; set; }

    public string? Endpoint { get; set; }
    public string? Region { get; set; }
    public string? Bucket { get; set; }
    public string? AccessKeyId { get; set; }
    public string? AccessKeySecret { get; set; }
    public string? SecretId { get; set; }
    public string? SecretKey { get; set; }
    public bool EnableHttps { get; set; } = true;
}
