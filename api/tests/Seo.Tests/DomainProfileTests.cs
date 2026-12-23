using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Tests;

public class DomainProfileTests(App app) : IClassFixture<App>
{
    class Fake(Func<string, (HttpStatusCode, string)> answer) : HttpMessageHandler, IHttpClientFactory
    {
        public List<string> Asked { get; } = [];
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var url = request.RequestUri!.ToString();
            lock (Asked) Asked.Add(url);
            var (status, body) = answer(url);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    DomainFacts Facts(Fake fake, string? key = null) => new(fake, app.Get<PublicWeb>(), app.Get<Cache>(),
        new ConfigurationBuilder().AddInMemoryCollection([new("OpenPageRank:ApiKey", key)]).Build(), NullLogger<DomainFacts>.Instance);

    const string Refused = """{"error":{"type":"address_error","message":"no"}}""";

    [Fact]
    public async Task The_one_address_refusal_becomes_a_helpful_sentence()
    {
        var fake = new Fake(url => url.Contains("cdn-cgi") ? (HttpStatusCode.OK, "fl=1\nip=203.0.113.9\n") : (HttpStatusCode.Forbidden, Refused));
        var check = await new OpenPageRank(fake).Test(new Values(_ => "opr_live_12345678"), default);
        Assert.False(check.Ok);
        Assert.Contains("one internet address", check.Message);
        Assert.Contains("203.0.113.9", check.Fix);
        var card = await Facts(fake, "opr_live_12345678").PageRanks(["refused.test"]);
        Assert.False(card.Ok);
        Assert.Contains("203.0.113.9", card.Message);
    }

    [Fact]
    public async Task Page_rank_asks_once_for_all_sites_and_keeps_the_answer()
    {
        var fake = new Fake(_ => (HttpStatusCode.OK, """{"results":[{"domain":"one.test","found":true,"open_page_rank":4.5,"rank":90,"referring_domains":12,"history":[{"date":"2026-01-01","open_page_rank":4.1}]},{"domain":"two.test","found":false,"open_page_rank":null}]}"""));
        var facts = Facts(fake, "opr_live_12345678");
        var card = await facts.PageRanks(["blog.one.test", "two.test"]);
        Assert.Equal((4.5, "one.test", 12L), (card.Data![0].Score!.Value, card.Data[0].Domain, card.Data[0].ReferringDomains!.Value));
        Assert.False(card.Data[1].Found);
        Assert.Null(card.Data[1].Score);
        await facts.PageRanks(["two.test"]);
        Assert.Single(fake.Asked);
    }

    [Fact]
    public async Task One_broken_source_is_a_sentence_and_is_not_kept()
    {
        var up = false;
        var fake = new Fake(url => url.Contains("tranco") && up ? (HttpStatusCode.OK, """{"ranks":[{"date":"2026-12-22","rank":190},{"date":"2026-12-21","rank":189}]}""") : (HttpStatusCode.BadGateway, "<html>oops</html>"));
        var facts = Facts(fake);
        var bad = await facts.Popular("broken.test");
        Assert.False(bad.Ok);
        Assert.Contains("Tranco", bad.Message);
        up = true;
        Assert.Equal(190, (await facts.Popular("broken.test")).Data!.Rank);
    }

    [Fact]
    public async Task A_source_that_says_slow_down_is_left_alone()
    {
        var fake = new Fake(_ => (HttpStatusCode.TooManyRequests, ""));
        var facts = Facts(fake);
        Assert.False((await facts.Subdomains("busy.test")).Ok);
        Assert.Contains("slow down", (await facts.Subdomains("busier.test")).Message);
        Assert.Single(fake.Asked);
    }

    [Fact]
    public async Task Dns_reads_mail_and_protection_records()
    {
        var fake = new Fake(url => (HttpStatusCode.OK, url switch
        {
            _ when url.Contains("name=_dmarc") => """{"Status":0,"Answer":[{"type":16,"data":"\"v=DMARC1; p=reject\""}]}""",
            _ when url.EndsWith("type=MX") => """{"Status":0,"Answer":[{"type":15,"data":"1 aspmx.l.google.com."}]}""",
            _ when url.EndsWith("type=NS") => """{"Status":0,"Answer":[{"type":2,"data":"ada.ns.cloudflare.com."}]}""",
            _ when url.EndsWith("type=TXT") => """{"Status":0,"Answer":[{"type":16,"data":"\"v=spf1 -all\""}]}""",
            _ => """{"Status":0}""",
        }));
        var dns = (await Facts(fake).Dns("mail.test")).Data!;
        Assert.Equal(("Cloudflare", "Google Workspace (Gmail)", "reject"), (dns.DnsHost, dns.MailProvider, dns.DmarcPolicy));
        Assert.True(dns.Spf);
    }

    [Fact]
    public void Registry_and_archive_answers_are_read()
    {
        var found = DomainFacts.ReadRdap("example.com", JsonNode.Parse("""{"events":[{"eventAction":"registration","eventDate":"1995-08-14T04:00:00Z"}],"entities":[{"roles":["registrar"],"vcardArray":["vcard",[["version",{},"text","4.0"],["fn",{},"text","Some Registrar"]]]}]}""")!);
        Assert.Equal(("Some Registrar", "1995-08-14"), (found.Registrar, found.Registered));
        var seen = DomainFacts.ReadWayback("example.com", JsonNode.Parse("""[["timestamp"],["20020120142510"],["20030207055228"]]""")!.AsArray());
        Assert.Equal(("2002-01-20", 2), (seen.FirstSeen, seen.Years));
        Assert.Equal("example.co.uk", DomainFacts.Registrable("shop.example.co.uk"));
    }

    [Fact]
    public void The_matcher_reads_signs_not_mentions()
    {
        var found = DomainFactsTech.Match("server: cloudflare\nset-cookie: PHPSESSID=1", """<link href="/wp-content/themes/a.css"><script src="https://js.stripe.com/v3"></script><p>We love Shopify and cdn.shopify.com</p>""");
        Assert.Equal(["WordPress", "PHP", "Stripe", "Cloudflare"], found.Select(t => t.Name));
    }

    [Fact]
    public async Task A_bad_address_gets_a_reason()
    {
        var answer = await app.Call("domainProfile/check", new { site = "not a site" });
        Assert.NotNull((string?)answer["message"]);
        Assert.Equal("example.com", (string)(await app.Call("domainProfile/check", new { site = "https://www.example.com/page" }))["site"]!);
    }
}
