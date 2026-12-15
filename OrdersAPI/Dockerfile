# ---- Build stage -------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore is cached separately from the source so code changes rebuild faster.
COPY Directory.Build.props ./
COPY Shared/Contracts/Contracts.csproj Shared/Contracts/
COPY OrdersAPI/OrdersAPI.csproj OrdersAPI/
RUN dotnet restore OrdersAPI/OrdersAPI.csproj

COPY Shared/ Shared/
COPY OrdersAPI/ OrdersAPI/
RUN dotnet publish OrdersAPI/OrdersAPI.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime stage -----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OrdersAPI.dll"]
