# TripPlanner – Development Plan

How the remaining parts connect, in the order to build them. Each layer works and is tested before the next one uses it.

## Architecture

```
React ──► Controllers ──► TripService ──► TripRepository ──► Database
               │               ▲
               │               │ saves the finished plan
               ▼               │
         AgentService ─────────┘
               │ chooses tools
               ▼
         Tools (thin wrappers)
               │
               ▼
    External services: Geocoding, Places, Weather, Routes, Currency, Wikipedia
               │
               ▼
         External APIs
```

- **Database tables:** User → Trip → Day → Stop. Days and stops are managed only through `TripsController`.
- **External API data is not stored.** It is fetched when needed. Only what ends up in a trip is kept (a chosen place becomes a `Stop`, a forecast becomes `Day.WeatherSummary`). These services need DTOs, not entities.

---

## ✅ Done

- [x] Authentication (register, login, JWT)
- [x] User data management (`UsersController`)
- [x] Models: `Trip`, `Day`, `Stop`, `TripPreferences`, `BudgetLevel`, `StopCategory`
- [x] EF configurations + migration
- [x] Trip DTOs and mappings
- [x] `TripRepository`, `TripService`, `TripsController` (list, get, create, update, delete)

---

## Phase A – External services (backend)

Each service: interface + implementation + small result DTOs + an endpoint testable in Swagger.

### A1. Shared setup (once)
> Pattern for every new service: `Services/External/<Name>Service.cs` + interface in `Services/Interfaces`, `AddHttpClient<...>` with base URL from `ExternalApisOptions` + `.AddHttpMessageHandler<ExternalApiErrorHandler>()`, cache via `IMemoryCache.GetOrCreateAsync` with key `<service>:<normalized input>`. Note: in Docker the API needs `ExternalApis__Geoapify__ApiKey` and `ExternalApis__OpenRouteService__ApiKey` as env vars (user-secrets are not visible there).
> Other conventions: format coordinates/dates in URLs and cache keys with `string.Create(CultureInfo.InvariantCulture, ...)` (a European locale would write `41,14`); validate query input in the controller with `BadRequestException`; enums show as names in Swagger thanks to `ConfigureHttpJsonOptions` + `JsonStringEnumConverter` in `Program.cs`.
- [x] Get API keys: Geoapify, OpenRouteService
- [x] Both keys checked by `ValidateOnStart` in `Program.cs`; ORS key also in `.env` / docker-compose
- [x] Store keys with `dotnet user-secrets` (never in `appsettings.json` in git)
- [x] Options class for API settings (base URLs, keys)
- [x] Typed `HttpClient` registration per service
- [x] Common error handling (external API down / limit reached → clear error, not a crash)
- [x] In-memory caching (`IMemoryCache`) for repeated lookups

### A2. Geocoding – Geoapify
- [x] `IGeocodingService` → city name to coordinates, country, display name
- [x] `GET /api/places/geocode?text=Porto`
- [ ] Needed by: manual trip creation in React, places, weather, the agent's first step

### A3. Places search – Geoapify (or OpenTripMap)
- [x] `IPlacesService` → places near a point by category (Geoapify `v2/places`, unnamed places skipped, cached 24 h)
- [x] Map API categories to `StopCategory` (`GeoapifyCategories.ToGeoapify`)
- [x] `GET /api/places/search?lat=&lon=&category=&radius=`

### A4. Weather – Open-Meteo (no key)
- [x] `IWeatherService` → daily forecast for a date range
- [x] Handle dates beyond the ~2-week forecast range – Open-Meteo allows up to today + 15 days; other days return `HasForecast = false`, "No forecast yet" (cached 1 h)
- [x] `GET /api/weather?lat=&lon=&start=&end=` – max 30 days; tested in Swagger: this week / crossing the 15-day limit / December / bad input

