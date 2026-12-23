using System.Net;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public class GoogleApiKey(PageSpeed google) : IIntegration
{
    public Integration Info { get; } = new("google-api", "Google speed tests", "google", 20,
        "Free page speed tests from Google, and how fast real visitors found your pages.",
        ["Speed, accessibility and SEO scores for phone and computer", "Real-visitor loading numbers (Core Web Vitals) with history", "Speed tests inside website checks"],
        Cost.Free, "Free. One key from Google Cloud; it takes about five minutes.",
        [
            new("Create a project in Google Cloud (or pick the one you already made). Any name works.", "https://console.cloud.google.com/projectcreate", "Create a project"),
            new("Turn on PageSpeed Insights: press Enable.", PageSpeed.EnableUrl(PageSpeed.Psi), "PageSpeed Insights API"),
            new("Turn on Chrome UX Report: press Enable.", PageSpeed.EnableUrl(PageSpeed.Crux), "Chrome UX Report API"),
            new("Press Create credentials, choose API key, and copy it.", "https://console.cloud.google.com/apis/credentials", "Open Credentials"),
            new("Recommended: edit the key, choose Restrict key under API restrictions and tick only those two. Leave Application restrictions on None."),
            new("Paste the key here."),
        ],
        [
            new("Google:ApiKey", "API key", Placeholder: "AIza...", Pattern: @"^[A-Za-z0-9_.\-]{30,200}$", PatternHelp: "A Google API key is one long word, usually starting with AIza."),
        ]) { Recommended = true };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["Google:ApiKey"] is not { } key) return Check.Bad("Paste the API key first.");
        var (status, body) = await google.Send(key, "https://chromeuxreport.googleapis.com/v1/records:queryRecord", new { origin = "https://web.dev" }, TimeSpan.FromSeconds(10), stop);
        // 404 only means "no visitor data", which proves the key was let in.
        if (status is not (HttpStatusCode.OK or HttpStatusCode.NotFound))
            return PageSpeed.Refusal(status, body, PageSpeed.Crux) is { } r ? Check.Bad(r.Message, r.Fix) : Check.Bad("Google gave an answer we didn't expect.", "Wait a minute and try again.");
        try
        {
            // The smallest real run. Refusals come back at once, so a slow answer means the key was accepted.
            (status, body) = await google.Send(key, PageSpeed.PsiUrl + "?url=https%3A%2F%2Fexample.com&category=SEO", null, TimeSpan.FromSeconds(12), stop);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested) { return Check.Good("Google accepted the key. Speed tests and visitor data are ready."); }
        if (status != HttpStatusCode.OK && PageSpeed.Refusal(status, body, PageSpeed.Psi) is { } refused) return Check.Bad(refused.Message, refused.Fix);
        return Check.Good("Google accepted the key. Speed tests and visitor data are ready.");
    }
}
