# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EcommerceApi/EcommerceApi.csproj src/EcommerceApi/
RUN dotnet restore src/EcommerceApi/EcommerceApi.csproj
COPY src/EcommerceApi/ src/EcommerceApi/
RUN dotnet publish src/EcommerceApi/EcommerceApi.csproj -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# The SQLite file lives in /data so it can be mounted as a volume.
RUN mkdir -p /data
ENV ASPNETCORE_URLS=http://+:8080 \
    ConnectionStrings__Default="Data Source=/data/ecommerce.db"
VOLUME /data
EXPOSE 8080

ENTRYPOINT ["dotnet", "EcommerceApi.dll"]
