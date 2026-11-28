using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class CustomerApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public CustomerApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    public static IEnumerable<object[]> AddCustomerCases =>
        CustomerApiCases.AddCustomer.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditCustomerCases =>
        CustomerApiCases.EditCustomer.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteCustomerCases =>
        CustomerApiCases.DeleteCustomer.Select(testCase => new object[] { testCase });

    /**
     * テストケースを使用し、異なる入力をテストする
     */
    [Theory]
    [MemberData(nameof(AddCustomerCases))]
    public async Task AddCustomer_uses_shared_cases_and_persists_expected_rows(CustomerApiCase testCase)
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.ForWorker());

        // CustoremControllerからAPIを呼び出し
        var query = new Dictionary<string, string?> {
            ["customerCode"] = testCase.CustomerCode
        };
        if (testCase.CustomerName is not null)
            query["customerName"] = testCase.CustomerName;

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        using var response =
            await client.PostAsync(
                "/api/MCustomers/add-customer?" + QueryString(query),
                null
            );
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == (HttpStatusCode)testCase.ExpectedStatus,
            $"Expected {(HttpStatusCode)testCase.ExpectedStatus}, actual {response.StatusCode}: {body}");

        // 期待するメッセージが取得できているか検証
        if (testCase.ExpectedMessage is not null)
            Assert.Contains(testCase.ExpectedMessage, body);

        // DB情報をファクトリーから取得
        await using var scope =
            _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // 統合テスト用DBからレコードを取得
        var rows =
            await db.MCustomers
                .AsNoTracking()
                .ToListAsync();

        if (testCase.ExpectedStatus == 200)
        {
            // 正常系テスト
            var inserted = Assert.Single(rows);
            Assert.Equal(testCase.CustomerCode, inserted.Code);
            Assert.Equal(testCase.CustomerName, inserted.Name);
            Assert.False(inserted.DeleteFlag);
            Assert.Equal("integration-worker", inserted.InsertUser);
            Assert.Equal("integration-worker", inserted.UpdateUser);
        }
        else
        {
            // 異常系テスト
            Assert.Empty(rows);
        }
    }

    /**
     * 認証リクエスト
     */
    [Fact]
    public async Task AddCustomer_requires_authentication()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();
        using var response =
            await client.PostAsync(
                "/api/MCustomers/add-customer?customerName=Unauthorized",
                null
            );

        // 未入力時のエラー検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * ユーザーIDの形式不正を検証
     */
    [Fact]
    public async Task GetCustomers_rejects_authenticated_user_without_numeric_user_id()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.ForWorker("not-a-number"));

        using var response = await client.GetAsync("/api/MCustomers");

        // 異常系テストを検証し、期待されるメッセージが含まれていることを確認
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("invalid user id", await response.Content.ReadAsStringAsync());
    }

    /**
     * テストケースを使用し、異なる入力で顧客情報を編集する
     */
    [Theory]
    [MemberData(nameof(EditCustomerCases))]
    public async Task EditCustomer_uses_shared_cases_and_persists_expected_rows(CustomerEditApiCase testCase)
    {
        await _database.ResetAsync();
        if (testCase.Id != "edit-missing-id")
        {
            await SeedCustomersAsync(new CustomerSeed(
                testCase.TargetId,
                "BEFORE",
                "編集前",
                testCase.SeedDeleted));
        }

        using var client = CreateAuthenticatedClient();
        var request = new CustomerViewModel
        {
            Id = testCase.TargetId,
            Code = testCase.CustomerCode!,
            Name = testCase.CustomerName!,
            UpdateDateTime = ""
        };

        // CustoremControllerからAPIを呼び出し
        using var response =
            await client.PutAsJsonAsync(
                "/api/MCustomers/edit-customer",
                request);

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == (HttpStatusCode)testCase.ExpectedStatus,
            $"Expected {(HttpStatusCode)testCase.ExpectedStatus}, actual {response.StatusCode}: {body}");
        if (testCase.ExpectedMessage is not null)
            Assert.Contains(testCase.ExpectedMessage, body);

        if (testCase.Id == "edit-missing-id")
        {
            // 対象が存在しないためDBにレコードが追加されないことを検証
            await using var scope = _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            Assert.Empty(await db.MCustomers.AsNoTracking().ToListAsync());
        }
        else
        {
            // 統合テスト用DBからレコードを取得
            var row = await FindCustomerAsync(testCase.TargetId);
            if (testCase.ExpectedStatus == 200)
            {
                // 正常系テスト
                Assert.Equal(testCase.CustomerCode, row.Code);
                Assert.Equal(testCase.CustomerName, row.Name);
                Assert.Equal("integration-worker", row.UpdateUser);
                Assert.False(row.DeleteFlag);
            }
            else
            {
                // 異常系テスト
                Assert.Equal("BEFORE", row.Code);
                Assert.Equal("編集前", row.Name);
                Assert.Equal(testCase.SeedDeleted, row.DeleteFlag);
            }
        }
    }

    /**
     * テストケースを使用し、異なる入力で顧客情報を削除する
     */
    [Theory]
    [MemberData(nameof(DeleteCustomerCases))]
    public async Task DeleteCustomer_uses_shared_cases_and_persists_expected_rows(CustomerDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        if (testCase.TargetId == 1)
            await SeedCustomersAsync(new CustomerSeed(1, "DELETE01", "削除対象", testCase.SeedDeleted));

        using var client = CreateAuthenticatedClient();

        // CustoremControllerからAPIを呼び出し
        using var response =
            await client.PutAsync(
                $"/api/MCustomers/delete-customer?id={testCase.TargetId}",
                null);

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        if (testCase.ExpectedMessage is not null)
            Assert.Contains(testCase.ExpectedMessage, body);

        // 統合テスト用DBからレコードを取得
        if (testCase.TargetId == 1)
        {
            var row = await FindCustomerAsync(1);
            if (testCase.ExpectedStatus == 200)
            {
                // 正常系テスト
                Assert.True(row.DeleteFlag);
                Assert.Equal("integration-worker", row.UpdateUser);
            }
            else
            {
                // 異常系テスト
                Assert.Equal(testCase.SeedDeleted, row.DeleteFlag);
            }
        }
        else
        {
            await using var scope =
                _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // 顧客テーブルが空であることを検証
            Assert.Empty(
                await db.MCustomers.AsNoTracking()
                        .ToListAsync()
            );
        }
    }

    /**
     * 管理者は削除されていない顧客をコード順に取得する
     */
    [Fact]
    public async Task GetCustomers_admin_returns_active_customers_in_code_order()
    {
        await _database.ResetAsync();
        await SeedCustomersAsync(CustomerApiCases.ListCustomers);
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());

        // CustoremControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MCustomers");

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var customers =
            await response.Content
                .ReadFromJsonAsync<List<CustomerViewModel>>();

        // 削除されていない顧客情報を検証
        Assert.NotNull(customers);
        Assert.Equal(
            new[] {
                "C001",
                "C002",
                "-"
            },
            customers.Select(customer => customer.Code)
        );

        // 削除済みの顧客が取得できないことを検証
        Assert.DoesNotContain(customers, customer => customer.Name == "削除済み");
    }

    /**
     * 作業者に割当がない場合は顧客一覧を取得できない
     */
    [Fact]
    public async Task GetCustomers_worker_without_assignments_returns_not_found()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // CustoremControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MCustomers");

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("割当てられた顧客情報がありません。", await response.Content.ReadAsStringAsync());
    }

    /**
     * 作業者は割当現場の顧客だけを取得する
     */
    [Fact]
    public async Task GetCustomers_worker_returns_only_assigned_customers()
    {
        await _database.ResetAsync();
        await SeedWorkerAssignmentsAsync();
        using var client = CreateAuthenticatedClient();

        // CustoremControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MCustomers");

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var customers = await response.Content.ReadFromJsonAsync<List<CustomerViewModel>>();
        Assert.NotNull(customers);
        Assert.Equal(new[] { "C001" }, customers.Select(customer => customer.Code));
    }

    private HttpClient CreateAuthenticatedClient(string? token = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", token ?? TestJwt.ForWorker());
        return client;
    }

    private async Task SeedCustomersAsync(params CustomerSeed[] customers)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var now = new DateTime(2026, 1, 1);
        db.MCustomers.AddRange(customers.Select(customer => new MCustomer
        {
            Id = customer.Id,
            Code = customer.Code,
            Name = customer.Name,
            DeleteFlag = customer.Deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        }));
        await db.SaveChangesAsync();
    }

    private async Task SeedWorkerAssignmentsAsync()
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var now = new DateTime(2026, 1, 1);
        var role = new MRole
        {
            Id = 1,
            Name = "ROLE_WORKER",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var user = new MUser
        {
            Id = 1,
            LoginId = "worker",
            Name = "worker",
            Password = "unused",
            RoleId = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var customer = new MCustomer
        {
            Id = 1,
            Code = "C001",
            Name = "割当顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var unassignedCustomer = new MCustomer
        {
            Id = 2,
            Code = "C002",
            Name = "未割当顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var site = new MSite
        {
            Id = 1,
            CustomerId = 1,
            Name = "割当現場",
            DeleteFlag = false,
            Complete = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.AddRange(role, user, customer, unassignedCustomer, site);
        db.MAssignments.Add(new MAssignment
        {
            Id = 1,
            UserId = 1,
            SiteId = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
    }

    private async Task<MCustomer> FindCustomerAsync(int id)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        return await db.MCustomers
            .AsNoTracking()
            .SingleAsync(customer => customer.Id == id);
    }

    private static string QueryString(Dictionary<string, string?> values) =>
        string.Join("&", values.Where(pair => pair.Value is not null)
            .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value!)}"));

    public void Dispose() => _factory.Dispose();
}
