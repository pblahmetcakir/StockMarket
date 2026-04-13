using StockMarket.Types.Shared;

namespace StockMarket.Types.UI;

public enum ToastLevel { Info, Success, Warning, Error }

public sealed class ToastMessage
{
    public ToastLevel Level { get; init; }
    public string Message { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; } = TimeSpan.FromSeconds(2);
}

public sealed class ToastService
{
    public event Action<ToastMessage>? OnShow;

    public void Show(string message, ToastLevel level = ToastLevel.Info, TimeSpan? duration = null)
        => OnShow?.Invoke(new ToastMessage { Level = level, Message = message, Duration = duration ?? TimeSpan.FromSeconds(2) });

    public void Success(string message, TimeSpan? duration = null) => Show(message, ToastLevel.Success, duration);
    public void Error(string message, TimeSpan? duration = null) => Show(message, ToastLevel.Error, duration);
    public void Info(string message, TimeSpan? duration = null) => Show(message, ToastLevel.Info, duration);
    public void Warning(string message, TimeSpan? duration = null) => Show(message, ToastLevel.Warning, duration);

    public void FromResult(Result? result, TimeSpan? duration = null)
    {
        if (result == null)
        {
            var message = "Server responded with null result";
            Error(message, duration);
        }
        else if (result.Success)
        {
            var message = string.IsNullOrEmpty(result.Message) ? "Success" : result.Message;
            Success(message, duration);
        }
        else
            FromResultPrivate(result, duration);
    }
    public void FromResultFailure(Result? result, TimeSpan? duration = null)
    {
        if (result == null)
        {
            var message = "Server responded with null result";
            Error(message, duration);
        }
        else if (!result.Success)
            FromResultPrivate(result, duration);
    }
    public void FromResultPrivate(Result result, TimeSpan? duration = null)
    {
        if (result.Exception)
        {
            var message = string.IsNullOrEmpty(result.Message) ? "Exception" : result.Message;
            Error(message, duration);
        }
        else
        {
            var message = string.IsNullOrEmpty(result.Message) ? "Failure" : result.Message;
            Warning(message, duration);
        }
    }
}

