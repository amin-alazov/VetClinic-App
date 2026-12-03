namespace VetClinicApp.Services.Common;

public class ServiceResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public static ServiceResult Ok() => new() { IsSuccess = true };

    public static ServiceResult Fail(string errorMessage) =>
        new() { IsSuccess = false, ErrorMessage = errorMessage };
}

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data) =>
        new() { IsSuccess = true, Data = data };

    public new static ServiceResult<T> Fail(string errorMessage) =>
        new() { IsSuccess = false, ErrorMessage = errorMessage };
}
