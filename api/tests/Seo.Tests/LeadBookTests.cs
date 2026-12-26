using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Autopilot;
using Seo.Api.Data;
using Half = Seo.Api.Autopilot.Half;

namespace Seo.Tests;

public class LeadBookTests(App app) : IClassFixture<App>
{
    async Task With(Func<LeadBook, SeoDb, Task> work)
    {
        using var scope = app.Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<LeadBook>(), scope.ServiceProvider.GetRequiredService<SeoDb>());
    }

    [Theory]
    [InlineData("https://www.shop.example.com.bd/about", "example.com.bd")]
    [InlineData("rahmandental.com", "rahmandental.com")]
    [InlineData("https://www.facebook.com/rahmandental", null)]
    [InlineData("http://192.168.0.4/", null)]
    [InlineData("not an address", null)]
    public void A_domain_is_only_the_businesss_own(string website, string? domain) => Assert.Equal(domain, LeadBook.Domain(website));

    [Theory]
    [InlineData("01712-345678", "BD", "+8801712345678")]
    [InlineData("০১৭১২৩৪৫৬৭৮", "BD", "+8801712345678")]
    [InlineData("+44 20 7946 0958", null, "+442079460958")]
    [InlineData("8801712345678", "BD", "+8801712345678")]
    [InlineData("01712345678", null, null)]
    [InlineData("999", "BD", null)]
    public void Phones_get_one_form(string text, string? country, string? phone) => Assert.Equal(phone, LeadBook.Phone(text, country));

    [Theory]
    [InlineData("info@rahmandental.com", "role")]
    [InlineData("rahmandental@gmail.com", "business")]
    [InlineData("karim.uddin@rahmandental.com", "person")]
    [InlineData("karim1988@gmail.com", "unknown")]
    public void An_email_is_a_role_a_business_or_a_person(string email, string kind) => Assert.Equal(kind, LeadBook.KindOf(email, "Rahman Dental Care", "rahmandental.com"));

    [Fact]
    public Task The_same_business_is_added_once_and_gaps_are_filled() => With(async (book, _) =>
    {
        var first = await book.Add(app.ProjectId, new("Rahman Dental", "places") { Website = "https://www.rahmandental.com", Country = "BD" });
        var second = await book.Add(app.ProjectId, new("RAHMAN DENTAL CARE", "import") { Website = "http://rahmandental.com/contact", Phone = "01712345678", Email = "Info@RahmanDental.com", Country = "BD" });
        Assert.True(first!.Value.Created);
        Assert.False(second!.Value.Created);
        Assert.Equal((first.Value.Lead.Id, "Rahman Dental", "+8801712345678", "info@rahmandental.com", "role"), (second.Value.Lead.Id, second.Value.Lead.Name, second.Value.Lead.Phone, second.Value.Lead.Email, second.Value.Lead.EmailKind));
    });

    [Fact]
    public Task Somebody_who_said_no_is_never_added_again_unless_they_write_first() => With(async (book, _) =>
    {
        var lead = (await book.Add(app.ProjectId, new("Blocked shop", "places") { Website = "blockedshop.com", Email = "info@blockedshop.com", Phone = "01811111111", Country = "BD" }))!.Value.Lead;
        await book.Block(app.ProjectId, lead, "They asked to stop", whole: true);
        Assert.Null(await book.Add(app.ProjectId, new("Other name", "places") { Email = "sales@blockedshop.com" }));
        Assert.Null(await book.Add(app.ProjectId, new("Other name", "import") { Phone = "+880 1811-111111" }));
        Assert.NotNull(await book.Add(app.ProjectId, new("Blocked shop", "website-form") { Email = "info@blockedshop.com", Consent = new(DateTime.UtcNow, "Please contact me", "form") }));
    });

    [Fact]
    public Task The_program_never_moves_a_lead_back_or_reopens_it() => With(async (book, db) =>
    {
        var lead = (await book.Add(app.ProjectId, new("Moving shop", "manual") { Website = "movingshop.com" }))!.Value.Lead;
        Assert.True(await book.Move(app.ProjectId, lead.Id, Stage.Interested));
        Assert.False(await book.Move(app.ProjectId, lead.Id, Stage.Contacted));
        await db.Database.ExecuteSqlAsync($"insert into lead_messages (id, project_id, lead_id, direction, status, body) values ('m1', {app.ProjectId}, {lead.Id}, 'out', 'queued', 'x')");
        Assert.True(await book.Move(app.ProjectId, lead.Id, Stage.Lost, "Too expensive", "Owner"));
        Assert.Equal("cancelled", await db.Database.SqlQuery<string>($"select status as \"Value\" from lead_messages where id = 'm1'").SingleAsync());
        Assert.False(await book.Move(app.ProjectId, lead.Id, Stage.Won));
        Assert.True(await book.Move(app.ProjectId, lead.Id, Stage.New, null, "Owner"));
        await Assert.ThrowsAsync<Seo.Api.Core.AppError>(() => book.Move("another-project", lead.Id, Stage.Won, null, "Owner"));
    });

    [Fact]
    public Task Pausing_stops_both_halves_and_asks_the_owner_once() => With(async (_, db) =>
    {
        using var scope = app.Services.CreateScope();
        var state = scope.ServiceProvider.GetRequiredService<AutopilotState>();
        await state.SaveProfile(app.ProjectId, new() { Sells = "Teeth", MostNewPerDay = 7 });
        Assert.Equal(7, (await state.Read(app.ProjectId)).Profile.MostNewPerDay);
        Assert.False(await state.Runs(app.ProjectId, Half.Customers));
        await db.Database.ExecuteSqlAsync($"update autopilot set customers_on = true, seo_on = true where project_id = {app.ProjectId}");
        Assert.True(await state.Runs(app.ProjectId, Half.Customers));
        Assert.Contains(await state.Projects(Half.Seo), p => p.Id == app.ProjectId);
        await state.Pause(app.ProjectId, "Many mails came back.");
        await state.Pause(app.ProjectId, "Again.");
        await state.Need(app.ProjectId, Half.System, "paused", "Still paused");
        Assert.False(await state.Runs(app.ProjectId, Half.Customers) || await state.Runs(app.ProjectId, Half.Seo));
        Assert.Equal(1, await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from autopilot_log where project_id = {app.ProjectId} and needs and answered_at is null").SingleAsync());
        await state.Answered(app.ProjectId, "paused");
        Assert.Equal(0, await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from autopilot_log where project_id = {app.ProjectId} and needs and answered_at is null").SingleAsync());
    });
}
