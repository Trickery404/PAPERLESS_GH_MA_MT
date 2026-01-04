FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Paperless.ImportWorker/Paperless.ImportWorker.csproj", "Paperless.ImportWorker/"]
RUN dotnet restore "Paperless.ImportWorker/Paperless.ImportWorker.csproj"
COPY . .
WORKDIR "/src/Paperless.ImportWorker"
RUN dotnet build "Paperless.ImportWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Paperless.ImportWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:9.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Paperless.ImportWorker.dll"]