FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Kopiert die Projektdatei und lädt Abhängigkeiten
COPY ["Paperless.Worker/Paperless.Worker.csproj", "Paperless.Worker/"]
RUN dotnet restore "Paperless.Worker/Paperless.Worker.csproj"

# Kopiert den Rest des Codes und baut die App
COPY . .
WORKDIR "/src/Paperless.Worker"
RUN dotnet build "Paperless.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Paperless.Worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app

# --- WICHTIG: Tesseract installieren ---
RUN apt-get update && apt-get install -y tesseract-ocr libtesseract-dev ghostscript
# ---------------------------------------

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Paperless.Worker.dll"]