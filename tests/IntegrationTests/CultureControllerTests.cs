using System.Net;

namespace Aiursoft.CorpHome.Tests.IntegrationTests;

[TestClass]
public class CultureControllerTests : TestBase
{
    [TestMethod]
    public async Task SetCulture()
    {
        var url = "/Culture/Set?culture=en&returnUrl=/";
        var response = await Http.GetAsync(url);
        
        // Assert
        Assert.AreEqual(HttpStatusCode.Found, response.StatusCode);
    }

    [TestMethod]
    public async Task SetCultureEmpty()
    {
        var url = "/Culture/Set?culture=&returnUrl=/";
        var response = await Http.GetAsync(url);
        
        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task SetCultureNonLocalReturn()
    {
        var url = "/Culture/Set?culture=en&returnUrl=https://google.com";
        var response = await Http.GetAsync(url);
        
        // Assert
        Assert.AreEqual(HttpStatusCode.Found, response.StatusCode);
        Assert.AreEqual("/", response.Headers.Location?.OriginalString);
    }

    [TestMethod]
    [DataRow("zh-CN")]
    public async Task SimplifiedChineseUsesSuzhouCompanyBrand(string culture)
    {
        var cultureResponse = await Http.GetAsync($"/Culture/Set?culture={culture}&returnUrl=/");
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
        var cultureResponse = await Http.GetAsync($"/Culture/Set?culture={culture}&returnUrl=/");
        Assert.AreEqual(HttpStatusCode.Found, cultureResponse.StatusCode);

        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("Aiursoft Corporation", html);
        Assert.DoesNotContain("苏州艾软科技有限公司", html);
    }

    [TestMethod]
    public async Task KnowUsShowsOnlyDomesticEntityForSimplifiedChinese()
    {
        var cultureResponse = await Http.GetAsync("/Culture/Set?culture=zh-CN&returnUrl=/know-us");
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
        var cultureResponse = await Http.GetAsync($"/Culture/Set?culture={culture}&returnUrl=/know-us");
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
        var response = await Http.GetAsync($"/Culture/Set?culture={Uri.EscapeDataString(culture)}&returnUrl=/");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }

}
