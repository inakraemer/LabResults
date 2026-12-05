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
    system["<b>Lab Results Viewer</b><br/>[Software System]<br/><br/>Imports lab results from a file<br/>and shows them in a web page"]
    file["<b>Lab result file</b><br/>[External data]<br/><br/>Pipe-separated export from the lab<br/>(data/Lab_result.txt)"]

    user -->|"Views results and<br/>filters by PatientId"| system
    system -->|"Reads"| file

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
        spa["<b>Web page</b><br/>[Container: React + TypeScript]<br/><br/>Shows the results table, the row count<br/>and the PatientId filter"]
        vite["<b>Dev server</b><br/>[Container: Vite, port 5173]<br/><br/>Serves the web page and<br/>forwards /api/* to the API"]
        api["<b>Lab Results API</b><br/>[Container: ASP.NET Core, .NET 10, port 5056]<br/><br/>Parses the file and returns<br/>the rows as JSON"]
    end

    file["<b>Lab result file</b><br/>[External data: Lab_result.txt]"]

    user -->|"Uses<br/>[browser]"| spa
    vite -->|"Delivers the page<br/>[HTTP]"| spa
    spa -->|"GET /api/lab-results<br/>[JSON over HTTP]"| vite
    vite -->|"Forwards the request<br/>[HTTP proxy]"| api
    api -->|"Reads on every request<br/>[file I/O]"| file

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef container fill:#438dd5,stroke:#3c7fc0,color:#fff
    classDef external fill:#999,stroke:#6b6b6b,color:#fff
    class user person
    class spa,vite,api container
    class file external
    style boundary fill:none,stroke:#1168bd,stroke-dasharray:5 5
```

Because the browser only talks to the dev server, the API doesn't need CORS configuration.

## Level 3: Components

### Lab Results API (`backend/LabResults.Api`)

```mermaid
flowchart TB
    spa["<b>Web page</b><br/>[Container: React]"]

    subgraph api["Lab Results API [Container: ASP.NET Core]"]
        endpoint["<b>GET /api/lab-results</b><br/>[Minimal API endpoint, Program.cs]<br/><br/>Returns all lab results as JSON"]
        parser["<b>LabResultParser</b><br/>[Static class]<br/><br/>Skips the header, splits each line on |,<br/>skips lines without 16 fields"]
        model["<b>LabResult</b><br/>[Record, Models/LabResult.cs]<br/><br/>One row: 16 fields, all strings"]
        config["<b>appsettings.json</b><br/>[Configuration]<br/><br/>LabResultsFile: path to the data file"]
    end

    file["<b>Lab result file</b><br/>[External data]"]

    spa -->|"GET /api/lab-results<br/>(via the Vite proxy)"| endpoint
    endpoint -->|"Reads the file path from"| config
    endpoint -->|"Calls ParseFile(path)"| parser
    parser -->|"Reads"| file
    parser -->|"Creates a list of"| model

    classDef container fill:#438dd5,stroke:#3c7fc0,color:#fff
    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
    classDef external fill:#999,stroke:#6b6b6b,color:#fff
    class spa container
    class endpoint,parser,model,config component
    class file external
    style api fill:none,stroke:#438dd5,stroke-dasharray:5 5
```

### Web page (`frontend/src`)

```mermaid
flowchart TB
    user["👤 <b>User</b><br/>[Person]"]

    subgraph spa["Web page [Container: React + TypeScript]"]
        app["<b>App</b><br/>[React component, App.tsx]<br/><br/>Fetches the data on load; keeps results,<br/>error and the selected patient in state"]
        filter["<b>Patient dropdown + row count</b><br/>[Part of App]<br/><br/>Options built from the unique PatientIds;<br/>'10 rows imported · showing 3 of 10'"]
        table["<b>Results table</b><br/>[Part of App]<br/><br/>6 columns; shows only the rows<br/>for the selected patient"]
        range["<b>formatRange</b><br/>[Function, App.tsx]<br/><br/>'0.40 – 4.0', '&lt;10' or empty"]
    end

    api["<b>Lab Results API</b><br/>[Container: ASP.NET Core]"]

    user -->|"Picks a patient"| filter
    filter -->|"Updates the selected patient"| app
    app -->|"fetch('/api/lab-results')"| api
    app -->|"Passes the filtered rows"| table
    table -->|"Formats the reference range with"| range

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef container fill:#438dd5,stroke:#3c7fc0,color:#fff
    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
    class user person
    class api container
    class app,filter,table,range component
    style spa fill:none,stroke:#438dd5,stroke-dasharray:5 5
```

## Dynamic view: loading the page

What happens, in order, when the user opens http://localhost:5173.

```mermaid
sequenceDiagram
    actor User
    participant Browser as Web page (React)
    participant Vite as Dev server (Vite :5173)
    participant API as Lab Results API (:5056)
    participant File as Lab_result.txt

    User->>Browser: Opens http://localhost:5173
    Browser->>Vite: GET /
    Vite-->>Browser: HTML + JavaScript
    Browser->>Vite: GET /api/lab-results
    Vite->>API: Forwards GET /api/lab-results
    API->>File: Read all lines
    File-->>API: Header + 10 lines
    API->>API: Skip header, split on |, map to LabResult
    API-->>Vite: 200 OK, JSON array (10 rows)
    Vite-->>Browser: JSON array
    Browser->>User: Table, "10 rows imported", patient dropdown
    User->>Browser: Selects patient 653
    Browser->>User: 3 rows, "showing 3 of 10" (filtered in the browser, no new request)
```

C4's fourth level (code) is left out. It would mostly repeat the source files, which are small enough
to read directly.
