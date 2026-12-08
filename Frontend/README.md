# Frontend

The WPF desktop client is intentionally independent from the backend solution.

It owns its presentation models and communicates with ATLAS API only through HTTP/JSON. Do not add project references to Backend projects or connect this application directly to databases or message brokers.

## Current workspace

- Overview: live counters, audit activity and API connection status.
- People: searchable user directory with active-state filtering and server-side pagination.
- Branches: branch directory with active department counts.

The client uses a shared ResourceDictionary for colors, navigation, buttons, tables and input styling. Views use MVVM commands and an API data service; no database credentials belong in the desktop project.

Configure the API URL with `ATLAS_API_BASE_URL`. The development default is `http://127.0.0.1:5078/`.
