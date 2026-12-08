using System.Security.Cryptography;
using LinkWinFile.Dtos;

namespace LinkWinFile.Serv;

public class LocalObjectStore : IObjectStore
{
    private readonly string _root;

    public LocalObjectStore(string root)
    {
        _root = Path.GetFullPath(string.IsNullOrWhiteSpace(root) ? "storage" : root);
        Directory.CreateDirectory(_root);
    }

    public async Task SaveAsync(string bucketName, string objectKey, Stream content, CancellationToken ct = default)
    {
        var path = ObjectPath(bucketName, objectKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, ct);
    }

    public Task<Stream> OpenReadAsync(string bucketName, string objectKey, CancellationToken ct = default)
    {
        var path = ObjectPath(bucketName, objectKey);
        if (!File.Exists(path)) throw new BusinessException("文件内容不存在", 404);
        Stream stream = File.OpenRead(path);
        return Task.FromResult(stream);
    }

    public Task<bool> ExistsAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Task.FromResult(File.Exists(ObjectPath(bucketName, objectKey)));

    public Task DeleteAsync(string bucketName, string objectKey, CancellationToken ct = default)
    {
        var path = ObjectPath(bucketName, objectKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public Task<string> BeginMultipartAsync(string bucketName, string objectKey, CancellationToken ct = default)
    {
        var uploadId = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(PartDir(uploadId));
        return Task.FromResult(uploadId);
    }

    public async Task<string> SavePartAsync(string bucketName, string objectKey, string uploadId, int partNumber, Stream content, CancellationToken ct = default)
    {
        ObjectKeyRules.Normalize(objectKey);
        if (string.IsNullOrWhiteSpace(bucketName)) throw new BusinessException("存储桶名称无效");
        var dir = PartDir(uploadId);
        if (!Directory.Exists(dir)) throw new BusinessException("分片上传不存在", 404);
        var path = Path.Combine(dir, partNumber.ToString("D6"));
        using var md5 = MD5.Create();
        await using (var file = File.Create(path))
        {
            var buffer = new byte[81920];
            int read;
            while ((read = await content.ReadAsync(buffer, ct)) > 0)
            {
                await file.WriteAsync(buffer.AsMemory(0, read), ct);
                md5.TransformBlock(buffer, 0, read, null, 0);
            }
        }

        md5.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(md5.Hash!).ToLowerInvariant();
    }

    public async Task<string> CompleteMultipartAsync(string bucketName, string objectKey, string uploadId, IReadOnlyList<ObjectPart> parts, CancellationToken ct = default)
    {
        var dir = PartDir(uploadId);
        if (!Directory.Exists(dir)) throw new BusinessException("分片上传不存在", 404);
        var files = parts.Count > 0
            ? parts.OrderBy(item => item.Number).Select(item => Path.Combine(dir, item.Number.ToString("D6"))).ToList()
            : Directory.GetFiles(dir).OrderBy(Path.GetFileName, StringComparer.Ordinal).ToList();
        if (files.Count == 0) throw new BusinessException("没有可合并的分片");

        var path = ObjectPath(bucketName, objectKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using (var output = File.Create(path))
        {
            foreach (var part in files)
            {
                await using var input = File.OpenRead(part);
                await input.CopyToAsync(output, ct);
            }
        }

        var etag = await HashFileAsync(path, ct);
        Directory.Delete(dir, true);
        return etag;
    }

    public Task AbortMultipartAsync(string bucketName, string objectKey, string uploadId, CancellationToken ct = default)
    {
        ObjectKeyRules.Normalize(objectKey);
        if (string.IsNullOrWhiteSpace(bucketName)) throw new BusinessException("存储桶名称无效");
        var dir = PartDir(uploadId);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        return Task.CompletedTask;
    }

    private string PartDir(string uploadId) => Resolve(_root, ".multipart", uploadId);

    private string ObjectPath(string bucketName, string objectKey) => Resolve(_root, bucketName, objectKey);

    private static string Resolve(string root, params string[] parts)
    {
        var current = Path.GetFullPath(root);
        foreach (var part in parts)
        {
            var normalized = part.Replace('\\', '/');
            foreach (var segment in normalized.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                if (segment is "." or ".." || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new BusinessException("对象路径无效");
                current = Path.Combine(current, segment);
            }
        }

        var full = Path.GetFullPath(current);
        var rootFull = Path.GetFullPath(root);
        if (!full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("对象路径无效");
        return full;
    }

    private static async Task<string> HashFileAsync(string path, CancellationToken ct)
    {
        await using var stream = File.OpenRead(path);
        var hash = await MD5.HashDataAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
