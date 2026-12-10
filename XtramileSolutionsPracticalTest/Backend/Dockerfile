FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 8080
USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json ./
COPY XtrailePraticalTest/XtrailePraticalTest.Api/XtrailePraticalTest.Api.csproj XtrailePraticalTest/XtrailePraticalTest.Api/
COPY XtrailePraticalTest/XtrailePraticalTest.Application/XtrailePraticalTest.Application.csproj XtrailePraticalTest/XtrailePraticalTest.Application/
COPY XtrailePraticalTest/XtrailePraticalTest.Domain/XtrailePraticalTest.Domain.csproj XtrailePraticalTest/XtrailePraticalTest.Domain/
COPY XtrailePraticalTest/XtrailePraticalTest.Infrastructure/XtrailePraticalTest.Infrastructure.csproj XtrailePraticalTest/XtrailePraticalTest.Infrastructure/
RUN dotnet restore XtrailePraticalTest/XtrailePraticalTest.Api/XtrailePraticalTest.Api.csproj
COPY XtrailePraticalTest/ XtrailePraticalTest/
RUN dotnet publish XtrailePraticalTest/XtrailePraticalTest.Api/XtrailePraticalTest.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "XtrailePraticalTest.Api.dll"]
