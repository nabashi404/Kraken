namespace Kraken.Models;

internal class CheckerStats(int wordlistLenght, int checkPoint)
{
    public int WordlistLenght { get; } = wordlistLenght;
    public int Progress { get => _checkPoint + _checked; }
    public int ToCheck => _toCheck;
    public int Success => _success;
    public int Custom => _custom;
    public int Failure => _failure;
    public int Retry => _retry;
    public int Ban => _ban;
    public int Error => _error;
    public int Checked => _checked;
    public int Cpm { get; set; }

    private readonly int _checkPoint = checkPoint;

    private int _toCheck;
    private int _success;
    private int _custom;
    private int _failure;
    private int _retry;
    private int _ban;
    private int _error;
    private int _checked;

    public void IncrementToCheck() => Interlocked.Increment(ref _toCheck);
    public void IncrementSuccess() => Interlocked.Increment(ref _success);
    public void IncrementCustom() => Interlocked.Increment(ref _custom);
    public void IncrementFailure() => Interlocked.Increment(ref _failure);
    public void IncrementRetry() => Interlocked.Increment(ref _retry);
    public void IncrementBan() => Interlocked.Increment(ref _ban);
    public void IncrementError() => Interlocked.Increment(ref _error);
    public void IncrementChecked() => Interlocked.Increment(ref _checked);
}
