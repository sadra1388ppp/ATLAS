# ADR-001: Modular Monolith Backend

- Status: Accepted
- Date: 2026-12-08

## Context

ATLAS is an enterprise operations platform, but its final business capabilities and module boundaries have not yet been fully specified. Splitting into microservices before those boundaries are understood would add deployment and distributed-transaction complexity too early.

## Decision

Use a Modular Monolith backend with independently hosted API and Worker processes. Organize business capabilities into modules only after requirements and ownership are documented.

## Consequences

- A single backend codebase can enforce clear module boundaries.
- API and Worker remain separately executable hosts.
- Future modules must own their application behavior and domain model.
- Microservices are not introduced without a demonstrated independent scaling, deployment or ownership requirement.
