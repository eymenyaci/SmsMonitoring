# .NET 7 SDK imajını kullan
FROM mcr.microsoft.com/dotnet/sdk:7.0 AS build

# Çalışma dizinini ayarla
WORKDIR /src

# Solution dosyasını kopyala
COPY *.sln ./

# Proje dosyalarını kopyala
COPY SmsGateway.Api/*.csproj ./SmsGateway.Api/
COPY SmsGateway.Core/*.csproj ./SmsGateway.Core/
COPY SmsGateway.Data/*.csproj ./SmsGateway.Data/
COPY SmsGateway.Providers/*.csproj ./SmsGateway.Providers/

# NuGet paketlerini geri yükle
RUN dotnet restore

# Tüm kaynak kodları kopyala
COPY SmsGateway.Api/ ./SmsGateway.Api/
COPY SmsGateway.Core/ ./SmsGateway.Core/
COPY SmsGateway.Data/ ./SmsGateway.Data/
COPY SmsGateway.Providers/ ./SmsGateway.Providers/

# Uygulamayı derle ve yayınla
WORKDIR /src/SmsGateway.Api
RUN dotnet publish -c Release -o /app/publish

# Runtime imajı - Ubuntu 22.04 tabanlı (MongoDB için uyumlu)
FROM ubuntu:22.04 AS runtime

# Sistem paketlerini güncelle ve .NET runtime kur
RUN apt-get update && \
    apt-get install -y wget curl gnupg software-properties-common && \
    wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb && \
    dpkg -i packages-microsoft-prod.deb && \
    apt-get update && \
    apt-get install -y aspnetcore-runtime-7.0

# MongoDB kurulumu (Ubuntu 22.04 için)
RUN curl -fsSL https://pgp.mongodb.com/server-7.0.asc | gpg -o /usr/share/keyrings/mongodb-server-7.0.gpg --dearmor && \
    echo "deb [ arch=amd64,arm64 signed-by=/usr/share/keyrings/mongodb-server-7.0.gpg ] https://repo.mongodb.org/apt/ubuntu jammy/mongodb-org/7.0 multiverse" | tee /etc/apt/sources.list.d/mongodb-org-7.0.list && \
    apt-get update && \
    apt-get install -y mongodb-org && \
    mkdir -p /data/db && \
    chown -R mongodb:mongodb /data/db

WORKDIR /app

# Yayınlanan dosyaları kopyala
COPY --from=build /app/publish .

# Startup script'i kopyala
COPY start.sh /app/start.sh
RUN chmod +x /app/start.sh

# Port'u expose et
EXPOSE 80
EXPOSE 443
EXPOSE 27017

# Startup script'i çalıştır
ENTRYPOINT ["/app/start.sh"]