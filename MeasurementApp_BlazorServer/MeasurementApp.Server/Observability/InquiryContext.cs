using System.Security.Cryptography;

namespace MeasurementApp.Observability;

/**
 * 問い合わせ番号（画面に表示し、利用者が問い合わせ時に伝える番号）。
 *
 * Blazor Server の Scoped は回路（タブ）単位なので、タブごとに 1 つの番号になる。
 * API 呼び出しには X-Inquiry-Id ヘッダーで渡し、Blazor / API 双方のスパンとログに
 * ms.inquiry_id 属性として記録する。保守担当者は Cloud Trace / Cloud Logging でこの値を検索する。
 *
 * 個人を特定する情報は含めない（ランダムな 8 文字）。
 */
public sealed class InquiryContext
{
    public const string HeaderName = "X-Inquiry-Id";
    public const string AttributeName = "ms.inquiry_id";

    // 読み間違えやすい 0/O・1/I/L を除いた 31 文字
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    public InquiryContext()
    {
        var chars = RandomNumberGenerator.GetItems<char>(Alphabet, 8);
        Id = $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}";
    }

    /** 表示用の問い合わせ番号（例: K7P2-QX9M） */
    public string Id { get; }
}
