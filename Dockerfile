FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Portfolio/Portfolio.Web/Portfolio.Web.csproj Portfolio/Portfolio.Web/
RUN dotnet restore Portfolio/Portfolio.Web/Portfolio.Web.csproj
COPY Portfolio/ Portfolio/
RUN dotnet publish Portfolio/Portfolio.Web/Portfolio.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
# A new named volume takes its owner from this folder.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys
ENTRYPOINT ["dotnet", "Portfolio.Web.dll"]
