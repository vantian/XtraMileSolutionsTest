using System.Net;

namespace XtrailePraticalTest.Application.Abstractions;

public class Result<T> {
    public bool IsSuccess { get; private set; }
    public T? Data { get; private set; }
    public int StatusCode { get; private set; } = (int)HttpStatusCode.OK;
    public string Message { get; private set; } = "OK";

    public static Result<T> Success(T data) {
        return new Result<T> { IsSuccess = true, Data = data };
    }

    public static Result<T> NotFound(string errorMessage) {
        return new Result<T> { IsSuccess = false, Message = errorMessage, StatusCode = (int)HttpStatusCode.NotFound };
    }
}
