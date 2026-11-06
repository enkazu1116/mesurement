FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish MeasurementSystemAPI.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER root
RUN mkdir -p /app/Logs /data/images /data/pdfs && chown -R app:app /app /data
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Hosting__Https=false \
    ImageSettings__Directory=/data/images \
    ImageSettings__URL=http://measurement-api/images \
    PdfSettings__Directory=/data/pdfs \
    PdfSettings__URL=http://measurement-api/pdfs
EXPOSE 8080
ENTRYPOINT ["dotnet", "MeasurementSystemAPI.dll"]
