FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Paket geri yüklemesini önbelleklemek için önce proje dosyaları
COPY Directory.Build.props Imece.slnx ./
COPY src/Imece.Domain/Imece.Domain.csproj src/Imece.Domain/
COPY src/Imece.Application/Imece.Application.csproj src/Imece.Application/
COPY src/Imece.Infrastructure/Imece.Infrastructure.csproj src/Imece.Infrastructure/
COPY src/Imece.Api/Imece.Api.csproj src/Imece.Api/
COPY tests/Imece.Domain.Tests/Imece.Domain.Tests.csproj tests/Imece.Domain.Tests/
RUN dotnet restore Imece.slnx

COPY . .
RUN dotnet test tests/Imece.Domain.Tests/Imece.Domain.Tests.csproj --no-restore -c Release
RUN dotnet publish src/Imece.Api/Imece.Api.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Imece.Api.dll"]
