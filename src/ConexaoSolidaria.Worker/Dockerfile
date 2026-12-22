# Contexto de build: raiz da solução
# docker build -f src/ConexaoSolidaria.Worker/Dockerfile -t conexao-solidaria-worker .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Só os .csproj primeiro, para reaproveitar o cache do restore
COPY src/ConexaoSolidaria.Contracts/ConexaoSolidaria.Contracts.csproj src/ConexaoSolidaria.Contracts/
COPY src/ConexaoSolidaria.Worker/ConexaoSolidaria.Worker.csproj src/ConexaoSolidaria.Worker/
RUN dotnet restore src/ConexaoSolidaria.Worker/ConexaoSolidaria.Worker.csproj

COPY src/ConexaoSolidaria.Contracts/ src/ConexaoSolidaria.Contracts/
COPY src/ConexaoSolidaria.Worker/ src/ConexaoSolidaria.Worker/
RUN dotnet publish src/ConexaoSolidaria.Worker/ConexaoSolidaria.Worker.csproj \
    --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Worker.dll"]
