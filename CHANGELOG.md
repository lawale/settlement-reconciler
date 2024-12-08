# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [0.1.0] - 2026-02-15

### Added
- Core reconciliation engine with two-way and three-way matching support
- Three matching strategies: exact ID (priority 0, confidence 1.0), composite key (priority 10, confidence 0.85-0.95), and fuzzy weighted scoring (priority 20, configurable threshold)
- 15 discrepancy types across 4 severity levels (Low, Medium, High, Critical)
- Configurable severity rules via `SeverityRuleSet` with sensible defaults
- `DiscrepancyClassifier` for detecting amount mismatches, currency mismatches, fee mismatches, status contradictions, and settlement date variances
- `ReconciliationRunner` orchestrator for simplified two-way and three-way reconciliation
- CSV settlement file parser with configurable column mappings (`CsvColumnMapping`)
- Support for minor-unit amount conversion (e.g. Stripe cents to dollars via `AmountInMinorUnits`)
- Provider-specific status mapping (e.g. "success" to `NormalisedStatus.Settled`)
- Configurable date formats, delimiters, and header-row handling in CSV parser
- Reporting package with `DefaultReportGenerator` producing summary reports, discrepancy reports, and CSV exports
- `SuggestedActionGenerator` that produces prioritised remediation actions based on discrepancy patterns
- Health indicator (`Healthy`/`Warning`/`Critical`) based on match rate and critical discrepancy count
- ASP.NET Core DI extensions (`AddSettlementReconciler`) registering engine, strategies, runner, and report generator
- ASP.NET Core `ReconciliationHealthCheck` implementing `IHealthCheck` for monitoring reconciliation outcomes
- `ReconcilerOptions` with configurable `FuzzyMatchThreshold`, `DateTolerance`, `AmountVarianceAbsolute`, and `AmountVariancePercentage`
- Sample console application demonstrating two-way reconciliation
- 45 unit tests covering exact ID matching, composite key matching, fuzzy matching, matching engine orchestration, and CSV parsing
