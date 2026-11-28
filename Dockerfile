# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Copy csproj and restore
COPY ["src/OgrenciDanismanlik.Web/OgrenciDanismanlik.Web.csproj", "src/OgrenciDanismanlik.Web/"]
RUN dotnet restore "src/OgrenciDanismanlik.Web/OgrenciDanismanlik.Web.csproj"

# Copy source code and build
COPY ["src/OgrenciDanismanlik.Web/", "src/OgrenciDanismanlik.Web/"]
WORKDIR "/app/src/OgrenciDanismanlik.Web"
RUN dotnet publish "OgrenciDanismanlik.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# PDFsharp-MigraDoc ve Türkçe karakter desteği için sistem fontları
RUN apt-get update \
    && apt-get install -y --no-install-recommends fontconfig fonts-liberation \
    && rm -rf /var/lib/apt/lists/*

# Turkish culture support
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
ENV LC_ALL=tr_TR.UTF-8
ENV LANG=tr_TR.UTF-8

COPY --from=build /app/publish .

# Directory for uploaded student photos
RUN mkdir -p /app/wwwroot/uploads/photos

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "OgrenciDanismanlik.Web.dll"]
