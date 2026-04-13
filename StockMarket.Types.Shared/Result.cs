namespace StockMarket.Types.Shared
{
    public class Result
    {
        public bool Success { get; set; }
        public bool Exception { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public sealed class Result<TData> : Result
    {
        public TData? Data { get; set; }
    }
}
