FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src
COPY ./src ./src
RUN dotnet restore ./src/CreditoService.Worker/CreditoService.Worker.csproj
RUN dotnet build ./src/CreditoService.Worker/CreditoService.Worker.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish ./src/CreditoService.Worker/CreditoService.Worker.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CreditoService.Worker.dll"]


