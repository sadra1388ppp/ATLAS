# ADR-003: MariaDB Provider for EF Core 10

- Status: Accepted for foundation; production validation required
- Date: 2026-12-08

## Context

ATLAS keeps .NET 10 LTS and EF Core 10. The established Pomelo provider line documents support through EF Core 9. A provider with an EF Core 10 compatible release is required.

## Decision

The foundation references Microting.EntityFrameworkCore.MySql 10.0.x, with its version centrally managed in Directory.Packages.props. The provider is based on the MySQL/MariaDB connector ecosystem and is maintained separately from the Pomelo Foundation package.

## Consequences and safeguards

- Use the EF Core 10 compatible provider line; do not mix it with Pomelo packages.
- Run MariaDB integration tests before treating persistence as production-ready.
- Review provider maintenance and compatibility before every major EF Core upgrade.
- Changing providers requires a documented ADR and migration verification.
