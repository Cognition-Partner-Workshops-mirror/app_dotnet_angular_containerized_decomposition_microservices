FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5006

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Services/Buyer/Buyer.API/Buyer.API.csproj", "Services/Buyer/Buyer.API/"]
COPY ["Services/Buyer/Buyer.Domain/Buyer.Domain.csproj", "Services/Buyer/Buyer.Domain/"]
COPY ["Services/Buyer/Buyer.Infrastructure/Buyer.Infrastructure.csproj", "Services/Buyer/Buyer.Infrastructure/"]
COPY ["Shared/Shared.Contracts/Shared.Contracts.csproj", "Shared/Shared.Contracts/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]
RUN dotnet restore "Services/Buyer/Buyer.API/Buyer.API.csproj"
COPY . .
WORKDIR "/src/Services/Buyer/Buyer.API"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:5006
ENTRYPOINT ["dotnet", "Buyer.API.dll"]
