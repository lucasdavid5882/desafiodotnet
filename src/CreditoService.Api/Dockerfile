FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src
COPY ./src ./src
COPY ./tests ./tests
RUN dotnet restore ./src/CreditoService.Api/CreditoService.Api.csproj
RUN dotnet build ./src/CreditoService.Api/CreditoService.Api.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish ./src/CreditoService.Api/CreditoService.Api.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CreditoService.Api.dll"]


