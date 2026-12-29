using System.Net;
using System.Text.RegularExpressions;
using Aiursoft.AlertCenter.SDK.Models;
using Aiursoft.CorpHome.Configuration;
using Aiursoft.CorpHome.Entities;
using Aiursoft.CorpHome.InMemory;
using Aiursoft.CorpHome.Services;
using Aiursoft.CorpHome.Services.ContactAlerts;
using Aiursoft.DbTools;
using Aiursoft.WebTools.Abstractions.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Aiursoft.WebTools.Extends;

namespace Aiursoft.CorpHome.Tests.IntegrationTests;

[TestClass]
public class ContactSubmissionTests : TestBase
{
    [TestInitialize]
    public override async Task CreateServer()
    {
        using var reservation = new TestPortReservation();
        Http.BaseAddress = new Uri($"http://localhost:{reservation.Port}");
        Server = await AppAsync<ContactSubmissionStartup>([], port: reservation.Port);
        try
        {
            reservation.ConfigureServer(Server);
            await Server.UpdateDbAsync<TemplateDbContext>();
            await Server.SeedAsync();
            await Server.StartAsync();
        }
        catch
        {
            Server.Dispose();
            Server = null;
            throw;
        }
    }

    [TestCleanup]
    public override async Task CleanServer()
    {
        try
        {
            await base.CleanServer();
        }
        finally
        {
            Http.Dispose();
        }
    }

    [TestMethod]
    public async Task ValidSubmissionPersistsPendingReportWithoutCallingAlertCenter()
    {
        using var scope = Server!.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<GlobalSettingsService>()
            .UpdateSettingAsync(SettingsMap.AlertCenterEnabled, "True");
        using var response = await PostForm("/Home/Contact", await ValidFormWithSolvedChallengeAsync());
        AssertRedirect(response, "/Home/ContactSuccess");

        var db = scope.ServiceProvider.GetRequiredService<TemplateDbContext>();
        var contact = await db.Contacts.AsNoTracking().SingleAsync();
        Assert.AreEqual("form-test@example.invalid", contact.Email);
        Assert.AreEqual("AnduinOS Enterprise / OEM", contact.ConsumeOpenSource);
        Assert.IsNotNull(contact.AlertCenterReportId);
        Assert.AreNotEqual(Guid.Empty, contact.AlertCenterReportId.Value);
        Assert.IsNull(contact.AlertCenterReportedAtUtc);
        Assert.AreEqual(0, GetService<UnexpectedIncidentClient>().Calls);
    }

    [TestMethod]
    public async Task ValidSubmissionAllowsOptionalCompanyJobTitleAndOrgSizeToBeOmitted()
    {
        var form = await ValidFormWithSolvedChallengeAsync();
        form.Remove("Company");
        form.Remove("JobTitle");
        form.Remove("OrganizationSize");

        using var response = await PostForm("/Home/Contact", form);
        AssertRedirect(response, "/Home/ContactSuccess");

        using var scope = Server!.Services.CreateScope();
        var contact = await scope.ServiceProvider.GetRequiredService<TemplateDbContext>().Contacts.AsNoTracking().SingleAsync();
        Assert.AreEqual(string.Empty, contact.Company);
        Assert.AreEqual(string.Empty, contact.JobTitle);
        Assert.AreEqual(string.Empty, contact.OrganizationSize);
    }

    [TestMethod]
    [DataRow("challenge")]
    [DataRow("honeypot")]
    [DataRow("privacy")]
    [DataRow("model-state")]
    public async Task InvalidSubmissionDoesNotPersistOrQueueContact(string invalidField)
    {
        var form = await ValidFormWithSolvedChallengeAsync();
        switch (invalidField)
        {
            case "challenge": form["ChallengeSolution"] = "invalid-solution"; break;
            case "honeypot": form["Website"] = "https://spam.example"; break;
            case "privacy": form["AgreeToPrivacy"] = "false"; break;
            case "model-state": form["Email"] = "not-an-email"; break;
        }

        using var response = await PostForm("/Home/Contact", form);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var scope = Server!.Services.CreateScope();
        Assert.AreEqual(0, await scope.ServiceProvider.GetRequiredService<TemplateDbContext>().Contacts.CountAsync());
        Assert.AreEqual(0, GetService<UnexpectedIncidentClient>().Calls);
    }

