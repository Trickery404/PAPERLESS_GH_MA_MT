FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Paperless.GenAIWorker/Paperless.GenAIWorker.csproj", "Paperless.GenAIWorker/"]
RUN dotnet restore "Paperless.GenAIWorker/Paperless.GenAIWorker.csproj"
COPY . .
WORKDIR "/src/Paperless.GenAIWorker"
RUN dotnet build "Paperless.GenAIWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Paperless.GenAIWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Paperless.GenAIWorker.dll"]