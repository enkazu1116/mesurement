# Cloud Run は linux/amd64 必須（Apple Silicon でも amd64 でビルドする）
#
# ビルドコンテキストは 1 つ上の MeasurementSystemAPI_Ver1.0.5.1/（MeasurementSystem.Domain を参照するため）。
#   cd MeasurementSystemAPI_Ver1.0.5.1
#   docker build -f MeasurementSystemAPI/Dockerfile .
# 除外ルールはコンテキスト直下の .dockerignore にある。
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MeasurementSystem.Domain/ MeasurementSystem.Domain/
COPY MeasurementSystemAPI/ MeasurementSystemAPI/
RUN dotnet publish MeasurementSystemAPI/MeasurementSystemAPI.csproj -c Release -o /app /p:UseAppHost=false

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER root
RUN mkdir -p /app/Logs && chown -R app:app /app
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Hosting__Https=false
EXPOSE 8080
ENTRYPOINT ["dotnet", "MeasurementSystemAPI.dll"]
