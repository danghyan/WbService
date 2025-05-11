# Этап сборки
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Копируем всё
COPY . .

# Публикуем проект (правильный путь)
RUN dotnet publish src/WbService/WbService.csproj -c Release -o /app/publish

# Финальный образ
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# Копируем собранное приложение
COPY --from=build /app/publish .

# Прокси-порт для Timeweb
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Запуск
ENTRYPOINT ["dotnet", "WbService.dll"]
