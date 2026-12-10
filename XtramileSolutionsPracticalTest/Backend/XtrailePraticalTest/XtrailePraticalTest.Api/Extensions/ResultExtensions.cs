using XtrailePraticalTest.Application.Abstractions;

namespace XtrailePraticalTest.Api.Extensions;

public static class ResultExtensions {

    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.IsSuccess
            ? TypedResults.Ok(result.Data)
            : TypedResults.Problem(detail: result.Message, statusCode: result.StatusCode);

    public static IResult ToCreatedHttpResult<T>(this Result<T> result, Func<T, string> location) =>
        result is { IsSuccess: true, Data: { } data }
            ? TypedResults.Created(location(data), data)
            : TypedResults.Problem(detail: result.Message, statusCode: result.StatusCode);
}
