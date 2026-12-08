namespace LinkWinFile.Dtos;

public class ApiResult
{
    public int Code { get; set; }
    public string Message { get; set; } = "";
    public object? Data { get; set; }
    public string TraceId { get; set; } = "";

    public static ApiResult Ok(object? data = null) => new() { Code = 0, Message = "OK", Data = data };
    public static ApiResult Fail(int code, string message) => new() { Code = code, Message = message };
}

public class BusinessException : Exception
{
    public int Code { get; }
    public BusinessException(string message, int code = 400) : base(message) { Code = code; }
}

public class PagedQuery
{
    private int _page = 1;
    private int _size = 20;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int Size
    {
        get => _size;
        set => _size = value < 1 ? 1 : (value > 200 ? 200 : value);
    }

    public string? Keyword { get; set; }
}

public class PagedResult<T>
{
    public long Total { get; set; }
    public List<T> Items { get; set; } = new();
}
