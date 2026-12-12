FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Crawler/Crawler.csproj src/Crawler/
COPY tests/Crawler.Tests/Crawler.Tests.csproj tests/Crawler.Tests/
RUN dotnet restore tests/Crawler.Tests/Crawler.Tests.csproj
COPY . .
RUN dotnet test tests/Crawler.Tests/Crawler.Tests.csproj --no-restore \
 && dotnet publish src/Crawler/Crawler.csproj -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/runtime:10.0
# Npgsql пытается загрузить GSSAPI (Kerberos) при подключении; без библиотеки пишет предупреждение.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "crawler.dll"]
