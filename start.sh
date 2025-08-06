#!/bin/bash

# Environment variables'ı logla (debug için)
echo "Starting with environment: $ASPNETCORE_ENVIRONMENT"

# MongoDB'yi authentication olmadan başlat (development için)
echo "Starting MongoDB without authentication..."
mongod --fork --logpath /var/log/mongod.log --dbpath /data/db --bind_ip_all --noauth

# MongoDB'nin başlamasını bekle
echo "Waiting for MongoDB to start..."
until mongosh --eval "print(\"MongoDB is ready\")" > /dev/null 2>&1; do
    sleep 1
done

echo "MongoDB started successfully without authentication"

# .NET uygulamasını başlat
echo "Starting .NET application..."
exec dotnet SmsGateway.Api.dll