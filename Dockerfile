# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaura primeiro só com o csproj, para aproveitar o cache de camadas
COPY src/Palpitheon.Api/Palpitheon.Api.csproj src/Palpitheon.Api/
RUN dotnet restore src/Palpitheon.Api/Palpitheon.Api.csproj

COPY src/ src/
RUN dotnet publish src/Palpitheon.Api/Palpitheon.Api.csproj -c Release -o /app/publish --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

# A imagem já traz um usuário sem privilégios e escuta na 8080 por padrão.
# Sem ASPNETCORE_ENVIRONMENT, o ambiente é Production (Swagger desligado, sem user-secrets).
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Palpitheon.Api.dll"]
