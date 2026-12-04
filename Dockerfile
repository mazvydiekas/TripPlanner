# Stage 1: build the React app → /frontend/dist
FROM node:22-slim AS frontend
WORKDIR /frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ .
# Vite bakes VITE_ variables into the JS at build time, so the key must be here, not at runtime
ARG VITE_CARTO_KEY
ENV VITE_CARTO_KEY=$VITE_CARTO_KEY
RUN npm run build

# Stage 2: build the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/TripPlanner.Api/*.csproj .
RUN dotnet restore
COPY backend/TripPlanner.Api/ .
RUN dotnet publish -c Release -o /app

# Stage 3: what actually runs – the API with the React app in wwwroot
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app .
COPY --from=frontend /frontend/dist ./wwwroot
EXPOSE 8080
ENTRYPOINT ["dotnet", "TripPlanner.Api.dll"]