# ADR-002: Independent WPF Desktop Client

- Status: Accepted
- Date: 2026-12-08

## Context

ATLAS Desktop must evolve and build independently from the backend. Sharing backend assemblies or Domain types would couple UI releases to backend implementation details.

## Decision

Keep the WPF project in its own solution under Frontend. Desktop has no ProjectReference to any Backend project. Communication uses HTTP/JSON and an OpenAPI-described public contract.

## Consequences

- Desktop owns its API-facing models.
- API request/response DTOs are not placed in backend Contracts.
- Desktop cannot access MariaDB or RabbitMQ.
- Backend and Desktop are restored, built and tested separately.
