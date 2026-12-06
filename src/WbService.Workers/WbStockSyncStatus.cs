namespace WbService.Workers;

public sealed class WbStockSyncStatus
{
    private volatile Attempt _current = new("Ожидается первая попытка выгрузки.", null);

    public Attempt Current => _current;

    internal void Update(string message, DateTimeOffset? nextAttempt = null) =>
        _current = new Attempt(message, nextAttempt);

    public sealed record Attempt(string Message, DateTimeOffset? NextAttempt);
}
