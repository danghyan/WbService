# Этап сборки
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Копируем всё
COPY . .

# Публикуем проект
RUN dotnet publish FwbService/FwbService.csproj -c Release -o /app/publish

# Финальный образ
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# Прокси-порт для Timeweb
EXPOSE 8080

# Запуск
ENTRYPOINT ["dotnet", "FwbService.dll"]
