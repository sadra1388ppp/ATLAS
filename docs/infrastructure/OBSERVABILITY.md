# Observability Infrastructure

API and Worker are instrumented with OpenTelemetry and can export OTLP when `Telemetry:OtlpEndpoint` is configured.

The deployment increment will add:
- OpenTelemetry Collector
- Prometheus scrape configuration
- Grafana provisioning and dashboards

Do not hard-code production telemetry endpoints or credentials in source-controlled appsettings.
