namespace FurnitureCuttingAssistant.Core.Calculations;

public sealed class CalculationResult<T> where T : struct
{
    private CalculationResult(bool isSuccess, T? value, CalculationErrorCode? errorCode)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorCode = errorCode;
    }

    public bool IsSuccess { get; }
    public T? Value { get; }
    public CalculationErrorCode? ErrorCode { get; }

    public static CalculationResult<T> Success(T value) => new(true, value, null);
    public static CalculationResult<T> Failure(CalculationErrorCode errorCode) => new(false, default, errorCode);
}
