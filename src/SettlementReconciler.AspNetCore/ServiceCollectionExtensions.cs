using Microsoft.Extensions.DependencyInjection;
using SettlementReconciler.Core;
using SettlementReconciler.Core.Configuration;
using SettlementReconciler.Core.Matching;
using SettlementReconciler.Reporting;

namespace SettlementReconciler.AspNetCore;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the reconciliation engine, default matching strategies,
    /// report generator, and reconciliation runner in the DI container.
    /// </summary>
    public static IServiceCollection AddSettlementReconciler(
        this IServiceCollection services,
        Action<ReconcilerOptions>? configureOptions = null)
    {
        var options = new ReconcilerOptions();
        configureOptions?.Invoke(options);

        // Register options as singleton
        services.AddSingleton(options);
        services.AddSingleton(SeverityRuleSet.Default);

        // Register default matching strategies
        services.AddSingleton<IMatchingStrategy>(new ExactIdMatchingStrategy());
        services.AddSingleton<IMatchingStrategy>(new CompositeKeyMatchingStrategy(options.DateTolerance));
        services.AddSingleton<IMatchingStrategy>(new FuzzyMatchingStrategy(
            threshold: options.FuzzyMatchThreshold,
            dateTolerance: options.DateTolerance,
            amountVarianceAbsolute: options.AmountVarianceAbsolute,
            amountVariancePercentage: options.AmountVariancePercentage));

        // Register engine and runner
        services.AddSingleton<MatchingEngine>(sp =>
        {
            var strategies = sp.GetServices<IMatchingStrategy>();
            var reconcilerOptions = sp.GetRequiredService<ReconcilerOptions>();
            var severityRules = sp.GetRequiredService<SeverityRuleSet>();
            return new MatchingEngine(strategies, reconcilerOptions, severityRules);
        });

        services.AddSingleton<ReconciliationRunner>(sp =>
        {
            var engine = sp.GetRequiredService<MatchingEngine>();
            return new ReconciliationRunner(engine);
        });

        // Register report generator
        services.AddSingleton<IReconciliationReportGenerator, DefaultReportGenerator>();

        return services;
    }
}
