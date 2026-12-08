# Frontend

The WPF desktop client is intentionally independent from the backend solution.

It owns its presentation models and communicates with ATLAS API only through HTTP/JSON. Do not add project references to Backend projects or connect this application directly to databases or message brokers.
