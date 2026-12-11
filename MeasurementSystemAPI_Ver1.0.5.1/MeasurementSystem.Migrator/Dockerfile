# Cloud Run Jobs（ms-<env>-migrate）用のスキーマ移行イメージ
# ビルドコンテキストは親ディレクトリ（MeasurementSystemAPI_Ver1.0.5.1/）
#   docker build -f MeasurementSystem.Migrator/Dockerfile .
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MeasurementSystem.Data/ MeasurementSystem.Data/
COPY MeasurementSystem.Migrator/ MeasurementSystem.Migrator/
RUN dotnet publish MeasurementSystem.Migrator/MeasurementSystem.Migrator.csproj -c Release -o /app /p:UseAppHost=false

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app .
USER app
ENTRYPOINT ["dotnet", "MeasurementSystem.Migrator.dll"]
