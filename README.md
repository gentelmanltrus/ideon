# Ideon

Ideon is a web platform for sharing and discussing app, game, art, and product ideas. Users can publish ideas, explore categories, rate ideas, leave feedback, maintain a profile, and request or manage collaboration.

## Demo

[Watch the Ideon project demo on YouTube](https://www.youtube.com/watch?v=iWc6lpXTQhk)

## Team

- **Team name:** Idea Architects
- **Team leader:** Aleksandr Samonov (@gentelmanltrus)
- **Team members:**
  - Mišelė Ralf (@misele-ra)
  - Arijus Rasymas (@oArijus)
  - Paulius Radžišauskas (@PauliusRd)

## Features

- User registration and login with JWT authentication
- Idea creation, editing, deletion, browsing, filtering, searching, and pagination
- Category selection and category-based discovery
- Three-part idea ratings: originality, feasibility, and usefulness
- Comments and discussion on ideas
- Collaboration requests with pending, accepted, and rejected states
- Incoming and outgoing collaboration request management
- Collaboration request messages
- Public user profiles and profile editing
- Loading, empty, error, and validation states in the UI
- PostgreSQL migrations applied automatically at API startup
- API health check and OpenTelemetry metrics exported for Prometheus

## Technology Stack

### Frontend

- React 19
- React Router
- Vite
- JavaScript
- Vitest and React Testing Library
- ESLint

### Backend

- C#
- ASP.NET Core 10 Web API
- Entity Framework Core
- JWT Bearer authentication
- OpenAPI
- OpenTelemetry
- xUnit

### Database and Monitoring

- PostgreSQL
- EF Core migrations
- Prometheus
- Grafana
- Docker Compose

## Project Structure

```text
ideon/
├── backend/
│   ├── Ideon.API/
│   │   ├── Controllers/
│   │   ├── DTOs/
│   │   ├── Data/
│   │   ├── Interfaces/
│   │   ├── Middleware/
│   │   ├── Migrations/
│   │   ├── Models/
│   │   └── Monitoring/
│   └── Ideon.Tests/
│       ├── Integration/
│       └── Unit/
├── frontend/
│   └── ideon-ui/
├── monitoring/
│   ├── grafana/
│   └── prometheus/
├── docs/
│   ├── database.md
│   ├── roadmap.md
│   └── testing-roadmap.md
├── docker-compose.yml
└── README.md
```

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) and npm
- [PostgreSQL](https://www.postgresql.org/download/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) for Prometheus and Grafana

Create a PostgreSQL database for Ideon, then configure the API connection string and JWT settings.

### Configure the Backend

From the repository root, navigate to the API project and add local user secrets:

```powershell
cd backend/Ideon.API

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ideon;Username=YOUR_USER;Password=YOUR_PASSWORD"
dotnet user-secrets set "Jwt:Key" "replace-with-a-long-random-secret-key"
dotnet user-secrets set "Jwt:Issuer" "Ideon.API"
dotnet user-secrets set "Jwt:Audience" "Ideon.UI"
```

The JWT key should be long and random. Do not commit database passwords or signing keys to `appsettings.json`.

### Run the Backend

From the API project directory:

```powershell
dotnet restore
dotnet run
```

The API uses `http://localhost:5104` in the default HTTP launch profile.

Useful endpoints:

- Health: `http://localhost:5104/health`
- Prometheus metrics: `http://localhost:5104/metrics`
- OpenAPI document: `http://localhost:5104/openapi/v1.json`

The API applies pending EF Core migrations automatically when it starts.

### Run the Frontend

From the repository root:

```powershell
cd frontend/ideon-ui
npm install
npm run dev
```

The frontend is available at `http://localhost:5173`.

The frontend currently expects the API at `http://localhost:5104/api` and allows browser requests from `http://localhost:5173`.

## Tests

### Backend Tests

Run all backend unit and integration tests:

```powershell
dotnet test backend/Ideon.Tests/Ideon.Tests.csproj
```

The backend test project includes controller and service unit tests plus API integration tests.

### Frontend Tests

```powershell
cd frontend/ideon-ui
npm run test:run
```

Generate frontend coverage:

```powershell
npm run test:coverage
```

Lint and build the frontend:

```powershell
npm run lint
npm run build
```

## Monitoring

Prometheus and Grafana can be started from the repository root:

```powershell
docker compose up -d
```

- Prometheus: `http://localhost:9090`
- Grafana: `http://localhost:3000`

Grafana is provisioned with Prometheus as its default data source. The default development credentials are:

- Username: `admin`
- Password: `admin`

Prometheus scrapes the API metrics endpoint on `host.docker.internal:5104`. Start the API before or while Prometheus is running.

## Development Workflow

The project uses feature branches and Pull Requests:

```text
feature branch -> commit -> push -> Pull Request -> review -> merge
```

Direct pushes to `main` should be avoided.

## API Overview

| Area | Main operations |
|---|---|
| Authentication | Register, login, and retrieve the current user |
| Users | Get public profile and update the signed-in user's profile |
| Categories | List categories and retrieve a category |
| Ideas | Create, read, update, delete, search, filter, sort, and paginate |
| Ratings | Create or update a user's rating for an idea |
| Comments | List and create comments |
| Collaboration requests | Submit, list, process, and message about requests |

## Documentation

- [Database design](docs/database.md)
- [Project roadmap](docs/roadmap.md)
- [Testing roadmap](docs/testing-roadmap.md)

## Current Status

Ideon is an active alpha-stage project. Core backend services and API endpoints, PostgreSQL persistence, JWT authentication, and React UI flows are implemented. The project is now in integration and hardening: expanding automated coverage, refining UI behavior, and preparing deployment configuration.
