namespace LinkWinFile.Serv;

public sealed record ObjectPart(int Number, string ETag);

public interface IObjectStore
{
    Task SaveAsync(string bucketName, string objectKey, Stream content, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string bucketName, string objectKey, CancellationToken ct = default);
    Task<bool> ExistsAsync(string bucketName, string objectKey, CancellationToken ct = default);
    Task DeleteAsync(string bucketName, string objectKey, CancellationToken ct = default);
    Task<string> BeginMultipartAsync(string bucketName, string objectKey, CancellationToken ct = default);
    Task<string> SavePartAsync(string bucketName, string objectKey, string uploadId, int partNumber, Stream content, CancellationToken ct = default);
    Task<string> CompleteMultipartAsync(string bucketName, string objectKey, string uploadId, IReadOnlyList<ObjectPart> parts, CancellationToken ct = default);
    Task AbortMultipartAsync(string bucketName, string objectKey, string uploadId, CancellationToken ct = default);
}
