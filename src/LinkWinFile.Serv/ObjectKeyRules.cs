using LinkWinFile.Dtos;

namespace LinkWinFile.Serv;

internal static class ObjectKeyRules
{
    public static string Normalize(string? objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey)) throw new BusinessException("对象路径无效");
        var normalized = objectKey.Replace('\\', '/').Trim('/');
        if (normalized.Length == 0) throw new BusinessException("对象路径无效");
        foreach (var segment in normalized.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or ".." || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new BusinessException("对象路径无效");
        }
        return normalized;
    }
}
