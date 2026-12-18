using System.Text.Json;
using MeasurementApp.Models.Dto;
using Microsoft.JSInterop;

namespace MeasurementApp.Features.OfflineDraft;

/// <summary>
/// 端末に保存される窓採寸の下書きエンベロープ。
/// </summary>
public sealed record MeasurementDraftEnvelope(
    int WindowId,
    WindowDetailDto Payload,
    DateTimeOffset SavedAtUtc,
    string? SavedBy = null,
    int SchemaVersion = 1);

/// <summary>
/// 一括同期の結果サマリー。
/// </summary>
public sealed record DraftSyncSummary(
    int SyncedCount,
    int FailedCount,
    IReadOnlyList<int> FailedWindowIds);

/// <summary>
/// ブラウザ localStorage / IndexedDB への下書き永続化を抽象化するポート。
/// </summary>
public interface IOfflineDraftStorage
{
    ValueTask<bool> SaveRawAsync(string key, string jsonPayload, CancellationToken ct = default);
    ValueTask<string?> LoadRawAsync(string key, CancellationToken ct = default);
    ValueTask<bool> RemoveRawAsync(string key, CancellationToken ct = default);
    ValueTask<IReadOnlyList<string>> ListKeysAsync(CancellationToken ct = default);
    ValueTask<bool> IsOnlineAsync(CancellationToken ct = default);
}

/// <summary>
/// JS モジュール経由でブラウザの localStorage とオンライン状態を扱う実装。
/// </summary>
public sealed class BrowserOfflineDraftStorage : IOfflineDraftStorage, IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;

    public BrowserOfflineDraftStorage(IJSRuntime js)
    {
        _js = js;
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync(CancellationToken ct)
    {
        _module ??= await _js.InvokeAsync<IJSObjectReference>("import", ct, "./js/offline-draft.js");
        return _module;
    }

    public async ValueTask<bool> SaveRawAsync(string key, string jsonPayload, CancellationToken ct = default)
    {
        var mod = await GetModuleAsync(ct);
        return await mod.InvokeAsync<bool>("saveDraft", ct, key, jsonPayload);
    }

    public async ValueTask<string?> LoadRawAsync(string key, CancellationToken ct = default)
    {
        var mod = await GetModuleAsync(ct);
        return await mod.InvokeAsync<string?>("loadDraft", ct, key);
    }

    public async ValueTask<bool> RemoveRawAsync(string key, CancellationToken ct = default)
    {
        var mod = await GetModuleAsync(ct);
        return await mod.InvokeAsync<bool>("removeDraft", ct, key);
    }

    public async ValueTask<IReadOnlyList<string>> ListKeysAsync(CancellationToken ct = default)
    {
        var mod = await GetModuleAsync(ct);
        return await mod.InvokeAsync<string[]>("listDraftKeys", ct);
    }

    public async ValueTask<bool> IsOnlineAsync(CancellationToken ct = default)
    {
        var mod = await GetModuleAsync(ct);
        return await mod.InvokeAsync<bool>("isOnline", ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }
}

/// <summary>
/// 現場でのオフライン採寸下書き保存・復元・再接続時の一括同期を担うアプリケーションサービス。
/// </summary>
public sealed class OfflineDraftService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IOfflineDraftStorage _storage;
    private readonly Func<DateTimeOffset> _clock;

    public OfflineDraftService(IOfflineDraftStorage storage, Func<DateTimeOffset>? clock = null)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public bool IsOnline { get; private set; } = true;
    public int PendingCount { get; private set; }
    public event Action? OnStateChanged;

    public static string BuildKey(int windowId) => $"window:{windowId}";

    public async Task RefreshStateAsync(CancellationToken ct = default)
    {
        IsOnline = await _storage.IsOnlineAsync(ct);
        var keys = await _storage.ListKeysAsync(ct);
        PendingCount = keys.Count;
        OnStateChanged?.Invoke();
    }

    public void UpdateOnlineStatus(bool isOnline)
    {
        if (IsOnline != isOnline)
        {
            IsOnline = isOnline;
            OnStateChanged?.Invoke();
        }
    }

    public async Task<bool> SaveDraftAsync(
        int windowId,
        WindowDetailDto detail,
        string? savedBy = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(detail);
        var envelope = new MeasurementDraftEnvelope(windowId, detail, _clock(), savedBy);
        var json = JsonSerializer.Serialize(envelope, JsonOptions);
        var saved = await _storage.SaveRawAsync(BuildKey(windowId), json, ct);
        if (saved)
        {
            PendingCount = (await _storage.ListKeysAsync(ct)).Count;
            OnStateChanged?.Invoke();
        }

        return saved;
    }

    public async Task<MeasurementDraftEnvelope?> TryLoadDraftAsync(int windowId, CancellationToken ct = default)
    {
        var raw = await _storage.LoadRawAsync(BuildKey(windowId), ct);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MeasurementDraftEnvelope>(raw, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async Task RemoveDraftAsync(int windowId, CancellationToken ct = default)
    {
        await _storage.RemoveRawAsync(BuildKey(windowId), ct);
        PendingCount = (await _storage.ListKeysAsync(ct)).Count;
        OnStateChanged?.Invoke();
    }

    public async Task<IReadOnlyList<MeasurementDraftEnvelope>> ListPendingDraftsAsync(CancellationToken ct = default)
    {
        var keys = await _storage.ListKeysAsync(ct);
        var drafts = new List<MeasurementDraftEnvelope>();

        foreach (var key in keys)
        {
            var raw = await _storage.LoadRawAsync(key, ct);
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            try
            {
                var envelope = JsonSerializer.Deserialize<MeasurementDraftEnvelope>(raw, JsonOptions);
                if (envelope is not null)
                {
                    drafts.Add(envelope);
                }
            }
            catch (JsonException)
            {
                // 壊れた JSON エントリは無視して他の下書きを救済する
            }
        }

        PendingCount = drafts.Count;
        return drafts;
    }

    public async Task<DraftSyncSummary> SyncAllPendingDraftsAsync(
        Func<WindowDetailDto, Task<bool>> uploader,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(uploader);

        var drafts = await ListPendingDraftsAsync(ct);
        var synced = 0;
        var failedIds = new List<int>();

        foreach (var draft in drafts)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var ok = await uploader(draft.Payload);
                if (ok)
                {
                    await _storage.RemoveRawAsync(BuildKey(draft.WindowId), ct);
                    synced++;
                }
                else
                {
                    failedIds.Add(draft.WindowId);
                }
            }
            catch (Exception)
            {
                failedIds.Add(draft.WindowId);
            }
        }

        PendingCount = (await _storage.ListKeysAsync(ct)).Count;
        OnStateChanged?.Invoke();

        return new DraftSyncSummary(synced, failedIds.Count, failedIds);
    }
}
