# TripPlanner

An AI trip planner. Describe a trip in plain words, like *"3 days in Porto, museums and good food, walking"*, and an LLM agent builds a day-by-day itinerary out of real places, routes and weather. You can then see it on a map, read about each stop, rename the trip or ask the agent to replan it.

![Landing page](docs/screenshots/LandingPage.png)

## About the project

- **Backend:** a personal project to learn more about .NET and about using LLMs in code: tool calling, agent loops, structured output and validation.
- **Frontend:** built for the Erasmus course **Advanced Client-Side Technologies** at the **University of Aveiro**.

## Features

- Account registration and login (cookie auth)
- Generate a trip from a free-text prompt, with live progress while the agent works
- Create a trip manually with city search
- Trip view: day-by-day timeline, map with routes between stops, Wikipedia info for each place
- Replan an existing trip with a follow-up instruction (e.g. *"make day 2 more relaxed"*)
- Rename and delete trips

| Plan a trip | Trip view |
|---|---|
| ![Main page](docs/screenshots/MainPage.png) | ![Trip page](docs/screenshots/TripPage.png) |

## How the agent works

The API gives the LLM a set of tools that call real external services:

| Tool | Service |
|---|---|
| Geocode a city | Geoapify |
| Search places by category / check that a place exists | Geoapify |
| Route between stops | OpenRouteService |
| Weather forecast | Open-Meteo |
| Place details | Wikipedia |
| Currency conversion | Frankfurter |

The agent calls tools until it has enough information, then returns a structured plan. The backend validates it (consecutive dates, valid coordinates, stops that don't overlap in time). If the plan has problems, the agent gets one chance to fix them before the trip is saved. Progress is streamed to the frontend, so the user can follow each step.

![Agent loop](docs/AgentLoop.png)

## Tech stack

- **Backend:** ASP.NET Core (.NET 10), Entity Framework Core, PostgreSQL, Microsoft.Extensions.AI (Anthropic Claude by default), xUnit
- **Frontend:** React, Vite, React Router, Leaflet
- **Deployment:** Docker Compose, self-hosted on a Raspberry Pi

## Project structure

```
backend/
  TripPlanner.Api/      ASP.NET Core API: controllers, services, agent, EF Core
  TripPlanner.Tests/    unit tests
frontend/               React app: pages, components, styles, utils
docs/                   screenshots and diagrams used in this README
Dockerfile              builds the React app and the API into one image
docker-compose.yml      local development: PostgreSQL + API
docker-compose.prod.yml production setup used on the server
```

## Running locally

You need [Docker](https://www.docker.com/) and [Node.js](https://nodejs.org/), plus API keys for Geoapify, OpenRouteService, an LLM provider and CARTO map tiles.

1. Create your `.env` file and fill in the keys:

   ```
   cp .env.example .env
   ```

2. Start the database and the API (http://localhost:8080, Swagger at `/swagger`):

   ```
   docker compose up --build
   ```

3. Start the frontend (http://localhost:5173):

   ```
   cd frontend
   npm install
   npm run dev
   ```

The API can also run without Docker: start only the database with `docker compose up -d db`, then run `dotnet run` in `backend/TripPlanner.Api` (Swagger at http://localhost:5184/swagger).

Run the tests from the repo root:

```
dotnet test
```

## Deployment

The live demo runs on a Raspberry Pi with Docker Compose and is exposed through Tailscale Funnel. To update the server, run:

```
./deploy.sh
```

It pulls the latest `main`, builds one image (React app + API) and restarts it together with PostgreSQL. Data is kept between updates.
