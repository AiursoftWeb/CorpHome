using System.Net;

namespace Aiursoft.CorpHome.Tests.IntegrationTests;

[TestClass]
public class CultureControllerTests : TestBase
{
    private Task<HttpResponseMessage> PostSetCultureAsync(string culture, string returnUrl = "/") =>
        Http.PostAsync("/Culture/Set", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["culture"] = culture,
            ["returnUrl"] = returnUrl
        }));

    [TestMethod]
    public async Task SetCultureGetIsRejectedWithMethodNotAllowed()
    {
        var response = await Http.GetAsync("/Culture/Set?culture=en&returnUrl=/");

        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }

    [TestMethod]
    public async Task SetCulture()
    {
        var response = await PostSetCultureAsync("en");

        Assert.AreEqual(HttpStatusCode.Found, response.StatusCode);
        Assert.IsTrue(response.Headers.TryGetValues("Set-Cookie", out var cookies) &&
                      cookies.Any(c => c.Contains(".AspNetCore.Culture")));
    }

    [TestMethod]
    public async Task SetCultureEmpty()
    {
        var response = await PostSetCultureAsync(string.Empty);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task SetCultureNonLocalReturn()
    {
        var response = await PostSetCultureAsync("en", "https://google.com");

        Assert.AreEqual(HttpStatusCode.Found, response.StatusCode);
        Assert.AreEqual("/", response.Headers.Location?.OriginalString);
    }

    [TestMethod]
    [DataRow("zh-CN")]
    public async Task SimplifiedChineseUsesSuzhouCompanyBrand(string culture)
    {
        var cultureResponse = await PostSetCultureAsync(culture);
        Assert.AreEqual(HttpStatusCode.Found, cultureResponse.StatusCode);

        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("苏州艾软科技有限公司", html);
    }

    [TestMethod]
    [DataRow("en-GB")]
    [DataRow("de-DE")]
    [DataRow("zh-HK")]
    [DataRow("zh-TW")]
    public async Task NonChineseCulturesUseInternationalBrand(string culture)
    {
        var cultureResponse = await PostSetCultureAsync(culture);
        Assert.AreEqual(HttpStatusCode.Found, cultureResponse.StatusCode);

        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("AIURSOFT LIMITED", html);
        Assert.DoesNotContain("苏州艾软科技有限公司", html);
    }

    [TestMethod]
    public async Task KnowUsShowsOnlyDomesticEntityForSimplifiedChinese()
    {
        var cultureResponse = await PostSetCultureAsync("zh-CN", "/know-us");
        Assert.AreEqual(HttpStatusCode.Found, cultureResponse.StatusCode);

        var response = await Http.GetAsync("/know-us");
        response.EnsureSuccessStatusCode();
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("苏州艾软科技有限公司", html);
        Assert.Contains("91320594MAEKJK0L03", html);
        Assert.Contains("dvorak@aiursoft.com", html);
        Assert.DoesNotContain("AIURSOFT LIMITED", html);
        Assert.DoesNotContain("79541265", html);
        Assert.DoesNotContain("GLENEALY TOWER", html);
        Assert.DoesNotContain("Chapter 1", html);
        Assert.DoesNotContain("第一章", html);
    }

    [TestMethod]
    [DataRow("en-US")]
    [DataRow("en-GB")]
    [DataRow("pl-PL")]
    [DataRow("fr-FR")]
    [DataRow("de-DE")]
    [DataRow("zh-HK")]
    [DataRow("zh-TW")]
    public async Task KnowUsShowsOnlyGlobalEntityForNonSimplifiedChinese(string culture)
    {
        var cultureResponse = await PostSetCultureAsync(culture, "/know-us");
        Assert.AreEqual(HttpStatusCode.Found, cultureResponse.StatusCode);

        var response = await Http.GetAsync("/know-us");
        response.EnsureSuccessStatusCode();
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("AIURSOFT LIMITED", html);
        Assert.Contains("79541265", html);
        Assert.Contains("leadership@aiursoft.com", html);
        Assert.DoesNotContain("苏州艾软科技有限公司", html);
        Assert.DoesNotContain("Suzhou Aiursoft Technology", html);
        Assert.DoesNotContain("91320594MAEKJK0L03", html);
        Assert.DoesNotContain("陈柏楠", html);
        Assert.DoesNotContain("18826467886", html);
        Assert.DoesNotContain("Chapter 1", html);
    }

    [TestMethod]
    [DataRow("zh-CN&returnUrl=/Tips/Detail/8")]
    [DataRow("not/a/culture")]
    public async Task SetCultureInvalid(string culture)
    {
        var response = await PostSetCultureAsync(culture);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }

    [TestMethod]
    public async Task RobotsTxtDisallowsCultureSet()
    {
        var response = await Http.GetAsync("/robots.txt");
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync();

        Assert.Contains("User-agent: *", text);
        Assert.Contains("Disallow: /Culture/", text);
    }

    [TestMethod]
    public async Task PagesDoNotEmitCrawlableCultureSetLinks()
    {
        var homeResponse = await Http.GetAsync("/");
        homeResponse.EnsureSuccessStatusCode();
        var homeHtml = await homeResponse.Content.ReadAsStringAsync();
        Assert.IsFalse(homeHtml.Contains("href=\"/Culture/Set", StringComparison.OrdinalIgnoreCase),
            "Home page must not contain crawlable GET links to /Culture/Set.");
        Assert.Contains("action=\"/Culture/Set", homeHtml);
    }
}
