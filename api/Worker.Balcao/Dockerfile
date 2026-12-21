# Estágio 1: compila e publica o worker com o SDK do .NET
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só os .csproj primeiro: o "restore" fica em cache enquanto os pacotes não mudarem
COPY Worker.Balcao/Worker.Balcao.csproj Worker.Balcao/
COPY Api.Balcao.Application/Api.Balcao.Application.csproj Api.Balcao.Application/
COPY Api.Balcao.Domain/Api.Balcao.Domain.csproj Api.Balcao.Domain/
COPY Api.Balcao.Infrastructure/Api.Balcao.Infrastructure.csproj Api.Balcao.Infrastructure/
RUN dotnet restore Worker.Balcao/Worker.Balcao.csproj

COPY . .
RUN dotnet publish Worker.Balcao/Worker.Balcao.csproj -c Release -o /app --no-restore

# Estágio 2: imagem final só com o runtime do ASP.NET (o painel do Hangfire é uma página web)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Worker.Balcao.dll"]
