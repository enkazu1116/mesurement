using System.Diagnostics.CodeAnalysis;

namespace MeasurementSystem.Domain.Common;

/// <summary>
/// Read-Once オブジェクトを 2 回目に読み出そうとしたときの例外。
/// </summary>
/// <remarks>
/// 発生したら呼び出し側のバグ（同じ秘密値の使い回し）なので、捕まえて握りつぶさないこと。
/// </remarks>
[SuppressMessage(
    "Roslynator",
    "RCS1194:Implement exception constructors",
    Justification = "失敗した型の名前（TypeName）を必ず受け取る設計のため、標準の引数なし・メッセージのみのコンストラクタは提供しない。"
)]
public sealed class ValueAlreadyConsumedException : InvalidOperationException
{
    public ValueAlreadyConsumedException(string typeName)
        : base($"{typeName} は既に読み出されています。Read-Once オブジェクトは 1 回しか読み出せません。")
    {
        TypeName = typeName;
    }

    /// <summary>読み出し済みだった型の名前。</summary>
    public string TypeName { get; }
}
