using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using LinkWinFile.Dtos;

namespace LinkWinFile.Api.Filters;

public class ApiResultFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var traceId = context.HttpContext.TraceIdentifier;
        switch (context.Result)
        {
            case ObjectResult { Value: ApiResult }:
                break;
            case ObjectResult { Value: ValidationProblemDetails vpd }:
                context.Result = new ObjectResult(new ApiResult
                {
                    Code = vpd.Status ?? 400,
                    Message = First(vpd),
                    Data = vpd.Errors,
                    TraceId = traceId
                });
                break;
            case ObjectResult obj:
                context.Result = new ObjectResult(new ApiResult
                {
                    Code = 0,
                    Message = "OK",
                    Data = obj.Value,
                    TraceId = traceId
                });
                break;
            case EmptyResult:
                context.Result = new ObjectResult(new ApiResult { Code = 0, Message = "OK", TraceId = traceId });
                break;
            case FileResult:
                break;
        }

        await next();
    }

    static string First(ValidationProblemDetails vpd)
    {
        foreach (var pair in vpd.Errors)
        {
            if (pair.Value is { Length: > 0 } errors && !string.IsNullOrWhiteSpace(errors[0]))
                return errors[0];
        }
        return vpd.Title ?? "请求无效";
    }
}
