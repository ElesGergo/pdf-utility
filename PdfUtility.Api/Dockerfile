FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PdfUtility.Api.csproj", "./"]
RUN dotnet restore "PdfUtility.Api.csproj"
COPY . .
RUN dotnet publish "PdfUtility.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0-bookworm-slim AS final
RUN apt-get update \
    && apt-get install -y --no-install-recommends libreoffice qpdf \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "PdfUtility.Api.dll"]
