# ---- Build stage -------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore is cached separately from the source so code changes rebuild faster.
COPY Directory.Build.props ./
COPY Shared/Contracts/Contracts.csproj Shared/Contracts/
COPY ProductsAPI/ProductsAPI.csproj ProductsAPI/
RUN dotnet restore ProductsAPI/ProductsAPI.csproj

COPY Shared/ Shared/
COPY ProductsAPI/ ProductsAPI/
RUN dotnet publish ProductsAPI/ProductsAPI.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime stage -----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProductsAPI.dll"]
