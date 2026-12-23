using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Tests;

public class KeywordIdeasTests(App app) : IClassFixture<App>
{
    [Fact]
    public void Bangla_seeds_get_bangla_questions_and_phrases_are_grouped_by_whole_words()
    {
        var seed = "কফি";
        Assert.Contains($"{seed} {KeywordData.Normalize("কিভাবে")}", KeywordIdeas.Queries(seed, "en", "questions"));
        Assert.Contains("how coffee", KeywordIdeas.Queries("Coffee", "en", "questions"));
        Assert.Contains("kivabe coffee", KeywordIdeas.Queries("coffee", "bn", "questions"));
        Assert.Equal("questions", KeywordIdeas.GroupOf(KeywordData.Normalize("কফি কোথায় পাওয়া যায়"), "suggestions"));
        Assert.Equal("comparisons", KeywordIdeas.GroupOf("কফি বনাম চা", "az"));
        Assert.Equal("az", KeywordIdeas.GroupOf("coffee canister", "az"));
        Assert.Equal("suggestions", KeywordIdeas.GroupOf("orange coffee", "questions"));
        Assert.True(KeywordIdeas.Strength(0, 2) > KeywordIdeas.Strength(0, 1));
        Assert.True(KeywordIdeas.Strength(0, 1) > KeywordIdeas.Strength(5, 1));
    }

    [Fact]
    public void Keyword_planner_files_are_read_in_utf16_with_ranges_left_blank()
    {
        var text = "Keyword Stats 2026-12-01\r\nJanuary 2026 - December 2026\r\nKeyword\tCurrency\tAvg. monthly searches\tCompetition (indexed value)\tSearches: Nov 2026\r\n"
            + "কফি দাম\tBDT\t১,৩০০\t40\t1000\r\ncoffee\tBDT\t\"10,000\"\t\t\r\ncoffee beans\tBDT\t100 - 1K\t5\t\r\n";
        byte[] bytes = [0xFF, 0xFE, .. Encoding.Unicode.GetBytes(text)];
        var (rows, ranges) = KeywordIdeas.ParsePlanner(KeywordIdeas.Decode(bytes));
        Assert.Equal(1, ranges);
        Assert.Equal([1300, 10000, null], rows.Select(r => r.SearchVolume));
        Assert.Equal("কফি দাম", rows[0].Keyword);
        Assert.Equal(0.4, rows[0].Competition);
        Assert.Equal(1000, Assert.Single(rows[0].Trend).SearchVolume);
        Assert.Empty(KeywordIdeas.ParsePlanner("just,some,columns\n1,2,3").Rows);
    }

    [Fact]
    public async Task A_planner_import_is_saved_and_blank_values_never_erase_numbers()
    {
        var csv = "Keyword,Avg. monthly searches\nred shoes,500\n";
        var done = await app.Call("keywordIdeas/importPlanner", new { file = Convert.ToBase64String(Encoding.UTF8.GetBytes(csv)), locationCode = 2050, languageCode = "en" });
        Assert.True((bool)done["ok"]!);
        var data = app.Get<KeywordData>();
        await data.Store(app.ProjectId, 2050, "en", [new("red shoes", null, [], null, null, null, "unknown")]);
        var row = app.Get<SeoDb>().KeywordMetrics.AsNoTracking().Single(m => m.Keyword == "red shoes");
        Assert.Equal(500, row.SearchVolume);
        Assert.Single(app.Get<SeoDb>().SavedKeywords.Where(k => k.Keyword == "red shoes"));
    }

    sealed class Fake(Func<string, HttpResponseMessage> answer) : HttpMessageHandler, IHttpClientFactory
    {
        public List<string> Asked { get; } = [];
        public HttpClient CreateClient(string name) => new(this, false);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            Asked.Add(request.RequestUri!.ToString());
            return Task.FromResult(answer(request.RequestUri.ToString()));
        }
    }

    [Fact]
    public async Task Answers_are_kept_and_a_source_that_refuses_is_left_alone()
    {
        var fake = new Fake(url => url.Contains("bing") ? new(HttpStatusCode.TooManyRequests)
            : new(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes("""["কফি",["কফি দাম","কফি বিন"]]""")) });
        var suggest = new Suggest(fake, app.Get<Cache>(), NullLogger<Suggest>.Instance) { Pace = 0 };
        Assert.Equal(["কফি দাম", "কফি বিন"], await suggest.Ask("google", "কফি", "bn", "bd"));
        await suggest.Ask("google", "কফি", "bn", "bd");
        Assert.Single(fake.Asked);

        Assert.Null(await suggest.Ask("bing", "coffee", "en", "us"));
        Assert.Null(await suggest.Ask("bing", "tea", "en", "us"));
        Assert.Equal(2, fake.Asked.Count);
        Assert.NotNull(await suggest.Paused("bing"));
        Assert.Null(await suggest.Paused("google"));
        Assert.Null(Suggest.Parse("<html>blocked</html>"));
    }
}
