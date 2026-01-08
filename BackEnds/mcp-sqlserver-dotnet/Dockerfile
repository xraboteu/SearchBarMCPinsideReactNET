FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Mcp.SqlServer.csproj", "./"]
RUN dotnet restore "Mcp.SqlServer.csproj"
COPY . .
RUN dotnet build "Mcp.SqlServer.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Mcp.SqlServer.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 4000
ENTRYPOINT ["dotnet", "Mcp.SqlServer.dll"]
