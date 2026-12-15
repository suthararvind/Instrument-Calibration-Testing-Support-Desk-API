FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["HelpDeskApi.csproj", "./"]
RUN dotnet restore "HelpDeskApi.csproj"

COPY . .
RUN dotnet publish "HelpDeskApi.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "HelpDeskApi.dll"]