# Lab results

Reads the pipe-separated lab results file (`data/Lab_result.txt`), serves the rows through
a .NET Web API, and shows them in a React page with a row count and a PatientId filter.

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 20.19+ (npm included)

## Run locally

Start the backend and the frontend in two separate terminals.

**1. Backend** (http://localhost:5056)

```sh
cd backend/LabResults.Api
dotnet run
```

Check that it works: http://localhost:5056/api/lab-results

**2. Frontend** (http://localhost:5173)

```sh
cd frontend
npm install
npm run dev
```

Open http://localhost:5173. The Vite dev server forwards `/api/*` requests to the backend.

> **Windows PowerShell:** if `npm` fails with "running scripts is disabled on this system",
> use `npm.cmd install` / `npm.cmd run dev`, or run
> `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` once.

## Project structure

```
backend/LabResults.Api/
  Program.cs              starts the API, defines GET /api/lab-results
  LabResultParser.cs      reads and splits the | separated file
  Models/LabResult.cs     one row of the file
data/Lab_result.txt       input data (path set in appsettings.json)
frontend/src/App.tsx      the page: fetches data, shows count, filter and table
```

## API

| Method | Path               | Description              |
| ------ | ------------------ | ------------------------ |
| GET    | `/api/lab-results` | All parsed lab results   |

## Design notes

<!-- TODO: assumptions and trade-offs, e.g. how malformed rows are handled, why Result is a string, etc. -->