### A5. Routes – OpenRouteService
- [x] `IRoutingService` → travel time, distance and path between stops (walking/cycling/driving); `PublicTransport` → 400; ORS key sent with `TryAddWithoutValidation` (bare key fails .NET's strict `Authorization` parsing)
- [x] `POST /api/routes` – body `{ mode, points }` (2–50 points); point not near a road (ORS 404) → 400

### A6. Currency and place details
- [x] `ICurrencyService` – Frankfurter (no key); `GET /api/currency/convert?amount=&from=&to=`, rate cached 12 h per pair, unsupported currency (404) → 400
- [x] `IPlaceDetailsService` – Wikipedia description + photo (no key); `GET /api/places/details?name=&lat=&lon=`, service returns `null` (endpoint 404) for no article / disambiguation / article > 2 km away; needs a `User-Agent` header (403 without), cached 7 days

---

## Phase B – The AI agent (backend)

### B1. LLM client
- [x] Use `Microsoft.Extensions.AI` / `IChatClient` so the provider can be switched – one OpenAI-compatible client (`Microsoft.Extensions.AI.OpenAI`), endpoint from `Llm:BaseUrl`; temporary `GET /api/llm/ping` to test
- [x] Free provider (Gemini or Groq) for development, Claude optional – using Gemini (`gemini-2.5-flash`); Groq returned 403 from the user's network and retired `llama-3.3-70b-versatile` (`openai/gpt-oss-120b` works there)
- [x] Provider and model chosen in config (`LlmOptions`, section `Llm`: Provider, BaseUrl, Model, ApiKey; validated on start). `Provider: Gemini` uses the native `Google.GenAI` client (Gemini 3 models need thought signatures for tool calls, which the OpenAI-compatible client drops); `OpenAICompatible` for Groq / Ollama / others. Free-tier Gemini quota is per model per day (2.5-flash: 20/day)

### B2. Tools
- [x] Thin wrappers over Phase A services (`Services/Agent/TripPlannerTools.cs`, loop via `UseFunctionInvocation`, max 10 rounds; `IncludeDetailedErrors` on for dev; all 6 done; `search_places` returns `PlaceSummary` (no placeId), `get_route` a summary without Path – React gets the line from `POST /api/routes`; Gemini via native `Google.GenAI` client): `geocode`, `search_places`, `get_weather`, `get_route`, `get_place_details`, `convert_currency`
- [x] Clear names and descriptions; the LLM reads these to decide what to call (tested via `GET /api/llm/tools`, temporary)

### B3. Agent loop
- [x] Prompt + tools → LLM → run requested tools → send results back → repeat (`UseFunctionInvocation`; wrapped in `ITripAgent` / `Services/Agent/TripAgent.cs`)
- [x] Cap at ~10 rounds; log every tool call and response (`TripAgent` logs one line per tool call with result size or error, plus time / rounds / tokens; noisy HTTP, Polly and M.E.AI logs set to Warning)
- [x] Keep tokens low: every round resends all earlier tool results (landmark question = 41k tokens) → prompt asks for independent tool calls in the same step; tool results trimmed (geocode without duplicate name/country, coordinates rounded to 5 decimals, place details = description ≤ 300 chars + image only). "One day in Porto, 2 museums + lunch + walking route": 17,144 → 13,205 tokens (−23%), 5 LLM rounds
- [x] Prompt rules: say when a place can't be found (model silently used a neighbour's coordinates); no facts from memory (it added metro times). `AgentPrompts.System()` is now a raw string literal with sections Scope / Tools and facts / Places that can't be found / Behaviour. Tested: "One day in Xyzzyville" → not found, 2 rounds, 3,009 tokens; "Half a day in Porto … by metro" → no invented metro data, 4 rounds, 9,094 tokens; "Weather in Vilnius this weekend" OK
- [x] Scope: only trip planning; off-topic requests get "I can only help with planning trips." and no tool calls (`Services/Agent/AgentPrompts.cs`, tested incl. a jailbreak attempt)
- [ ] Named landmarks: geocode finds cities, not POIs ("Livraria Lello" → Senegal; 27k tokens of searching). Check in B6; if it matters, add a `find_place` tool
- [x] Final answer must be JSON – `GetResponseAsync<AgentPlan>` (schema sent as response format, tool loop still runs). Own output DTOs in `DTOs/Agent/AgentPlan.cs` (`AgentPlan` / `AgentDay` / `AgentStop`, no Id/Order, `StartTime` as `"HH:mm"` string – the schema for `TimeOnly` is `format: time`, so Gemini wrote `"09:30:00Z"`, which `TimeOnly` can't parse). Porto test: 5 rounds, 15,104 tokens. Seen: stops in a zigzag order (lunch next to the first museum but visited last), route summary not in the output – check in B6
- [x] Validate the output; retry or fail clearly if it is malformed – `Services/Agent/AgentPlanConverter.cs`: `Validate` collects all problems (past/unordered dates, HH:mm times, overlapping stops, coordinates, lengths), `ToDays` maps to `DayDto` / `StopDto` (`Order` from list position, `Id` null). `TripAgent` uses `TryGetResult`; on bad JSON or validation errors it sends the problems back once (`MaxCorrections = 1`, earlier tool results stay in the conversation), then throws `AgentOutputException` → 502 "Invalid AI plan". Returns `AgentRunResult` (Message, Days, Conversation, Usage summed over attempts). Tested: Porto plan OK (15,122 tokens); "last Monday" → rejected on attempt 1 as expected
- [x] Retest (2026-11-18, after Gemini's 503s): "Write me a poem" → refusal, 0 tool calls, 1 round, 1,649 tokens (was 3,274 with a geocode call); "One day in Porto last Monday" → refuses past dates up front, 1 round, 1,667 tokens – so the correction path has been seen rejecting but not yet completing a fix; cover it in B6
- [x] Gemini `ApiException { StatusCode: 503 }` / `ClientResultException { Status: 503 }` ("high demand") → 503 "AI service is busy" in `GlobalExceptionHandler` (was 502 "AI service error")

### B4. Saving the plan
- [x] Step 10: trip-level fields in `AgentPlan` (title, city, city coordinates, localCurrency), validated only when there is a plan; days must be consecutive and ≤ 30 (`TripService.MaxTripDays`); `AgentPlanConverter.ToTrip` → `GeneratedTrip` (null when no plan); `AgentRunResult.Trip` replaces `Days`. Tested 2026-11-18: "Two days in Porto: museums, lunch and a viewpoint" → all trip fields filled, 2 consecutive days, no rejection, 6 rounds, 23,782 tokens. Seen: lunch late (14:00 / 15:15) and placed last on day 2 (back near Trindade → zigzag again); "Write me a poem" called `geocode` again (2 rounds, 3,492 tokens) – the prompt-only scope rule is flaky (passed on the previous run). For B6: consider a lunch-time rule / stop ordering rule, and a code-level guard for off-topic requests if it keeps happening
- [x] Step 11: `TripService.CreateFromPlanAsync(GeneratedTrip, originalPrompt, userId)` – saves the agent's plan (reuses `DayDto`/`StopDto.ToEntity`; StartDate/EndDate from first/last day; `OriginalPrompt` stored, truncated to `MaxPromptLength` = 2000 as a safety net; Preferences default for now)
- [x] Step 12: the backend saves after the loop; the LLM never writes to the database (`TripsController.Generate`: run `ITripAgent`, save when `result.Trip` is not null). Tested 2026-11-19: "Two days in Porto next weekend: museums, lunch and a viewpoint" → 201, trip saved with 2 days × 3 stops, lunch at 12:00 in the middle of the day; "hi" → 400 (MinLength 3) without an LLM call. Seen: `note` / `estimatedCost` / `imageUrl` null on every stop (no `get_place_details` call, no costs) – check in B6

### B5. Endpoints
- [x] `POST /api/trips/generate` without streaming – body `GenerateTripRequest { prompt }` (3–2000 chars), returns `GenerateTripResponse { message, trip }`: 201 + saved trip, or 200 + `trip: null` when the agent made no plan
- [x] Progress: every tool wrapped in `ProgressAIFunction` (`DelegatingAIFunction`), texts in `AgentProgressMessages`; `ITripAgent.RunAsync(prompt, onProgress, ct)`. `/api/llm/tools` returns the `progress` list
- [x] `POST /api/trips/generate/stream` – Server-Sent Events: `progress` { message } (many), then one `result` (`GenerateTripResponse`) or one `error` (`ProblemDetails`, via `GlobalExceptionHandler.ToProblemDetails` – status is already 200 once streaming starts). Validation 400 still a normal response. Test with `curl -N -b cookies.txt …`; React will read it with `fetch` (EventSource is GET-only). Tested 2026-11-19: Porto prompt → progress events one by one, then `result` with a saved trip; "Write me a poem" → `result` with `trip: null`; "hi" → 400, no stream. Branch `generate-streaming` → PR to main
- [ ] `POST /api/trips/{id}/replan` – same loop, with the existing trip as context (branch `replan-handling`). No server-side chat history: each call sends the current trip + the new request
  - [x] Step 16: `AgentPlanConverter.FromTrip(TripDto)` → `AgentPlan` (the trip is sent in the same JSON shape the agent answers with); `AgentPrompts.Replan(plan, request)` user message (serialized with `AIJsonUtilities.DefaultOptions`); system prompt section "Changing an existing plan" (return the whole plan, keep unchanged parts, tools only for new parts, off-topic → no plan = trip unchanged)
  - [x] Step 17: `TripAgent.RunCoreAsync(userMessage, logLabel, …)` shared by `RunAsync` and new `ITripAgent.ReplanAsync(TripDto, request, …)` (log shows `[replan trip N] <request>`, not the JSON). Tested 2026-11-24: generate still works (Porto, 4 rounds, 12,020 tokens)
  - [x] Step 18: `ITripRepository.RemoveDays`; `TripService.ReplaceFromPlanAsync(tripId, plan, userId)` (delete old days – stops go by cascade – insert the plan's days; keep OriginalPrompt / Preferences / CreatedAt); shared private `ApplyPlan(Trip, GeneratedTrip)` also used by `CreateFromPlanAsync`
  - [x] Step 19: `POST /api/trips/{id}/replan` (`ReplanTripRequest { prompt }`, reuses `GenerateTripResponse`, 200) – load the trip first (404 before any LLM call), `EnsureNotStarted` → 400 for trips with StartDate < today (Validate rejects past dates anyway), `agent.ReplanAsync`, save when `result.Trip` is not null (null = trip unchanged). Tested 2026-11-24: started trip → 400, id 999 → 404 (no LLM calls); real replan got Gemini 503 "AI service is busy" → retested on Claude (see Step 21)
  - [x] Step 20: `POST /api/trips/{id}/replan/stream` – `TripsController.StreamAsync` holds all SSE code; `GenerateAndSaveAsync` / `ReplanAndSaveAsync` shared by the normal and stream endpoints; `GetReplannableTripAsync` (404 / 400) runs before the stream starts
  - [x] Step 21: LLM provider `Anthropic` (official `Anthropic` NuGet 13.13.0, `AsIChatClient(model, defaultMaxOutputTokens: 8000)`), model `claude-haiku-5-5`; Gemini still selectable in config. Anthropic rate-limit / overloaded / 5xx → 503, other API errors → 502 in `GlobalExceptionHandler`. Tested 2026-11-24: trip 6 "Add a viewpoint in the afternoon" → one `search_places` call, museum 10:00 + lunch 12:30 kept unchanged (names, times, coordinates, weather), viewpoint added at 15:00 with a note, same trip id
  - [ ] Still to run on Claude: off-topic replan ("Write me a poem" → `trip: null`), one Porto generate (rounds / tokens vs Gemini's 12,020); then PR `replan-handling` → main

### B6. Test set (paused 2026-11-24 – continue after the frontend, branch `agent-test-set`)
> Decided: generate flow only; automatic C# checks (no LLM judge); xUnit project `backend/TripPlanner.Tests`. Normal unit tests run on every `dotnet test`; eval tests are tagged `[Trait("Category", "Eval")]` and run only with `dotnet test --filter Category=Eval`. Eval entry point: `GET /api/llm/tools` (real agent, saves nothing; keep it, dev only). Cost on Haiku ≈ $0.002 per prompt.
- [x] Step 22: test project (`net10.0` + `RollForward=Major` – this Mac has only the .NET 9 / 11 runtimes; EF Core Relational 10.0.12 pinned to avoid version-conflict warnings) + 5 unit tests for `AgentPlanConverter.Validate` (valid plan, past date, 3 bad times). File name typo: `AgentPlanCoverterTests.cs`
- [ ] Step 23: first eval test (one real prompt, `[Trait("Category", "Eval")]`)
- [ ] Step 24: the user writes 3–5 realistic, messy prompts + what a good result looks like; Claude adds ~12–15 (zigzag, late lunch, landmarks like "Livraria Lello", off-topic, past dates, unknown place, 30-day limit, non-English) → `prompts.json`, user reviews the list before any run
- [ ] Step 25: checks – plan / no plan as expected, city, day count, no tools for off-topic, lunch 11:30–14:30, zigzag (route length vs best order), notes / costs filled, tokens + rounds; summary line (passed / total, avg tokens)
- [ ] Step 26: baseline run on `claude-haiku-5-5`, then fix the worst problems one at a time and rerun

---

## Phase C – React frontend (can start now, in parallel)

Steps C1–C4 only need what already exists.

> **2026-11-24 notes (frontend start):** Already in `frontend/` (commit `ae17551`): Vite 8 + React 19, `api.js`, `AuthPage.jsx`, `HomePage.jsx` – review these first. Backend uses **cookie auth** (`HttpOnly`, `SameSite=Strict`), not JWT, and has no CORS → use a Vite dev proxy (`/api` → `http://localhost:8080`) so the browser sees one origin and sends the cookie; fetch with `credentials: "include"` is not needed through the proxy. Streaming endpoints (`/generate/stream`, `/replan/stream`) are POST → read them with `fetch` + a stream reader, not `EventSource`.
- [x] **C1.** Project setup, routing, API client (cookie session through the Vite proxy) – branch `frontend-setup`: `react-router` v8, `BrowserRouter` in `main.jsx`
- [x] **C2.** Register / login pages, logout, protected routes – `AuthContext` (`useAuth()`), `ProtectedRoute` / `GuestRoute` in `src/auth/RouteGuards.jsx`, `/login` + `/register` by URL, 404 page
- [x] **C2.5.** Design system + landing page – branch `frontend-design`: plain CSS (global `index.css` + CSS Modules per component); one dark-brown theme with variables (`--bg`, `--cream`, `--surface` 0.82 glass, `--field`, `--border`, `--error`); starry `body` background + `BackgroundLayout` (scrolling city-photo band, list in `data/cities.js`, still with `prefers-reduced-motion`); fonts Fraunces (headings) + Karla (body, replaced Inter), root size 112.5 %; `LandingPage` at `/` (inside `GuestRoute` → logged-in users go to `/trips`); `AppLayout` layout route (sticky header: logo, `NavLink` nav, greeting, logout) around all logged-in pages; reusable `.card`, `.btn`, `.btn-secondary`, `.page`
- [x] **C3.** Trips list + create trip form – branch `frontend-trips` (2026-11-27). `/home` (`HomePage`) = landing page after login: big "Plan your trip" prompt box (Enter sends, Shift+Enter new line, ≥ 3 chars, example prompts) – **not wired yet**, only `console.log` until C6; logo + "Plan a trip" nav link go here, `GuestRoute` redirects to `/home`. `/trips` (`TripsPage`, nav "My trips"): grid of trip cards (title, city, `Intl.DateTimeFormat.formatRange` dates, day count), "+ New trip" button, dashed empty state, error text. `/trips/new` (`NewTripPage`): city via `components/CitySearch` (debounced 300 ms `GET /api/places/geocode`, ignores late answers, `onSelect(null)` when retyped), optional title (default "Trip to {city}"), start ≥ today, end ≥ start, ≤ 30 days checked client-side; currency left out (backend default EUR) → `POST /api/trips` → back to `/trips`. Cosmetics: `.page` is now one full-screen glass panel under the header (`AppLayout` `.frame` flex column), city band paused (`animation-play-state`) while logged in
- [x] Delete a trip (`DELETE /api/trips/{id}`) – done in C4: two-step "Delete trip → Yes, delete / Cancel" button in the trip page header, then `navigate('/trips', { replace: true })`

- [x] **C4.** Trip view: Leaflet map with numbered markers + day-by-day timeline – branch `frontend-trip-view` (2026-12-01). `/trips/:id` (`TripPage`); trip cards link there and `NewTripPage` goes there after create. `components/TripMap`: `leaflet` + `react-leaflet` v5, OSM tiles, numbered `divIcon` markers (no default marker images → no Vite icon bug), colour per day from shared `dayColors.js`, dashed straight `Polyline` per day (real routes in C5), `bounds` fit to all stops (`maxZoom` 15), city centre when empty, `isolation: isolate` so the map scrolls under the sticky header. `components/DayTimeline`: day dot + date + weather, stops numbered like the map, time · duration, category pill, cost in `localCurrency`, note. Two columns from 960px. Header: city · `formatDates` range (shared `formatDates.js`) · day count. Gotcha: backend `Day.Order` is 1-based → show the list position, not `order + 1`

> **Next session starts here (2026-12-01, later):** PR `frontend-generate` (C6 + C7) → main (if not merged yet), then new branch `frontend-place-info` for **C4.5 + C4.6** from main. Order (user's decision, 2026-12-01): ~~C6~~ → ~~C7~~ (done together on `frontend-generate`) → C4.5 + C4.6 → C5. Goal: finish the frontend fast with simple, easy-to-follow code. C5 is last and simplified: no drag-and-drop library, just buttons (remove stop, move up / down, "move to day" select) → `PUT /api/trips/{id}`; drag-and-drop only if time is left.
- [ ] **C4.5.** Place info on the trip page (idea from the user, 2026-12-01): click a stop in the timeline → `GET /api/places/details?name=&lat=&lon=` (already built: Wikipedia → `PlaceDetailsDto` title, description, imageUrl, pageUrl; 404 when no article) → the stop card opens with photo, short description and "Read on Wikipedia" link; answers kept in state so a second click doesn't refetch. Small; next branch `frontend-place-info`
- [ ] **C4.6.** Rename a trip (user's request, 2026-12-01): edit the title on the trip page (click the title or a ✎ button → text field, Enter / Save, Esc / Cancel). No backend change needed: `PUT /api/trips/{id}` takes `UpdateTripRequest(Title, Days)` → send the new title with the trip's current `days` unchanged; replace the page's trip with the answer. Small; same branch as C4.5
- [ ] **C5.** Manual editing: drag stops between days, reorder, add, remove → `PUT /api/trips/{id}`; routes redraw
- [x] **C6.** Prompt page → `/generate` with live progress – branch `frontend-generate` (2026-12-01). `api.js` `streamRequest`: `fetch` POST + `TextDecoderStream` reader, splits on blank lines, keeps a half-received event in a buffer; JSON errors (400/404) before the stream, then `progress` / `result` / `error` events; exports `generateTrip`, `replanTrip`. `HomePage`: prompt → `generateTrip` → opens `/trips/{id}`; agent's reply shown when `trip` is null (off-topic prompt); error text; box and button disabled while working. `components/ProgressSteps`: done steps ✓, current one pulses (`prefers-reduced-motion` respected), `aria-live`. Tested by the user: steps arrive one by one through the Vite proxy
- [x] **C7.** Re-plan chat → `/replan` – same branch as C6 (user's choice). Simplified to one request at a time, not a chat history: `components/ReplanBox` ("Change this trip") on `TripPage` → `replanTrip` with `ProgressSteps`; agent's summary shown; trip replaced in place; `TripMap key={version}` so the map is rebuilt and refits after a replan; box hidden when `startDate` < today (backend returns 400 for started trips). Also fills empty trips made with the form

---

## Phase D – Polish and extras

- [ ] Costs shown in the user's preferred currency; budget summary per day / trip
- [ ] Seeder with a demo Porto trip
- [ ] Deployment (frontend: Vercel / Netlify; backend: Render / Azure)
- [ ] Optional features from the project doc: packing list, sharing, export, multi-city, favourites, voice input, dark mode

---

## Suggested order

1. **A1 → A2 → A3** (shared setup, geocoding, places)
2. **C1 → C4** in parallel (React basics using existing endpoints)
3. **A4 → A6** (remaining services)
4. **B1 → B6** (agent)
5. **C5 → C7** (editing, generation, re-planning in the UI)
6. **D** (polish)