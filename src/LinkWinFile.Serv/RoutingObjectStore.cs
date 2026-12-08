namespace LinkWinFile.Serv;

public sealed class RoutingObjectStore : IObjectStore
{
    private readonly LocalObjectStore _local;
    private readonly Dictionary<string, IObjectStore> _providers;

    public RoutingObjectStore(LocalObjectStore local, Dictionary<string, IObjectStore> providers)
    {
        _local = local;
        _providers = providers;
    }

    public string Summary { get; init; } = "全部使用本地目录";

    public static RoutingObjectStore Create(string localRoot, StorageOptions options)
    {
        var local = new LocalObjectStore(localRoot);
        var providers = new Dictionary<string, IObjectStore>(StringComparer.OrdinalIgnoreCase);
        var notes = new List<string>();
        foreach (var (name, provider) in options.Providers)
        {
            var kind = provider.Kind?.Trim() ?? "";
            if (kind.Length == 0 || kind.Equals("Local", StringComparison.OrdinalIgnoreCase))
            {
                notes.Add($"{name}=Local");
                continue;
            }

            if (providers.ContainsKey(name))
                throw new InvalidOperationException($"存储桶 {name} 的提供方配置重复");

            IObjectStore store = kind.ToLowerInvariant() switch
            {
                "aliyun" or "oss" => new AliyunObjectStore(name, provider),
                "tencent" or "cos" => new TencentObjectStore(name, provider),
                _ => throw new InvalidOperationException($"存储桶 {name} 的 Kind 无效: {provider.Kind}")
            };
            providers[name] = store;
            notes.Add($"{name}={kind}:{provider.Bucket}");
        }

        return new RoutingObjectStore(local, providers)
        {
            Summary = notes.Count == 0 ? "全部使用本地目录" : string.Join(", ", notes) + "，其余使用本地目录"
        };
    }

    public Task SaveAsync(string bucketName, string objectKey, Stream content, CancellationToken ct = default) =>
        Resolve(bucketName).SaveAsync(bucketName, objectKey, content, ct);

    public Task<Stream> OpenReadAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Resolve(bucketName).OpenReadAsync(bucketName, objectKey, ct);

    public Task<bool> ExistsAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Resolve(bucketName).ExistsAsync(bucketName, objectKey, ct);

    public Task DeleteAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Resolve(bucketName).DeleteAsync(bucketName, objectKey, ct);

    public Task<string> BeginMultipartAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Resolve(bucketName).BeginMultipartAsync(bucketName, objectKey, ct);

    public Task<string> SavePartAsync(string bucketName, string objectKey, string uploadId, int partNumber, Stream content, CancellationToken ct = default) =>
        Resolve(bucketName).SavePartAsync(bucketName, objectKey, uploadId, partNumber, content, ct);

    public Task<string> CompleteMultipartAsync(string bucketName, string objectKey, string uploadId, IReadOnlyList<ObjectPart> parts, CancellationToken ct = default) =>
        Resolve(bucketName).CompleteMultipartAsync(bucketName, objectKey, uploadId, parts, ct);

    public Task AbortMultipartAsync(string bucketName, string objectKey, string uploadId, CancellationToken ct = default) =>
        Resolve(bucketName).AbortMultipartAsync(bucketName, objectKey, uploadId, ct);

    private IObjectStore Resolve(string bucketName) =>
        _providers.TryGetValue(bucketName, out var store) ? store : _local;
}
