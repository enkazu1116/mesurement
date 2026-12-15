namespace MeasurementSystem.Domain.Shared;

/// <summary>
/// ドメインプリミティブの不変条件を満たさない値で生成しようとしたときの例外。
/// </summary>
/// <remarks>
/// メッセージは利用者にそのまま表示できる日本語にする。
/// 機密値（パスワードなど）の中身は絶対にメッセージへ含めない。
/// </remarks>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string typeName, string message)
        : base(message)
    {
        TypeName = typeName;
    }

    /// <summary>生成に失敗した型の名前（例: PlainPassword）。</summary>
    public string TypeName { get; }
}
