using MeasurementApp.Features.OfflineDraft;
using MeasurementApp.Models.Dto;
using Xunit;

namespace MeasurementApp.Server.Tests;

public sealed class OfflineDraftServiceTests
{
    private sealed class InMemoryOfflineDraftStorage : IOfflineDraftStorage
    {
        public Dictionary<string, string> Store { get; } = new(StringComparer.Ordinal);
        public bool Online { get; set; } = true;

        public ValueTask<bool> SaveRawAsync(string key, string jsonPayload, CancellationToken ct = default)
        {
            Store[key] = jsonPayload;
            return ValueTask.FromResult(true);
        }

        public ValueTask<string?> LoadRawAsync(string key, CancellationToken ct = default)
        {
            Store.TryGetValue(key, out var value);
            return ValueTask.FromResult<string?>(value);
        }

        public ValueTask<bool> RemoveRawAsync(string key, CancellationToken ct = default)
        {
            return ValueTask.FromResult(Store.Remove(key));
        }

        public ValueTask<IReadOnlyList<string>> ListKeysAsync(CancellationToken ct = default)
        {
            IReadOnlyList<string> keys = Store.Keys.ToList();
            return ValueTask.FromResult(keys);
        }

        public ValueTask<bool> IsOnlineAsync(CancellationToken ct = default)
            => ValueTask.FromResult(Online);
    }

    [Fact]
    public async Task SaveAndLoadDraft_RoundTripsWindowMeasurementPayload()
    {
        var storage = new InMemoryOfflineDraftStorage();
        var now = new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);
        var svc = new OfflineDraftService(storage, () => now);

        var detail = new WindowDetailDto { WindowNumberId = 42, W1 = 1200, H1 = 1800, Remarks = "現場メモ" };
        var saved = await svc.SaveDraftAsync(42, detail, "worker01");

        Assert.True(saved);
        Assert.Equal(1, svc.PendingCount);

        var loaded = await svc.TryLoadDraftAsync(42);
        Assert.NotNull(loaded);
        Assert.Equal(42, loaded.WindowId);
        Assert.Equal(1200, loaded.Payload.W1);
        Assert.Equal(1800, loaded.Payload.H1);
        Assert.Equal("現場メモ", loaded.Payload.Remarks);
        Assert.Equal("worker01", loaded.SavedBy);
        Assert.Equal(now, loaded.SavedAtUtc);
    }

    [Fact]
    public async Task TryLoadDraft_ReturnsNullWhenStoredJsonIsCorrupted()
    {
        var storage = new InMemoryOfflineDraftStorage();
        storage.Store[OfflineDraftService.BuildKey(7)] = "{not-valid-json";
        var svc = new OfflineDraftService(storage);

        var loaded = await svc.TryLoadDraftAsync(7);
        Assert.Null(loaded);
    }

    [Fact]
    public async Task SyncAllPendingDrafts_RemovesSucceededAndKeepsFailedDrafts()
    {
        var storage = new InMemoryOfflineDraftStorage();
        var svc = new OfflineDraftService(storage);

        await svc.SaveDraftAsync(1, new WindowDetailDto { WindowNumberId = 1, W1 = 900 });
        await svc.SaveDraftAsync(2, new WindowDetailDto { WindowNumberId = 2, W1 = 1100 });
        await svc.SaveDraftAsync(3, new WindowDetailDto { WindowNumberId = 3, W1 = 1300 });

        var summary = await svc.SyncAllPendingDraftsAsync(dto =>
        {
            if (dto.WindowNumberId == 2)
            {
                throw new HttpRequestException("Temporary network drop");
            }

            return Task.FromResult(dto.WindowNumberId != 3);
        });

        Assert.Equal(1, summary.SyncedCount);
        Assert.Equal(2, summary.FailedCount);
        Assert.Contains(2, summary.FailedWindowIds);
        Assert.Contains(3, summary.FailedWindowIds);
        Assert.Equal(2, svc.PendingCount);
        Assert.Null(await svc.TryLoadDraftAsync(1));
        Assert.NotNull(await svc.TryLoadDraftAsync(2));
        Assert.NotNull(await svc.TryLoadDraftAsync(3));
    }

    [Fact]
    public async Task RefreshStateAndConnectivityUpdate_TriggersStateChanged()
    {
        var storage = new InMemoryOfflineDraftStorage { Online = false };
        var svc = new OfflineDraftService(storage);
        var events = 0;
        svc.OnStateChanged += () => events++;

        await svc.RefreshStateAsync();
        Assert.False(svc.IsOnline);
        Assert.Equal(1, events);

        svc.UpdateOnlineStatus(true);
        Assert.True(svc.IsOnline);
        Assert.Equal(2, events);
    }
}
