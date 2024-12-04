using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SettlementReconciler.AspNetCore;

/// <summary>
/// ASP.NET Core health check that tracks the most recent reconciliation outcome.
/// Call <see cref="RecordResult"/> after each reconciliation run to update the health status.
/// </summary>
public sealed class ReconciliationHealthCheck : IHealthCheck
{
    private readonly object _lock = new();
    private HealthStatus _lastStatus = HealthStatus.Healthy;
    private string _lastDescription = "No reconciliation has been run yet.";
    private DateTimeOffset _lastRunAt = DateTimeOffset.MinValue;

    /// <summary>
    /// Records the outcome of a reconciliation run.
    /// </summary>
    public void RecordResult(Core.ReconciliationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        lock (_lock)
        {
            _lastRunAt = result.ReconciledAt;

            if (result.Metrics.CriticalDiscrepancyCount > 0)
            {
                _lastStatus = HealthStatus.Unhealthy;
                _lastDescription = $"Reconciliation for {result.Provider}: {result.Metrics.CriticalDiscrepancyCount} critical discrepancies found";
            }
            else if (result.Metrics.MatchRate < 0.95 || result.Discrepancies.Count > 0)
            {
                _lastStatus = HealthStatus.Degraded;
                _lastDescription = $"Reconciliation for {result.Provider}: {result.Metrics.MatchRate:P1} match rate, {result.Discrepancies.Count} discrepancies";
            }
            else
            {
                _lastStatus = HealthStatus.Healthy;
                _lastDescription = $"Reconciliation for {result.Provider}: {result.Metrics.MatchRate:P1} match rate";
            }
        }
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        HealthStatus status;
        string description;
        DateTimeOffset lastRunAt;

        lock (_lock)
        {
            status = _lastStatus;
            description = _lastDescription;
            lastRunAt = _lastRunAt;
        }

        var data = new Dictionary<string, object>
        {
            ["lastRunAt"] = lastRunAt.ToString("O")
        };

        var healthCheckResult = status switch
        {
            HealthStatus.Unhealthy => HealthCheckResult.Unhealthy(description, data: data),
            HealthStatus.Degraded => HealthCheckResult.Degraded(description, data: data),
            _ => HealthCheckResult.Healthy(description, data: data)
        };

        return Task.FromResult(healthCheckResult);
    }
}