    [TestMethod]
    public async Task ReplayingSameChallengeTokenIsRejected()
    {
        var form = await ValidFormWithSolvedChallengeAsync();
        using var firstResponse = await PostForm("/Home/Contact", form);
        AssertRedirect(firstResponse, "/Home/ContactSuccess");

        using var replayResponse = await PostForm("/Home/Contact", form);
        Assert.AreEqual(HttpStatusCode.OK, replayResponse.StatusCode);

        using var scope = Server!.Services.CreateScope();
        Assert.AreEqual(1, await scope.ServiceProvider.GetRequiredService<TemplateDbContext>().Contacts.CountAsync());
    }

    [TestMethod]
    public async Task ReturningCustomerCanSubmitAnotherInquiryWithDifferentInformationConsent()
    {
        var first = await ValidFormWithSolvedChallengeAsync();
        var second = await ValidFormWithSolvedChallengeAsync();
        second.Remove("AgreeToInformation");
        second["ServicesProvided"] = "Training for our team";

        using var firstResponse = await PostForm("/Home/Contact", first);
        AssertRedirect(firstResponse, "/Home/ContactSuccess");
        using var secondResponse = await PostForm("/Home/Contact", second);
        AssertRedirect(secondResponse, "/Home/ContactSuccess");

        using var scope = Server!.Services.CreateScope();
        var contacts = await scope.ServiceProvider.GetRequiredService<TemplateDbContext>().Contacts.AsNoTracking()
            .Where(contact => contact.Email == first["Email"]).OrderBy(contact => contact.Id).ToListAsync();
        Assert.HasCount(2, contacts);
        Assert.AreEqual(first["ServicesProvided"], contacts[0].ServicesProvided);
        Assert.IsTrue(contacts[0].AgreeToInformation);
        Assert.AreEqual(second["ServicesProvided"], contacts[1].ServicesProvided);
        Assert.IsFalse(contacts[1].AgreeToInformation);
        Assert.IsTrue(contacts.All(contact => contact.AgreeToPrivacy && contact.AlertCenterReportId.HasValue));
        Assert.AreNotEqual(contacts[0].AlertCenterReportId, contacts[1].AlertCenterReportId);
    }

    private async Task<Dictionary<string, string>> ValidFormWithSolvedChallengeAsync()
    {
        var getResponse = await Http.GetAsync("/Home/Contact");
        getResponse.EnsureSuccessStatusCode();
        var html = await getResponse.Content.ReadAsStringAsync();

        var salt = Regex.Match(html, @"data-challenge-salt=""([^""]+)""").Groups[1].Value;
        var difficulty = int.Parse(Regex.Match(html, @"data-challenge-difficulty=""(\d+)""").Groups[1].Value);
        var token = WebUtility.HtmlDecode(Regex.Match(html, @"name=""ChallengeToken""[^>]*value=""([^""]+)""").Groups[1].Value);
        var solution = ContactChallengeService.Solve(salt, difficulty);

        return new Dictionary<string, string>
        {
            ["OrganizationSize"] = "1-49",
            ["ConsumeOpenSource"] = "AnduinOS Enterprise / OEM",
            ["ServicesProvided"] = "We want to evaluate 50 AnduinOS Pro licenses.",
            ["FirstName"] = "Form",
            ["LastName"] = "Test",
            ["Company"] = "Example",
            ["JobTitle"] = "IT Manager",
            ["Email"] = "form-test@example.invalid",
            ["AgreeToInformation"] = "true",
            ["AgreeToPrivacy"] = "true",
            ["ChallengeToken"] = token,
            ["ChallengeSolution"] = solution,
            ["Website"] = string.Empty
        };
    }

    public sealed class ContactSubmissionStartup : Startup, IWebStartup
    {
        public new void ConfigureServices(IConfiguration configuration, IWebHostEnvironment environment, IServiceCollection services)
        {
            base.ConfigureServices(configuration, environment, services);
            var databaseName = Guid.NewGuid().ToString();
            services.RemoveAll<DbContextOptions<InMemoryContext>>();
            services.AddDbContext<InMemoryContext>(options => options.UseInMemoryDatabase(databaseName));
            services.AddSingleton<UnexpectedIncidentClient>();
            services.Replace(ServiceDescriptor.Singleton<IContactIncidentClient>(provider =>
                provider.GetRequiredService<UnexpectedIncidentClient>()));
        }
    }

    private sealed class UnexpectedIncidentClient : IContactIncidentClient
    {
        public Task MitigateAsync(Guid incidentId) => throw new InvalidOperationException("Unexpected mitigation.");

        public int Calls { get; private set; }

        public Task<CreateIncidentResponse> CreateAsync(CreateIncidentRequest request)
        {
            Calls++;
            throw new InvalidOperationException("A form submission must not depend on AlertCenter availability.");
        }
    }
}
