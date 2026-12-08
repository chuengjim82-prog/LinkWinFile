using COSXML;
using COSXML.Auth;
using COSXML.CosException;
using COSXML.Model.Object;
using LinkWinFile.Dtos;

namespace LinkWinFile.Serv;

public sealed class TencentObjectStore : IObjectStore
{
    private readonly string _logicalName;
    private readonly string _bucket;
    private readonly CosXmlServer _client;

    public TencentObjectStore(string logicalName, StorageProviderOptions options)
    {
        _logicalName = logicalName;
        _bucket = Require(options.Bucket, "Bucket");
        var region = Require(options.Region, "Region");
        var config = new CosXmlConfig.Builder()
            .IsHttps(options.EnableHttps)
            .SetRegion(region)
            .Build();
        var credential = new DefaultQCloudCredentialProvider(Require(options.SecretId, "SecretId"), Require(options.SecretKey, "SecretKey"), 600);
        _client = new CosXmlServer(config, credential);
    }

    public Task SaveAsync(string bucketName, string objectKey, Stream content, CancellationToken ct = default) =>
        Run(bucketName, objectKey, content, (key, bytes) =>
        {
            _client.PutObject(new PutObjectRequest(_bucket, key, bytes));
            return "";
        }, ct);

    public Task<Stream> OpenReadAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            var result = _client.GetObject(new GetObjectBytesRequest(_bucket, key));
            return (Stream)new MemoryStream(result.content ?? []);
        }, ct);

    public Task<bool> ExistsAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            try { return _client.DoesObjectExist(new DoesObjectExistRequest(_bucket, key)); }
            catch (CosServerException ex) when (ex.statusCode == 404) { return false; }
        }, ct);

    public Task DeleteAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            try { _client.DeleteObject(new DeleteObjectRequest(_bucket, key)); }
            catch (CosServerException ex) when (ex.statusCode == 404) { }
            return "";
        }, ct);

    public Task<string> BeginMultipartAsync(string bucketName, string objectKey, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
            _client.InitMultipartUpload(new InitMultipartUploadRequest(_bucket, key)).initMultipartUpload.uploadId, ct);

    public Task<string> SavePartAsync(string bucketName, string objectKey, string uploadId, int partNumber, Stream content, CancellationToken ct = default) =>
        Run(bucketName, objectKey, content, (key, bytes) =>
            _client.UploadPart(new UploadPartRequest(_bucket, key, partNumber, uploadId, bytes)).eTag, ct);

    public Task<string> CompleteMultipartAsync(string bucketName, string objectKey, string uploadId, IReadOnlyList<ObjectPart> parts, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            var request = new CompleteMultipartUploadRequest(_bucket, key, uploadId);
            foreach (var part in parts.OrderBy(item => item.Number))
                request.SetPartNumberAndETag(part.Number, part.ETag);
            return _client.CompleteMultiUpload(request).completeResult?.eTag ?? "";
        }, ct);

    public Task AbortMultipartAsync(string bucketName, string objectKey, string uploadId, CancellationToken ct = default) =>
        Run(bucketName, objectKey, null, (key, _) =>
        {
            _client.AbortMultiUpload(new AbortMultipartUploadRequest(_bucket, key, uploadId));
            return "";
        }, ct);

    private async Task<T> Run<T>(string bucketName, string objectKey, Stream? content, Func<string, byte[], T> call, CancellationToken ct)
    {
        EnsureBucket(bucketName);
        var key = ObjectKeyRules.Normalize(objectKey);
        ct.ThrowIfCancellationRequested();
        var bytes = Array.Empty<byte>();
        if (content != null)
        {
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            bytes = buffer.ToArray();
        }

        try
        {
            return await Task.Run(() => call(key, bytes), ct);
        }
        catch (CosServerException ex) when (ex.statusCode == 404 && typeof(T) == typeof(Stream))
        {
            throw new BusinessException("文件内容不存在", 404);
        }
        catch (BusinessException)
        {
            throw;
        }
        catch (CosServerException ex)
        {
            throw new BusinessException($"腾讯云 COS 操作失败: {ex.errorCode} {ex.errorMessage}", 502);
        }
        catch (CosClientException ex)
        {
            throw new BusinessException($"腾讯云 COS 操作失败: {ex.Message}", 502);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new BusinessException($"腾讯云 COS 操作失败: {ex.Message}", 502);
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
            throw new InvalidOperationException($"存储桶 {_logicalName} 的腾讯云配置缺少 {field}");
        return text;
    }
}
