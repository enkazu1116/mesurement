# Cloud Run は linux/amd64 必須（Apple Silicon でも amd64 でビルドする）
# ビルドコンテキストはリポジトリルート（MeasurementSystem.Domain を参照するため）:
#   docker build -f MeasurementApp_BlazorServer/MeasurementApp.Server/Dockerfile .
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain/ MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain/
COPY MeasurementApp_BlazorServer/MeasurementApp.Client/ MeasurementApp_BlazorServer/MeasurementApp.Client/
COPY MeasurementApp_BlazorServer/MeasurementApp.Server/ MeasurementApp_BlazorServer/MeasurementApp.Server/
RUN dotnet publish MeasurementApp_BlazorServer/MeasurementApp.Server/MeasurementApp.Server.csproj -c Release -o /app /p:UseAppHost=false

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
ENTRYPOINT ["dotnet", "MeasurementApp.Server.dll"]
