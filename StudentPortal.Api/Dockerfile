# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore
COPY ["StudentPortal.Api.csproj", "./"]
RUN dotnet restore "./StudentPortal.Api.csproj"

# Copy everything else and build
COPY . .
RUN dotnet publish "./StudentPortal.Api.csproj" -c Release -o /app/publish

# Run stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Environment setup
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000

# Entry point
ENTRYPOINT ["dotnet", "StudentPortal.Api.dll"]
