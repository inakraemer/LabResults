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
cd backend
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
backend/
  Program.cs              starts the API, defines GET /api/lab-results
  LabResultParser.cs      reads and splits the | separated file
  LabResult.cs            one row of the file
  appsettings.json        port (5056) and path to the data file
data/
  Lab_result.txt          input data
frontend/
  vite.config.ts          forwards /api/* to the backend
  src/App.tsx             the page: fetches data, shows count, filter and table
  src/App.css             styles
```

Architecture diagrams (C4 model): [docs/architecture.md](docs/architecture.md)

## API

| Method | Path               | Description              |
| ------ | ------------------ | ------------------------ |
| GET    | `/api/lab-results` | All parsed lab results   |

## Design notes

- **All fields are kept as strings.** The file contains values that aren't numbers or dates, such as
  `Pending` (result) and `<10` (reference range). The task is only to display them, so nothing is converted.
- **Parsing:** the header line is skipped, and so are lines without exactly 16 fields, so a broken line
  can't crash the API. The file is small, so it's read again on every request.
- **Filtering happens in the frontend.** The whole data set is small, and the dropdown is built from
  the patient IDs found in the data.
- **The table shows 6 of the 16 columns** (patient, test, result with unit, reference range and
  collection time). Internal codes such as clinic number and barcode are left out to keep it readable.
- **No CORS setup is needed.** In development, Vite forwards `/api/*` requests to the backend, so the
  browser only talks to one address.
