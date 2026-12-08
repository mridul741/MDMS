FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Frontend/MDMS.Frontend/MDMS.Frontend.csproj Frontend/MDMS.Frontend/
RUN dotnet restore Frontend/MDMS.Frontend/MDMS.Frontend.csproj

COPY Frontend/MDMS.Frontend/ Frontend/MDMS.Frontend/
RUN dotnet publish Frontend/MDMS.Frontend/MDMS.Frontend.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MDMS.Frontend.dll"]
