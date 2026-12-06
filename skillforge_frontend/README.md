# SkillForge Frontend

A responsive React 18 + Vite application for the SkillForge Code First API. The interface supports Student, Teacher and Admin roles, a forest-green design system, persistent light/dark themes, accessible interactions and friendly API error messages.

## Requirements

- Node.js 20 LTS or later (Node 22 recommended)
- npm 10 or later
- SkillForge API running locally (default `http://localhost:5000`)

## Setup

```powershell
cd .\skillforge_frontend
Copy-Item .env.development.example .env.development
npm ci
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` to the target configured in `VITE_API_PROXY_TARGET`.

## Environment configuration

- `VITE_API_PROXY_TARGET`: development-only ASP.NET API origin, default `http://localhost:5000`.
- `VITE_API_BASE_URL`: API base path. Keep `/api` for the Vite proxy or same-origin reverse proxy. For a separately hosted API, set the absolute URL ending in `/api` and allow the frontend origin in API CORS configuration.
- `VITE_DEV_PORT`: optional Vite port, default `5173`.

Vite environment variables are public build-time values. Never place passwords, signing keys, SQL connection strings or other secrets in `VITE_` variables.

For production, copy `.env.production.example` to `.env.production`, set the API base URL, then run `npm run build`. Serve `dist/` over HTTPS and configure the web server/reverse proxy to route `/api` to the ASP.NET API. Configure the backend `Cors:AllowedOrigins` with the exact deployed frontend origin if the API is hosted separately.

## Tests and build

```powershell
npm test
npm run build
```

Jest + React Testing Library tests cover API contracts, auth session behaviour, friendly error mapping, formatting helpers, role-aware course card actions, accessible feedback states and confirmation dialogs. Tests do not require the live API or SQL Server.

## Features

- Login and Student/Teacher registration forms mapped to the current backend DTO.
- Teacher registration includes the required department, qualification, specialization and experience fields; teacher access remains pending until Admin approval.
- Student registration supports optional academic profile fields.
- JWT session restoration via `/api/auth/me`; logout and 401 session expiry handling.
- Role-aware route protection and navigation.
- Student course catalogue (published courses only, enforced by API), search, category filtering and pagination.
- Teacher course create, read, update, publish/draft and delete flows.
- Admin pending teacher queue with approve/reject confirmation and optional review notes.
- Profile view. Editing profile data is intentionally not offered because the current backend exposes no profile-update endpoint.
- Responsive layout, reduced-motion support, keyboard focus styling, accessible labels and light/dark mode.

## Security notes

The API currently issues bearer JWTs and does not expose an HttpOnly cookie or refresh-token endpoint. The frontend keeps the access token in `sessionStorage` so it is scoped to the browser tab/session and is not persisted as a long-lived local-storage credential. This does not eliminate XSS risk; deploy a strong Content Security Policy, avoid injecting untrusted HTML, keep dependencies updated and consider an HttpOnly Secure SameSite cookie/BFF design if the backend contract is extended. Do not store production secrets in the frontend.
