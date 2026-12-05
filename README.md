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

## Running on a server (Raspberry Pi)

Needs Docker and a `.env` in the repo root with `GEOAPIFY_API_KEY`, `OPENROUTESERVICE_API_KEY`, `LLM_API_KEY`, `VITE_CARTO_KEY` and `DB_PASSWORD`.

```
./deploy.sh
```

Pulls the latest `main`, builds one image (React app + API) and starts it with PostgreSQL on http://localhost:8080. Run it again to update; logins and data are kept.
Logs: `docker compose -f docker-compose.prod.yml logs -f api`

Pi setup, maintenance commands and backups: see [SERVER.md](SERVER.md).
