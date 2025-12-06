# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Paperless.RestAPI/Paperless.RestAPI.csproj", "Paperless.RestAPI/"]
RUN dotnet restore "./Paperless.RestAPI/Paperless.RestAPI.csproj"
COPY . .
WORKDIR "/src/Paperless.RestAPI"
RUN dotnet build "./Paperless.RestAPI.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Paperless.RestAPI.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app

# Copy the published .NET app
COPY --from=publish /app/publish .

# Wait script for RabbitMQ to start, otherwise RestAPI thinks RabbitMQ is down and throws errors.
COPY wait-for-it.sh /app/wait-for-it.sh
RUN sed -i 's/\r$//' /app/wait-for-it.sh && chmod +x /app/wait-for-it.sh
ENTRYPOINT ["/app/wait-for-it.sh", "rabbitmq:5672", "-t", "90", "--", "dotnet", "Paperless.RestAPI.dll"]
