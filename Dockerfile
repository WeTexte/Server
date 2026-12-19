# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copie du csproj et restauration des dépendances (cache Docker)
COPY *.csproj ./
RUN dotnet restore

# Copie du reste du code et publication
COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Dossier de données persistantes (wetext.db, public_key.pem)
ENV WETEXT_DATA_DIR=/data
ENV WETEXT_PORT=7874
VOLUME ["/data"]

EXPOSE 7874

ENTRYPOINT ["dotnet", "WeText.dll"]
CMD ["serve"]