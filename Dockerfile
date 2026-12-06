# Imagen de la aplicación MVC (se usa en Render; ver render.yaml)
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet restore InventarioMVC.Presentation/InventarioMVC.Presentation.csproj
RUN dotnet publish InventarioMVC.Presentation/InventarioMVC.Presentation.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS final
# Usuario sin privilegios incluido en las imágenes de .NET
USER app
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "InventarioMVC.Presentation.dll"]
