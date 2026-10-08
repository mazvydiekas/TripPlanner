# TripPlanner

- `backend/TripPlanner.Api` — ASP.NET Core (.NET 10) API
- `frontend` — React + Vite
- `docker-compose.yml` — PostgreSQL 17 and the API

## Running

Database and API (http://localhost:8080, Swagger at http://localhost:8080/swagger):

```
docker compose up --build
```

Frontend (http://localhost:5173):

```
cd frontend
npm install
npm run dev
```

The API can also run locally with `dotnet run` in `backend/TripPlanner.Api` (http://localhost:5184/swagger).
