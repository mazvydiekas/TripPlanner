# Presentation study plan

Goal: understand the purpose of every file and the important functions, backend first, then frontend.

**Method for each session:** Claude explains → you read the files yourself → you explain it back in your own words (or get quizzed) → write a few notes.

**Big picture to keep in mind:**
```
React ──► Controller ──► Service ──► Repository ──► Database
                            │
                            ▼
                        TripAgent (LLM) ──► Tools ──► External services ──► External APIs
```

## Backend

- [x] **Session 1 – How the app starts and is wired together**
  `Program.cs`, `appsettings*.json`, `Options/ExternalApisOptions.cs`, `Options/LlmOptions.cs`, `docker-compose.yml`, `Dockerfile`
  🎯 Explain what happens when the API starts and where the keys come from.

- [x] **Session 2 – Data layer**
  `Models/` (User → Trip → Day → Stop, enums, `TripPreferences`), `Data/Configurations/*`, `ApplicationDbContext.cs`, migrations, `Repositories/`
  🎯 Draw the database diagram from memory.

- [x] **Session 3 – Request pipeline: controllers, services, DTOs, auth, errors**
  `AuthController`, `AuthService` (cookie login), `UsersController`, `UserService`, `UserValidator`, `TripsController`, `TripService` (CRUD part), `DTOs/` + `TripMappings.cs`, `Exceptions/`
  🎯 Trace `GET /api/trips/{id}` from HTTP request to database and back.

- [ ] **Session 4 – External services**
  `GeocodingService`, `PlacesService`, `PlaceDetailsService` (Wikipedia), `WeatherService`, `RoutingService`, `CurrencyService`; shared: `ExternalApiErrorHandler`, `IMemoryCache`, invariant culture, "don't store API data" rule
  🎯 Explain one service fully and what they all have in common.
  ⏸️ **Come back to:** explained, quiz not done yet.

- [ ] **Session 5 – The AI agent (most important)**
  `TripAgent.cs`, `AgentPrompts.cs`, `TripPlannerTools.cs` (incl. `find_place`), `ProgressAIFunction` + `AgentProgressMessages`, `AgentPlan` + `AgentPlanConverter` (+ its test), `TripService` generate/replan
  🎯 Trace `POST /trips/generate` end to end.

  ⏸️ **Come back to:** explained (part 1: `TripAgent` loops/flow, part 2: prompt, `Validate`, replan, test). Quiz part 1 Q7–10 and all part 2 questions still open.

## Frontend

- [ ] **Session 6 – Setup, routing, auth, API calls**
  `main.jsx`, `App.jsx`, `AuthContext.jsx` (`useAuth`), `RouteGuards.jsx`, `api.js`, `AuthPage`, `AppLayout`, `BackgroundLayout`
  ✅ 6.1 Startup · ✅ 6.2 Routing · ✅ 6.3 Auth · ✅ 6.4 Layouts (all quizzed)
  ⏸️ **Come back to 6.5:** 6.5a `request()` / `errorMessage()` (explained, quiz open) · 6.5b `streamRequest()` (AI progress stream) · 6.5c `AuthPage` (login form)

- [ ] **Session 7 – Pages**
  `LandingPage` → `AuthPage` → `HomePage` (+ `ProgressSteps`) → `NewTripPage` (+ `CitySearch`) → `TripsPage` → `TripPage`
  ✅ 7.1 LandingPage + TripsPage (load-data pattern) · ✅ 7.2 HomePage + ProgressSteps (both quizzed)
  🔁 Revise: `useEffect` cleanup (`ignore`), `setSteps(old => [...old, message])` vs `[...steps, message]`, `type="button"` inside a form
  ⏭️ Next: 7.3 NewTripPage + CitySearch · 7.4 TripPage

- [ ] **Session 8 – Trip page components**
  `DayTimeline`, `PlaceInfo`, `TripMap`, `TripTitle`, `ReplanBox`, `dayColors.js`, `formatDates.js`; React patterns: `useState`, `useEffect` + fetch, loading/error states, CSS modules

## Wrap-up

- [ ] **Session 9 – Everything together**
  End-to-end walkthrough (click → API → agent → tools → DB → screen), demo script, likely audience questions + answers

---

## My notes

### Session 1

### Session 2

### Session 3

### Session 4

### Session 5

### Session 6

### Session 7
- Presentation hosting (temporary): frontend runs on localhost, Vite proxy points to the Pi's backend:
  `API_TARGET=https://tripplanner.tail3e2db2.ts.net npm run dev` (needs `changeOrigin: true` in `vite.config.js`).
  Backend keys stay in the Pi's `.env`; only `VITE_CARTO_KEY` (map tiles) is read from the local `.env`. Account and trips come from the Pi's database.

### Session 8

### Session 9
