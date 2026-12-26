using System.Reflection;
using Hangfire;
using Hangfire.Common;

namespace Seo.Api.Core;

/// <summary>Registers the class with dependency injection, so a new service needs no line in Program.cs.</summary>
[AttributeUsage(AttributeTargets.Class)]
public class ServiceAttribute(ServiceLifetime lifetime = ServiceLifetime.Scoped) : Attribute
{
    public ServiceLifetime Lifetime { get; } = lifetime;
    /// <summary>The interface others ask for, when there is one.</summary>
    public Type? As { get; init; }
}

/// <summary>Runs the method on a schedule (cron, UTC). The class must be registered; the method takes no arguments.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class EveryAttribute(string cron) : Attribute
{
    public string Cron { get; } = cron;
}

public static class Registration
{
    static readonly Type[] Types = typeof(Registration).Assembly.GetTypes();

    public static void AddMarkedServices(this IServiceCollection services)
    {
        foreach (var type in Types)
            if (type.GetCustomAttribute<ServiceAttribute>() is { } mark) services.Add(new(mark.As ?? type, type, mark.Lifetime));
    }

    public static void AddMarkedJobs(this IRecurringJobManager jobs)
    {
        foreach (var method in Types.SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)))
            if (method.GetCustomAttribute<EveryAttribute>() is { } every)
                jobs.AddOrUpdate($"{method.DeclaringType!.Name}.{method.Name}".ToLowerInvariant(), new Job(method.DeclaringType, method), every.Cron, new RecurringJobOptions());
    }
}
