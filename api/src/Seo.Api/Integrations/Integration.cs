using System.Text.Json.Serialization;

namespace Seo.Api.Integrations;

public enum Cost { Free, FreeTier, Paid }

/// <summary>One instruction a person follows. The link opens in a new tab.</summary>
/// <param name="OnServer">Only for the team that runs the server: it reaches programs on the server itself.</param>
public record Step(string Text, string? Url = null, string? UrlLabel = null, [property: JsonIgnore] bool OnServer = false);
/// <inheritdoc cref="Step"/>
public record Choice(string Value, string Label, [property: JsonIgnore] bool OnServer = false);

/// <summary>One box to fill in. <paramref name="Key"/> is the configuration key the server reads, such as "OpenRouter:ApiKey".</summary>
/// <param name="Kind">secret, text, select, or file (a text file whose content is the value).</param>
/// <param name="Pattern">A JavaScript and .NET regular expression the pasted value must match, checked while typing.</param>
public record Field(string Key, string Label, string Kind = "secret", string? Placeholder = null, string? Help = null, bool Required = true,
    string? Pattern = null, string? PatternHelp = null, Choice[]? Choices = null, string? Default = null);

/// <param name="Group">start, google, ai, customers, data, alerts or advanced: the heading it appears under.</param>
/// <param name="Unlocks">What works once this is connected, in plain words.</param>
public record Integration(string Id, string Name, string Group, int Order, string Summary, string[] Unlocks, Cost Cost, string CostNote, Step[] Steps, Field[] Fields)
{
    /// <summary>Shown with a star: the one to start with in its group.</summary>
    public bool Recommended { get; init; }
    /// <summary>Its place in "Set up everything free". Null leaves it out.</summary>
    public int? Rank { get; init; }
    /// <summary>About how long connecting takes.</summary>
    public int? Minutes { get; init; }
    /// <summary>The page where the key is made, for the checklist's button.</summary>
    public string? KeyPage { get; init; }

    /// <summary>One for the whole server, set by the team that runs it. Everything else each team connects for itself.</summary>
    [JsonIgnore] public bool Shared => Fields.All(f => SettingsStore.IsShared(f.Key));

    /// <summary>What a team that does not run the server is offered.</summary>
    public Integration ForOthers() => this with
    {
        Steps = Steps.Where(s => !s.OnServer).ToArray(),
        Fields = Fields.Select(f => f with { Choices = f.Choices?.Where(c => !c.OnServer).ToArray() }).ToArray(),
    };
}

/// <summary>What a test found, in words for someone who is not a developer.</summary>
/// <param name="Fix">What to do about a failure.</param>
/// <param name="Found">Values the test worked out by itself (a chat id, say), saved with the rest.</param>
public record Check(bool Ok, string Message, string? Fix = null, [property: JsonIgnore] Dictionary<string, string>? Found = null)
{
    public static Check Good(string message) => new(true, message);
    public static Check Bad(string message, string? fix = null) => new(false, message, fix);
}

/// <summary>The values to test: what was just typed, over what is saved.</summary>
public class Values(Func<string, string?> read)
{
    public string? this[string key] => read(key)?.Trim() is { Length: > 0 } value ? value : null;
}

/// <summary>
/// An outside service people connect on the Integrations page. Every class that implements this appears there by itself.
/// Its other code keeps reading <c>IConfiguration</c>: saved values are configuration, live, without a restart, and always the
/// ones of the team in <c>CostScope.Current</c>.
/// </summary>
public interface IIntegration
{
    Integration Info { get; }
    /// <summary>Configuration keys from before that also count as connected, and are cleared by Remove.</summary>
    string[] OlderKeys => [];
    /// <summary>Whether it can be used, for a service whose fields alone don't tell. Null leaves it to the fields.</summary>
    bool? Ready => null;
    /// <summary>One cheap request that proves the values work. Must be free and must not change anything.</summary>
    Task<Check> Test(Values values, CancellationToken stop);
}
