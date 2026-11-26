using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class RoomServiceTests
{
    public static IEnumerable<object[]> AddRoomCases =>
        RoomServiceCases.AddRoomCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> MutationWithoutStatusCheckCases =>
        RoomServiceCases.MutationWithoutStatusCheckCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditRoomCases =>
        RoomServiceCases.EditRoomCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、部屋追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddRoomCases))]
    public async Task AddRoom_uses_shared_cases(RoomServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new RoomService(ctx.Api);

        // RoomService から部屋追加 API を呼び出し（既定 templateId=39）
        var result = await service.AddRoom(30, 101);

        // add-room へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MRooms/add-room", request.RequestUri!.AbsoluteUri);
        Assert.Contains("floorId=30", request.RequestUri.Query);
        Assert.Contains("roomNumber=101", request.RequestUri.Query);
        Assert.Contains("floorPlanTemplateId=39", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(40, result!.Id);
            Assert.Equal(101, result.RoomNumber);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * 指定テンプレート ID で部屋追加する
     */
    [Fact]
    public async Task AddRoom_custom_template_id_is_sent()
    {
        using var ctx = ServiceTestContext.Create(HttpStatusCode.OK, ServiceFixtures.RoomJson);
        var service = new RoomService(ctx.Api);

        await service.AddRoom(30, 102, templateId: 55);

        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Contains("floorPlanTemplateId=55", request.RequestUri!.Query);
    }

    /**
     * テストケースを使用し、部屋の前挿入を検証する
     */
    [Theory]
    [MemberData(nameof(MutationWithoutStatusCheckCases))]
    public async Task InsertRoomBefore_uses_shared_cases(RoomServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new RoomService(ctx.Api);

        // RoomService から部屋挿入 API を呼び出し
        var result = await service.InsertRoomBefore(30, 100);

        // add-room へ insertRoomNumber 付きで POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MRooms/add-room", request.RequestUri!.AbsoluteUri);
        Assert.Contains("insertRoomNumber=100", request.RequestUri.Query);
        Assert.Contains("floorPlanTemplateId=39", request.RequestUri.Query);

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }

    /**
     * テストケースを使用し、部屋の末尾複写を検証する
     */
    [Theory]
    [MemberData(nameof(MutationWithoutStatusCheckCases))]
    public async Task CopyRoomAppend_uses_shared_cases(RoomServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new RoomService(ctx.Api);

        // RoomService から部屋複写 API を呼び出し
        var result = await service.CopyRoomAppend(30, 40, 103);

        // copy-room-append へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MRooms/copy-room-append", request.RequestUri!.AbsoluteUri);
        Assert.Contains("sourceRoomId=40", request.RequestUri.Query);
        Assert.Contains("newRoomNumber=103", request.RequestUri.Query);

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }

    /**
     * テストケースを使用し、部屋の前挿入複写を検証する
     */
    [Theory]
    [MemberData(nameof(MutationWithoutStatusCheckCases))]
    public async Task CopyRoomInsertBefore_uses_shared_cases(RoomServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new RoomService(ctx.Api);

        // RoomService から部屋前挿入複写 API を呼び出し
        var result = await service.CopyRoomInsertBefore(30, 40, 99, 101);

        // copy-room-insertbefore へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MRooms/copy-room-insertbefore", request.RequestUri!.AbsoluteUri);
        Assert.Contains("anchorRoomNumber=101", request.RequestUri.Query);

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }

    /**
     * テストケースを使用し、部屋削除を検証する
     */
    [Theory]
    [MemberData(nameof(MutationWithoutStatusCheckCases))]
    public async Task DeleteRoom_uses_shared_cases(RoomServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new RoomService(ctx.Api);

        // RoomService から部屋削除 API を呼び出し
        var result = await service.DeleteRoom(40);

        // delete-room へ PUT していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Contains("/MRooms/delete-room", request.RequestUri!.AbsoluteUri);
        Assert.Contains("roomId=40", request.RequestUri.Query);

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }

    /**
     * テストケースを使用し、部屋編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditRoomCases))]
    public async Task EditRoom_uses_shared_cases(RoomServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new RoomService(ctx.Api);
        var model = new RoomViewModel { Id = 40, RoomNumber = 201 };

        // RoomService から部屋編集 API を呼び出し
        var result = await service.EditRoom(model);

        // edit-room へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MRooms/edit-room", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(40, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal(201, body.RootElement.GetProperty("roomNumber").GetInt32());
        }

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }
}
