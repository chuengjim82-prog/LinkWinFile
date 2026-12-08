using LinkWinFile.Dtos;

namespace LinkWinFile.Serv;

public static class ObjectKeys
{
    public static string Build(string? area, string? ownerKey, long? ownerId, string? fileNameN)
    {
        if (string.IsNullOrWhiteSpace(area) || string.IsNullOrWhiteSpace(ownerKey) ||
            ownerId is null or 0 || string.IsNullOrWhiteSpace(fileNameN))
            throw new BusinessException("文件对象路径不完整");
        return $"{area}/{ownerKey}/{ownerId}/{fileNameN}";
    }

    public static string PublicUrl(string? bindDomain, string objectKey)
    {
        if (string.IsNullOrWhiteSpace(bindDomain)) return "";
        var domain = bindDomain.Trim().TrimEnd('/');
        if (!domain.Contains("://", StringComparison.Ordinal)) domain = "http://" + domain;
        return $"{domain}/{objectKey}";
    }

    public static string NewFileName(string original)
    {
        var ext = Path.GetExtension(original);
        if (ext.Length > 20) ext = "";
        return Guid.NewGuid().ToString("N") + ext;
    }
}
