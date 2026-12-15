using Microsoft.AspNetCore.Components.Server.Circuits;

namespace MeasurementApp.Observability;

/**
 * 回路（タブ）への入力処理（ボタン操作・JS 呼び出しなど）ごとに、
 * ログスコープ ms.inquiry_id を張る。
 * 画面操作中に出たログ（例外を含む）を、問い合わせ番号で Cloud Logging から検索できるようにする。
 */
public sealed class InquiryCircuitHandler : CircuitHandler
{
    private readonly InquiryContext _inquiry;
    private readonly ILogger<InquiryCircuitHandler> _logger;

    public InquiryCircuitHandler(InquiryContext inquiry, ILogger<InquiryCircuitHandler> logger)
    {
        _inquiry = inquiry;
        _logger = logger;
    }

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next)
    {
        return async context =>
        {
            using (_logger.BeginScope(new Dictionary<string, object>
            {
                [InquiryContext.AttributeName] = _inquiry.Id,
            }))
            {
                await next(context);
            }
        };
    }
}
