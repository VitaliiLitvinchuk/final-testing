FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Hospital.Api/Hospital.Api.csproj", "Hospital.Api/"]
COPY ["Hospital.Data/Hospital.Data.csproj", "Hospital.Data/"]
RUN dotnet restore "Hospital.Api/Hospital.Api.csproj"
COPY . .
WORKDIR "/src/Hospital.Api"
RUN dotnet build "Hospital.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Hospital.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Hospital.Api.dll"]
