using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class CustomerServiceTests
{
    public static IEnumerable<object[]> GetCustomersCases =>
        CustomerServiceCases.GetCustomersCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddCustomerCases =>
        CustomerServiceCases.AddCustomerCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditCustomerCases =>
        CustomerServiceCases.EditCustomerCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> DeleteCustomerCases =>
        CustomerServiceCases.DeleteCustomerCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、顧客一覧取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetCustomersCases))]
    public async Task GetCustomers_uses_shared_cases(CustomerServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new CustomerService(ctx.Api);

        // CustomerService から顧客一覧 API を呼び出し
        var result = await service.GetCustomers();

        // MCustomers へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.EndsWith("/MCustomers", request.RequestUri!.AbsoluteUri);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            // 正常系テストを検証
            Assert.NotNull(result);
            Assert.Single(result!);
            Assert.Equal(1, result![0].Id);
            Assert.Equal("顧客A", result[0].Name);
        }
        else
        {
            // 異常系テストを検証
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、顧客追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddCustomerCases))]
    public async Task AddCustomer_uses_shared_cases(CustomerServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new CustomerService(ctx.Api);

        // CustomerService から顧客追加 API を呼び出し
        var result = await service.AddCustomer("C001", "顧客A");

        // add-customer へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MCustomers/add-customer", request.RequestUri!.AbsoluteUri);
        Assert.Contains("customerCode=C001", request.RequestUri.Query);
        Assert.Contains("customerName=", request.RequestUri.Query);
        ctx.AssertBearer();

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
     * 顧客名が null のとき空文字に補正して送信する
     */
    [Fact]
    public async Task AddCustomer_null_name_sends_empty_string()
    {
        using var ctx = ServiceTestContext.Create(HttpStatusCode.OK, ServiceFixtures.EmptyObjectJson);
        var service = new CustomerService(ctx.Api);

        await service.AddCustomer("C002", null!);

        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Contains("customerName=", request.RequestUri!.Query);
        Assert.DoesNotContain("customerName=null", request.RequestUri.Query);
    }

    /**
     * テストケースを使用し、顧客編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditCustomerCases))]
    public async Task EditCustomer_uses_shared_cases(CustomerServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new CustomerService(ctx.Api);
        var model = new CustomerViewModel { Id = 1, Code = "C001", Name = "顧客B" };

        // CustomerService から顧客編集 API を呼び出し
        var result = await service.EditCustomer(model);

        // edit-customer へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MCustomers/edit-customer", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(1, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal("顧客B", body.RootElement.GetProperty("name").GetString());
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

    /**
     * テストケースを使用し、顧客削除を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteCustomerCases))]
    public async Task DeleteCustomer_uses_shared_cases(CustomerServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new CustomerService(ctx.Api);

        // CustomerService から顧客削除 API を呼び出し
        var result = await service.DeleteCustomer(1);

        // delete-customer へ PUT していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Contains("/MCustomers/delete-customer", request.RequestUri!.AbsoluteUri);
        Assert.Contains("id=1", request.RequestUri.Query);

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
