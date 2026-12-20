FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dev
WORKDIR /app
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 NUGET_PACKAGES=/nuget
RUN mkdir -p /nuget && chmod 1777 /nuget
EXPOSE 8080

FROM dev AS build
COPY . .
RUN dotnet publish src/Api -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS prod
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Api.dll"]