# Docker-образ вебзастосунку «Менеджер проєктів» (ЛР1–ЛР4: ASP.NET Core MVC, Identity, SignalR, SQLite)
# для розгортання на Render (або будь-якому хостингу контейнерів).
#   docker build -t projectmanager-web .
#   docker run -p 8080:8080 projectmanager-web

# ---------- збирання ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Спочатку лише файл проєкту: відновлення пакетів кешується, поки не змінюються залежності.
COPY src/ProjectManager.Web/ProjectManager.Web.csproj src/ProjectManager.Web/
RUN dotnet restore src/ProjectManager.Web/ProjectManager.Web.csproj

COPY src/ProjectManager.Web/ src/ProjectManager.Web/
RUN dotnet publish src/ProjectManager.Web/ProjectManager.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# SQLite-база та вкладення чату зберігаються в /app/App_Data — каталог має бути доступний для запису
# користувачу app, від імені якого працює застосунок (не root).
RUN mkdir -p /app/App_Data && chown -R $APP_UID /app/App_Data
USER $APP_UID

# Render (як і більшість хостингів) приймає HTTPS на своєму проксі й передає запит по HTTP
# із заголовками X-Forwarded-For / X-Forwarded-Proto — застосунок має їм довіряти.
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

# Render передає порт у змінній PORT (типово 10000); локально — 8080.
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet ProjectManager.Web.dll"]
