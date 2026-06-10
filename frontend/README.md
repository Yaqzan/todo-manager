# Frontend — Task Manager UI

React 19 + TypeScript + Vite, with TanStack Query for server state. See the [root README](../README.md) for architecture and trade-off notes.

## Run

```bash
npm install
npm run dev      # http://localhost:5173 — proxies /api to http://localhost:5050
```

Start the backend first (`cd ../backend && dotnet run --project TodoApi`).

## Scripts

| Script | What it does |
|---|---|
| `npm run dev` | Dev server with API proxy |
| `npm run build` | Type-check (`tsc --noEmit`) + production build |
| `npm test` | Vitest + Testing Library, jsdom environment |
| `npm run preview` | Serve the production build locally |

## Production builds

Dev relies on the Vite proxy, so API calls are relative. For a deployed build, set the API origin at build time:

```bash
VITE_API_BASE_URL=https://api.example.com npm run build
```
