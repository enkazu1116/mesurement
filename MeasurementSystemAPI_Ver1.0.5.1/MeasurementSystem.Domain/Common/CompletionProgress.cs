namespace MeasurementSystem.Domain.Common;

/// <summary>
/// 完了数と総数から進捗率・完了状態を表す値オブジェクト。
/// </summary>
public sealed record CompletionProgress
{
    public int Completed { get; }
    public int Total { get; }

    private CompletionProgress(int completed, int total)
    {
        Completed = completed;
        Total = total;
    }

    public static CompletionProgress Create(int completed, int total)
    {
        if (completed < 0)
        {
            throw new DomainValidationException("PROGRESS_INVALID", "完了数は 0 以上である必要があります。");
        }

        if (total < 0)
        {
            throw new DomainValidationException("PROGRESS_INVALID", "総数は 0 以上である必要があります。");
        }

        if (completed > total)
        {
            throw new DomainValidationException("PROGRESS_INVALID", "完了数は総数を超えることはできません。");
        }

        return new CompletionProgress(completed, total);
    }

    public static CompletionProgress Empty => new(0, 0);

    public bool IsComplete => Total > 0 && Completed == Total;

    public double CompletionRate => Total == 0 ? 0.0 : (double)Completed / Total;

    public int CompletionPercent => (int)Math.Round(CompletionRate * 100.0, MidpointRounding.AwayFromZero);

    public CompletionProgress Add(CompletionProgress other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new CompletionProgress(Completed + other.Completed, Total + other.Total);
    }

    public override string ToString() => $"{Completed}/{Total}";
}
