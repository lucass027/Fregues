FROM node:22-alpine AS frontend
WORKDIR /app/src/frontend
COPY src/frontend/package.json src/frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /app
COPY Directory.Build.props global.json ./
COPY data/seed/ data/seed/
COPY src/backend/ src/backend/
RUN dotnet publish src/backend/Fregues.Api/Fregues.Api.csproj -c Release -o /publicar

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /publicar ./
COPY --from=frontend /app/src/frontend/dist ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Fregues.Api.dll"]
