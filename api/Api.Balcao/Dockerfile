# Estágio 1: compila e publica a API com o SDK do .NET
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só os .csproj primeiro: o "restore" fica em cache enquanto os pacotes não mudarem
COPY Api.Balcao/Api.Balcao.csproj Api.Balcao/
COPY Api.Balcao.Application/Api.Balcao.Application.csproj Api.Balcao.Application/
COPY Api.Balcao.Domain/Api.Balcao.Domain.csproj Api.Balcao.Domain/
COPY Api.Balcao.Infrastructure/Api.Balcao.Infrastructure.csproj Api.Balcao.Infrastructure/
RUN dotnet restore Api.Balcao/Api.Balcao.csproj

COPY . .
RUN dotnet publish Api.Balcao/Api.Balcao.csproj -c Release -o /app --no-restore

# Estágio 2: imagem final só com o runtime do ASP.NET (bem menor, sem o SDK)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.Balcao.dll"]
