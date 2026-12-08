# Lab results

Imports the pipe-separated lab results file (`data/Lab_result.txt`) into a SQLite database, serves
the rows through a .NET Web API, and shows them in a React page with a row count and a PatientId
filter. Rows can also be created, edited and deleted.

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 20.19+ (npm included)

## Run locally

**Quick start with make** (usually already installed on Mac and Linux):

```sh
make run
```

This installs the frontend packages and starts both the backend and the frontend; open
http://localhost:5173. Ctrl+C stops both. `make help` lists the other commands (`test`, `reset-db`, ...).
On Windows, make can be installed with `winget install ezwinports.make` and run from Git Bash, or
use the steps below.

**Without make:** start the backend and the frontend in two separate terminals.

**1. Backend** (http://localhost:5056)

```sh
cd backend
dotnet run
```

On the first start this creates the database `backend/labresults.db` and imports the file into it.
Nothing needs to be installed for the database: SQLite is a single file.

Check that it works: http://localhost:5056/api/lab-results

To re-import the file (e.g. after changing it), stop the backend, delete `backend/labresults.db`
(or run `make reset-db`) and start it again.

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

## Run the tests

```sh
cd tests/LabResults.Api.Tests
dotnet test
```

The tests cover the parser (field mapping, header, broken lines, blank lines, the real data file), the
queries (filtering by patient, sorting, the patient ID list) and the validation of created and edited rows.

## Project structure

```
Makefile                  shortcuts: make run, make test, make reset-db
backend/
  Program.cs              starts the API, imports the file on startup, defines the endpoints
  LabResultParser.cs      splits the | separated lines; reports lines it can't parse
  LabResultQueries.cs     filter by patient, sorting, list of patient IDs (run as SQL in the database);
                          also the LabResultsSummary record returned by /summary
  LabResult.cs            one row of the file / of the database table (plus Id and IsImported)
  LabResultInput.cs       request body for creating and editing a row, with its validation
  LabResultsDb.cs         the database (EF Core DbContext)
  appsettings.json        port (5056), database connection string and path to the data file
data/
  Lab_result.txt          input data
frontend/
  vite.config.ts          forwards /api/* to the backend
  src/App.tsx             the page: count, patient dropdown, + Create button, sortable table with edit/delete icons
  src/LabResultDialog.tsx dialog with the form for creating or editing a lab result
  src/types.ts            the LabResult type (same fields as LabResult.cs)
  src/Icons.tsx           pen, trash, plus and close icons (inline SVG)
  src/main.tsx            starts React
  src/App.css             styles
tests/LabResults.Api.Tests/
  LabResultParserTests.cs  unit tests for the parser (xUnit)
  LabResultQueriesTests.cs unit tests for the filter, sorting and the patient ID list
  LabResultInputTests.cs   unit tests for the validation of created/edited rows
```

Architecture diagrams (C4 model): [docs/architecture.md](docs/architecture.md)

## API

| Method | Path                                | Description                                         |
| ------ | ----------------------------------- | --------------------------------------------------- |
| GET    | `/api/lab-results`                  | All lab results, in file order (by `Id`)            |
| GET    | `/api/lab-results?patientId=653`    | Only the results for patient 653                    |
| GET    | `/api/lab-results?sortBy=testName&sortDir=desc` | Sorted. `sortBy`: `patientId`, `patientName`, `testName` or `collected`; `sortDir`: `asc` (default) or `desc`. Other values return 400 Bad Request. Can be combined with `patientId`. |
| GET    | `/api/lab-results/summary`          | Row counts and all patient IDs, e.g. `{ "importedCount": 10, "totalCount": 11, "patientIds": ["650", ...] }` |
| POST   | `/api/lab-results`                  | Create a lab result (JSON body with the 16 fields in camelCase. Required: `patientId` (digits), `patientName`, `testName`, `result`, `collectionDate` (`yyyy-MM-dd`), `collectionTime` (`HH:mm`); the rest are optional, `dateOfBirth` as `yyyy-MM-dd` when given). 201 with the saved row, or 400 with an error per field. |
| PUT    | `/api/lab-results/{id}`             | Edit a lab result: replaces all 16 fields (same JSON body and validation as POST) and keeps `IsImported`. 200 with the updated row, 400 with an error per field, or 404 if there is no row with that id. |
| DELETE | `/api/lab-results/{id}`             | Delete a lab result. 204 if deleted, 404 if there is no row with that id. |

## Design notes

- **All fields are kept as strings.** The file contains values that aren't numbers or dates, such as
  `Pending` (result) and `<10` (reference range). The task is only to display them, so nothing is converted.
- **Parsing:** the header line is skipped. Lines without exactly 16 fields are skipped too, so a broken
  line can't crash the import, and their line numbers are logged as a warning on startup. Parsing is
  separate from reading the file, so it can be unit tested with plain strings.
- **Database:** SQLite via Entity Framework Core, so it runs with plain `dotnet run` and nothing to
  install. On startup the tables are created (`EnsureCreated`) and the file is imported only if the
  table is empty, so restarting doesn't create duplicates. For a production system I'd use a server
  database (e.g. SQL Server) and EF Core migrations instead.
- **Filtering happens in the backend, in the database.** The page only receives the rows it shows,
  which keeps working when there are many more rows than in this file. Because of that, the row count
  and the patient IDs for the dropdown come from a separate summary endpoint. Patient IDs are strings,
  so they're sorted by length and then alphabetically to get numeric order ("650" before "1000").
- **Sorting also happens in the database**, for the same reason, and would keep working with paging.
  The page starts sorted by collection time, newest first; clicking a column header sorts by it.
  Only patient ID, name, test and collection time can be sorted. Results and reference ranges are text
  with different units ("2.0 mIU/L", "Pending", "<10"), so sorting them wouldn't be meaningful. Name and
  test use case-insensitive comparison (`NOCASE`), and `Id` breaks ties so the order is always the same.
- **The table shows all 16 fields**, in the same order as the file. Result and unit share a column, as do
  the low and high reference range. The table scrolls sideways in a narrow window, and the long
  "non-specific refs" text wraps instead of making the table very wide.
- **Creating, editing and deleting rows.** The form data comes in as its own type (`LabResultInput`),
  so a caller can't set `Id` or `IsImported`. It's validated on the server: required fields,
  digits-only patient ID, and the same date/time formats as the file, so sorting keeps working. The
  form has all 16 fields; optional ones left empty are stored as empty strings, like empty fields in
  the file. The "+ Create" button and the pen icon open the same form in a dialog (the browser's
  <dialog> element: backdrop, Esc to close, focus stays inside). The trash icon asks for confirmation
  before deleting. Create/Save stays disabled until all fields marked * are filled in; other errors
  (e.g. letters in the patient ID) come from the server and show under the field. Icon buttons have an
  aria-label and a tooltip that shows at once (CSS, instead of the slow `title` tooltip).
- **"Rows imported" stays correct after changes.** Each row has an `IsImported` flag, so the page shows
  the rows imported from the file ("10 rows imported") and, once rows have been added, the total
  ("· 11 in total"). Deleting an imported row lowers the imported count, since it's no longer there.
  In a real clinical system, deleting results would need authentication, an audit log and probably a
  soft delete (marking rows as deleted) instead of removing them.
- **No CORS setup is needed.** In development, Vite forwards `/api/*` requests to the backend, so the
  browser only talks to one address.
