using Aliyun.OSS;
using Aliyun.OSS.Common;
using LinkWinFile.Dtos;

namespace LinkWinFile.Serv;

public sealed class AliyunObjectStore : IObjectStore
{
    private readonly string _logicalName;
    private readonly string _bucket;
    private readonly OssClient _client;

    public AliyunObjectStore(string logicalName, StorageProviderOptions options)
    {
        _logicalName = logicalName;
        _bucket = Require(options.Bucket, "Bucket");
        var endpoint = Host(Require(options.Endpoint, "Endpoint"));
        var config = new ClientConfiguration();
        if (options.EnableHttps) config.Protocol = Protocol.Https;
        _client = new OssClient(endpoint, Require(options.AccessKeyId, "AccessKeyId"), Require(options.AccessKeySecret, "AccessKeySecret"), config);
    }

    public Task SaveAsync(string bucketName, string objectKey, Stream content, CancellationToken ct = default) =>
        Run(bucketName, objectKey, content, (key, buffer) =>
        {
            _client.PutObject(_bucket, key, buffer);
            return "";
        }, ct);

    public Task<Stream> OpenReadAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            var obj = _client.GetObject(_bucket, key);
            var memory = new MemoryStream();
            obj.Content.CopyTo(memory);
            memory.Position = 0;
            return (Stream)memory;
        }, ct);

    public Task<bool> ExistsAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            try { return _client.DoesObjectExist(_bucket, key); }
            catch (OssException ex) when (IsMissing(ex)) { return false; }
        }, ct);

    public Task DeleteAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            try { _client.DeleteObject(_bucket, key); }
            catch (OssException ex) when (IsMissing(ex)) { }
            return "";
        }, ct);

    public Task<string> BeginMultipartAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
            _client.InitiateMultipartUpload(new InitiateMultipartUploadRequest(_bucket, key)).UploadId, ct);

    public Task<string> SavePartAsync(string bucketName, string objectKey, string uploadId, int partNumber, Stream content, CancellationToken ct = default) =>
        Run(bucketName, objectKey, content, (key, buffer) =>
        {
            var result = _client.UploadPart(new UploadPartRequest(_bucket, key, uploadId)
            {
                InputStream = buffer!,
                PartSize = buffer!.Length,
                PartNumber = partNumber
            });
            return result.ETag;
        }, ct);

    public Task<string> CompleteMultipartAsync(string bucketName, string objectKey, string uploadId, IReadOnlyList<ObjectPart> parts, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            var request = new CompleteMultipartUploadRequest(_bucket, key, uploadId);
            foreach (var part in parts.OrderBy(item => item.Number))
                request.PartETags.Add(new PartETag(part.Number, part.ETag));
            return _client.CompleteMultipartUpload(request).ETag ?? "";
        }, ct);

    public Task AbortMultipartAsync(string bucketName, string objectKey, string uploadId, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            _client.AbortMultipartUpload(new AbortMultipartUploadRequest(_bucket, key, uploadId));
            return "";
        }, ct);

    private async Task<T> Run<T>(string bucketName, string objectKey, Stream? content, Func<string, MemoryStream?, T> call, CancellationToken ct)
    {
        EnsureBucket(bucketName);
        var key = ObjectKeyRules.Normalize(objectKey);
        ct.ThrowIfCancellationRequested();
        MemoryStream? buffer = null;
        if (content != null)
        {
            buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            buffer.Position = 0;
        }

        try
        {
            return await Task.Run(() => call(key, buffer), ct);
        }
        catch (OssException ex) when (IsMissing(ex) && typeof(T) == typeof(Stream))
        {
            throw new BusinessException("文件内容不存在", 404);
        }
        catch (BusinessException)
        {
            throw;
        }
        catch (OssException ex)
        {
            throw new BusinessException($"阿里云 OSS 操作失败: {ex.ErrorCode} {ex.Message}", 502);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new BusinessException($"阿里云 OSS 操作失败: {ex.Message}", 502);
        }
        finally
        {
            buffer?.Dispose();
        }
    }

    private void EnsureBucket(string bucketName)
    {
        if (!string.Equals(bucketName, _logicalName, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("存储桶提供方不匹配");
    }

    private string Require(string? value, string field)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
            throw new InvalidOperationException($"存储桶 {_logicalName} 的阿里云配置缺少 {field}");
        return text;
    }

    private static string Host(string endpoint)
    {
        var value = endpoint;
        if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) value = value[8..];
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) value = value[7..];
        return value.TrimEnd('/');
    }

    private static bool IsMissing(OssException ex) =>
        ex.ErrorCode is "NoSuchKey" or "NoSuchBucket";
}
