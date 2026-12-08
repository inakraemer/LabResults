# Architecture (C4)

The diagrams follow the [C4 model](https://c4model.com): each level zooms in one step, from the system
as a whole down to the code components. They're written in [Mermaid](https://mermaid.js.org), which
GitHub draws automatically.

**Colours:** dark blue = person · blue = this system / its parts · light blue = components ·
grey = outside this system.

## Level 1: System context

Who uses the system, and what it depends on.

```mermaid
flowchart TB
    user["👤 <b>User</b><br/>[Person]<br/><br/>Wants to see lab results,<br/>e.g. for one patient"]
    system["<b>Lab Results Viewer</b><br/>[Software System]<br/><br/>Imports lab results from a file into<br/>a database, shows them in a web page<br/>and lets the user change them"]
    file["<b>Lab result file</b><br/>[External data]<br/><br/>Pipe-separated export from the lab<br/>(data/Lab_result.txt)"]

    user -->|"Views and filters results;<br/>creates, edits and deletes rows"| system
    system -->|"Imports"| file

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef system fill:#1168bd,stroke:#0b4884,color:#fff
    classDef external fill:#999,stroke:#6b6b6b,color:#fff
    class user person
    class system system
    class file external
```

## Level 2: Containers

The separately running parts of the system and how they talk to each other (local development setup).

```mermaid
flowchart TB
    user["👤 <b>User</b><br/>[Person]"]

    subgraph boundary["Lab Results Viewer [Software System]"]
        spa["<b>Web page</b><br/>[Container: React + TypeScript]<br/><br/>Shows the results table, the row count<br/>and the PatientId filter; create/edit dialog"]
        vite["<b>Dev server</b><br/>[Container: Vite, port 5173]<br/><br/>Serves the web page and<br/>forwards /api/* to the API"]
        api["<b>Lab Results API</b><br/>[Container: ASP.NET Core, .NET 10, port 5056]<br/><br/>Imports the file on startup; returns<br/>the rows (filtered and sorted) as JSON;<br/>creates, edits and deletes rows"]
        db[("<b>Database</b><br/>[Container: SQLite, labresults.db]<br/><br/>Stores the imported and<br/>created lab results")]
    end

    file["<b>Lab result file</b><br/>[External data: Lab_result.txt]"]

    user -->|"Uses<br/>[browser]"| spa
    vite -->|"Delivers the page<br/>[HTTP]"| spa
    spa -->|"GET /api/lab-results?patientId=…&sortBy=…<br/>GET /api/lab-results/summary<br/>POST, PUT, DELETE /api/lab-results<br/>[JSON over HTTP]"| vite
    vite -->|"Forwards the request<br/>[HTTP proxy]"| api
    api -->|"Reads and writes<br/>[EF Core]"| db
    api -->|"Imports on startup if the<br/>database is empty [file I/O]"| file

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef container fill:#438dd5,stroke:#3c7fc0,color:#fff
    classDef external fill:#999,stroke:#6b6b6b,color:#fff
    class user person
    class spa,vite,api,db container
    class file external
    style boundary fill:none,stroke:#1168bd,stroke-dasharray:5 5
```

Because the browser only talks to the dev server, the API doesn't need CORS configuration.

## Level 3: Components

### Lab Results API (`backend`)

```mermaid
flowchart TB
    spa["<b>Web page</b><br/>[Container: React]"]

    subgraph api["Lab Results API [Container: ASP.NET Core]"]
        startup["<b>Startup import</b><br/>[Program.cs]<br/><br/>Creates the database; imports the file<br/>if the table is empty; logs skipped lines"]
        endpoint["<b>GET /api/lab-results</b><br/>[Minimal API endpoint, Program.cs]<br/><br/>All lab results; ?patientId=… filters,<br/>?sortBy=…&sortDir=… sorts"]
        summary["<b>GET /api/lab-results/summary</b><br/>[Minimal API endpoint, Program.cs]<br/><br/>Imported and total count,<br/>patient IDs"]
        write["<b>POST /api/lab-results<br/>PUT, DELETE /api/lab-results/{id}</b><br/>[Minimal API endpoints, Program.cs]<br/><br/>Create a row (201 / 400), edit a row<br/>(200 / 400 / 404), delete a row (204 / 404)"]
        newmodel["<b>LabResultInput</b><br/>[Record, LabResultInput.cs]<br/><br/>Request body for creating/editing<br/>(all 16 fields); Validate() per field"]
        queries["<b>LabResultQueries</b><br/>[Static class]<br/><br/>ForPatient(id), SortBy(column, dir)<br/>and sorted PatientIds()"]
        parser["<b>LabResultParser</b><br/>[Static class]<br/><br/>Skips the header, splits each line on |,<br/>reports lines without 16 fields"]
        model["<b>LabResult</b><br/>[Record, LabResult.cs]<br/><br/>One row: Id, IsImported +<br/>16 fields, all strings"]
        dbctx["<b>LabResultsDb</b><br/>[EF Core DbContext, LabResultsDb.cs]<br/><br/>The LabResults table"]
        config["<b>appsettings.json</b><br/>[Configuration]<br/><br/>Port, connection string<br/>and path to the data file"]
    end

    file["<b>Lab result file</b><br/>[External data]"]
    db[("<b>Database</b><br/>[Container: SQLite]")]

    spa -->|"GET (via the Vite proxy)"| endpoint
    spa -->|"GET (via the Vite proxy)"| summary
    spa -->|"POST / PUT / DELETE (via the Vite proxy)"| write
    write -->|"Validates the body with"| newmodel
    write -->|"Creates, updates and<br/>deletes rows with"| dbctx
    startup -->|"Reads settings from"| config
    startup -->|"Calls ParseFile(path)"| parser
    parser -->|"Reads"| file
    parser -->|"Creates a list of"| model
    startup -->|"Saves the rows with"| dbctx
    endpoint -->|"Builds the query with"| queries
    summary -->|"Builds the query with"| queries
    queries -->|"Queries"| dbctx
    dbctx -->|"SQL"| db

    classDef container fill:#438dd5,stroke:#3c7fc0,color:#fff
    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
    classDef external fill:#999,stroke:#6b6b6b,color:#fff
    class spa,db container
    class startup,endpoint,summary,write,newmodel,queries,parser,model,dbctx,config component
    class file external
    style api fill:none,stroke:#438dd5,stroke-dasharray:5 5
```

### Web page (`frontend/src`)

```mermaid
flowchart TB
    user["👤 <b>User</b><br/>[Person]"]

    subgraph spa["Web page [Container: React + TypeScript]"]
        app["<b>App</b><br/>[React component, App.tsx]<br/><br/>Fetches the summary and the rows; fetches<br/>again when the patient, the sorting or<br/>the data (create / edit / delete) changes"]
        filter["<b>Patient dropdown + row count</b><br/>[Part of App]<br/><br/>Options and counts from the summary;<br/>'10 rows imported · 11 in total'"]
        table["<b>Results table</b><br/>[Part of App]<br/><br/>All 16 fields; click a header to sort;<br/>pen and trash icon per row"]
        range["<b>formatRange</b><br/>[Function, App.tsx]<br/><br/>'0.40 – 4.0', '&lt;10' or empty"]
        form["<b>LabResultDialog</b><br/>[React component, LabResultDialog.tsx]<br/><br/>Dialog (opened with '+ Create' or the pen icon)<br/>with the form; API error per field"]
    end

    api["<b>Lab Results API</b><br/>[Container: ASP.NET Core]"]

    user -->|"Picks a patient"| filter
    user -->|"Creates or edits a lab result"| form
    filter -->|"Updates the selected patient"| app
    app -->|"GET summary, GET rows,<br/>DELETE /api/lab-results/{id}"| api
    form -->|"POST /api/lab-results,<br/>PUT /api/lab-results/{id}"| api
    form -->|"Tells App to reload"| app
    app -->|"Passes the rows"| table
    table -->|"Formats the reference range with"| range

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef container fill:#438dd5,stroke:#3c7fc0,color:#fff
    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
    class user person
    class api container
    class app,filter,table,range,form component
    style spa fill:none,stroke:#438dd5,stroke-dasharray:5 5
```

## Dynamic view: startup and loading the page

What happens, in order, when the API starts and the user then opens http://localhost:5173.

```mermaid
sequenceDiagram
    actor User
    participant Browser as Web page (React)
    participant Vite as Dev server (Vite :5173)
    participant API as Lab Results API (:5056)
    participant DB as SQLite (labresults.db)
    participant File as Lab_result.txt

    Note over API,File: On startup (dotnet run)
    API->>DB: Create the database and table if missing
    API->>DB: Any rows?
    alt Database is empty (first run)
        API->>File: Read all lines
        File-->>API: Header + 10 lines
        API->>API: Skip header, split on |, map to LabResult
        API->>DB: Save 10 rows
    end

    Note over User,DB: When the page is opened
    User->>Browser: Opens http://localhost:5173
    Browser->>Vite: GET /
    Vite-->>Browser: HTML + JavaScript
    Browser->>Vite: GET /api/lab-results/summary
    Vite->>API: Forwards the request
    API->>DB: COUNT rows, SELECT DISTINCT PatientId
    API-->>Browser: { importedCount: 10, totalCount: 10, patientIds: [...] } (via Vite)
    Browser->>Vite: GET /api/lab-results?sortBy=collected&sortDir=desc
    Vite->>API: Forwards the request
    API->>DB: SELECT all rows, newest collection time first
    API-->>Browser: JSON array, 10 rows (via Vite)
    Browser->>User: Table, "10 rows imported", patient dropdown

    Note over User,DB: When the user picks a patient
    User->>Browser: Selects patient 653
    Browser->>Vite: GET /api/lab-results?sortBy=collected&sortDir=desc&patientId=653
    Vite->>API: Forwards the request
    API->>DB: SELECT ... WHERE PatientId = @patientId ORDER BY ...
    API-->>Browser: JSON array, 3 rows (via Vite)
    Browser->>User: 3 rows, "showing 3 of 10"
```

C4's fourth level (code) is left out. It would mostly repeat the source files, which are small enough
to read directly.
