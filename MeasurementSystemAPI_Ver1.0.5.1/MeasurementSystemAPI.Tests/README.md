# MeasurementSystemAPI integration tests

These tests exercise the API over HTTP against an isolated PostgreSQL 16 container. Docker is required. The fixture restores the schema only from the repository's PostgreSQL custom-format dump; tests do not connect to the configured application database and do not import production rows.

Run from this directory:

```sh
dotnet test --collect:"XPlat Code Coverage"
```

Coverage output is a review aid only. There is deliberately no percentage threshold.

Keep each controller's integration tests in a separate `*ApiTests.cs` file and its reusable input and expected-result data in a corresponding `*ApiCases.cs` file. Each case should state its request and expected HTTP outcome, then verify the PostgreSQL side effect where the endpoint changes data. Keep shared host configuration in `ApiTestFactory.cs` and database lifecycle/setup in `PostgreSqlFixture.cs`.
