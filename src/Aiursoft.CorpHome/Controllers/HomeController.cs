using Aiursoft.CorpHome.Configuration;
using Aiursoft.CorpHome.Entities;
using Aiursoft.CorpHome.Models.HomeViewModels;
using Aiursoft.CorpHome.Services;
using Aiursoft.WebTools.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Aiursoft.CorpHome.Controllers;

[LimitPerMin]
public class HomeController(
    TemplateDbContext dbContext,
    IContactChallengeService challengeService,
    GlobalSettingsService globalSettings,
    IStringLocalizer<HomeController> localizer) : Controller
{
    public async Task<IActionResult> Index()
    {
        var baiduKey = await globalSettings.GetSettingValueAsync(SettingsMap.BaiduKey);
        var model = new IndexViewModel
        {
            BaiduKey= baiduKey
        };
        return this.SimpleView(model);
    }

    public IActionResult Substratum()
    {
        return this.SimpleView(new SubstratumViewModel());
    }

    [Route("/know-us")]
    [Route("/know-us.html")]
    public IActionResult KnowUs()
    {
        return this.SimpleView(new KnowUsViewModel());
    }

    [Route("/case-study/chopinsight")]
    [Route("/case-study/chopinsight.html")]
    public IActionResult ChopInsight()
    {
        return this.SimpleView(new ChopInsightViewModel());
    }

    [Route("/case-study/egret")]
    [Route("/case-study/egret.html")]
    public IActionResult Egret()
    {
        return this.SimpleView(new EgretViewModel());
    }

    [Route("/anduinos")]
    [Route("/anduinos.html")]
    public IActionResult Anduinos()
    {
        return this.SimpleView(new AnduinosViewModel());
    }

    [Route("/terms")]
    [Route("/terms.html")]
    public IActionResult Terms()
    {
        return this.SimpleView(new TermsViewModel());
    }

    [Route("/privacy")]
    [Route("/privacy.html")]
    public IActionResult Privacy()
    {
        return this.SimpleView(new PrivacyViewModel());
    }

    [HttpGet("/contact")]
    [HttpGet("/contact.html")]
    [HttpGet("/Home/Contact")]
    public IActionResult Contact()
    {
        var model = new ContactViewModel();
        PopulateChallenge(model);
        return this.SimpleView(model);
    }

    [HttpPost("/contact")]
    [HttpPost("/contact.html")]
    [HttpPost("/Home/Contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactViewModel model)
    {
        if (!challengeService.Validate(model.ChallengeToken, model.ChallengeSolution, model.Website))
        {
            ModelState.AddModelError(string.Empty, localizer["Spam verification could not be completed. Please try submitting again."]);
        }

        if (!model.AgreeToPrivacy)
        {
            ModelState.AddModelError(nameof(model.AgreeToPrivacy), localizer["You must agree to the Terms of Service and Privacy Policy to submit this form."]);
        }

        if (!ModelState.IsValid)
        {
            PopulateChallenge(model);
            return this.SimpleView(model);
        }

        var contact = new Contact
        {
            OrganizationSize = model.OrganizationSize?.Trim() ?? string.Empty,
            ConsumeOpenSource = model.ConsumeOpenSource.Trim(),
            ServicesProvided = model.ServicesProvided.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Company = model.Company?.Trim() ?? string.Empty,
            JobTitle = model.JobTitle?.Trim() ?? string.Empty,
            Email = model.Email.Trim(),
            AgreeToInformation = model.AgreeToInformation,
            AgreeToPrivacy = model.AgreeToPrivacy,
            AlertCenterReportId = Guid.NewGuid()
        };

        dbContext.Contacts.Add(contact);
        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(ContactSuccess));
    }

    private void PopulateChallenge(ContactViewModel model)
    {
        var challenge = challengeService.CreateChallenge();
        model.ChallengeSalt = challenge.Salt;
        model.ChallengeDifficulty = challenge.Difficulty;
        model.ChallengeToken = challenge.Token;
        model.ChallengeSolution = string.Empty;
    }

    public IActionResult ContactSuccess()
    {
        return this.SimpleView(new ContactSuccessViewModel());
    }
}
