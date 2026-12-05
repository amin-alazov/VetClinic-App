namespace VetClinicApp.Services.Common;

public enum ServiceErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Forbidden = 3
}

public class ServiceResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public ServiceErrorType ErrorType { get; init; }

    public static ServiceResult Ok() =>
        new() { IsSuccess = true, ErrorType = ServiceErrorType.None };

    public static ServiceResult Fail(string errorMessage, ServiceErrorType errorType = ServiceErrorType.Validation) =>
        new() { IsSuccess = false, ErrorMessage = errorMessage, ErrorType = errorType };

    public static ServiceResult NotFound(string errorMessage = "Kayıt bulunamadı.") =>
        Fail(errorMessage, ServiceErrorType.NotFound);

    public static ServiceResult Forbidden(string errorMessage = "Bu işlem için yetkiniz bulunmamaktadır.") =>
        Fail(errorMessage, ServiceErrorType.Forbidden);
}

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data) =>
        new() { IsSuccess = true, Data = data, ErrorType = ServiceErrorType.None };

    public new static ServiceResult<T> Fail(string errorMessage, ServiceErrorType errorType = ServiceErrorType.Validation) =>
        new() { IsSuccess = false, ErrorMessage = errorMessage, ErrorType = errorType };

    public new static ServiceResult<T> NotFound(string errorMessage = "Kayıt bulunamadı.") =>
        Fail(errorMessage, ServiceErrorType.NotFound);

    public new static ServiceResult<T> Forbidden(string errorMessage = "Bu işlem için yetkiniz bulunmamaktadır.") =>
        Fail(errorMessage, ServiceErrorType.Forbidden);
}
