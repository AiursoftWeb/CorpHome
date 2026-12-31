using System.Net;

namespace Aiursoft.CorpHome.Tests.IntegrationTests;

[TestClass]
public class HomeControllerTests : TestBase
{
    [TestMethod]
    public async Task GetIndex()
    {
        var url = "/";
        var response = await Http.GetAsync(url);
        response.EnsureSuccessStatusCode();
    }

    [TestMethod]
    public async Task GetIndexHeroHeadlineLocalizedWithProperWordOrder()
    {
        using var zhRequest = new HttpRequestMessage(HttpMethod.Get, "/");
        zhRequest.Headers.Add("Cookie", ".AspNetCore.Culture=c=zh-CN|uic=zh-CN");
        var zhResponse = await Http.SendAsync(zhRequest);
        zhResponse.EnsureSuccessStatusCode();
        var zhHtml = WebUtility.HtmlDecode(await zhResponse.Content.ReadAsStringAsync());
        Assert.Contains("用开源基础设施构建坚如磐石的企业<span class=\"text-primary\">基础架构</span>。", zhHtml);

        using var jaRequest = new HttpRequestMessage(HttpMethod.Get, "/");
        jaRequest.Headers.Add("Cookie", ".AspNetCore.Culture=c=ja-JP|uic=ja-JP");
        var jaResponse = await Http.SendAsync(jaRequest);
        jaResponse.EnsureSuccessStatusCode();
        var jaHtml = WebUtility.HtmlDecode(await jaResponse.Content.ReadAsStringAsync());
        Assert.Contains("オープンソースインフラストラクチャで堅牢なエンタープライズ<span class=\"text-primary\">基盤</span>を構築します。", jaHtml);
    }

    [TestMethod]
    public async Task GetContactLocalizedInChinese()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/Home/Contact");
        request.Headers.Add("Cookie", ".AspNetCore.Culture=c=zh-CN|uic=zh-CN");
        var response = await Http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("联系我们", html);
        Assert.Contains("请填写下方表单，我们的团队将尽快与您联系。", html);
        Assert.Contains("1-49 名员工", html);
        Assert.Contains("提交", html);
    }

    [TestMethod]
    public async Task GetContactSupportsShortRouteAndShowsLegalLinks()
    {
        foreach (var path in new[] { "/contact", "/contact.html", "/Home/Contact" })
        {
            var response = await Http.GetAsync(path);
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("href=\"/terms\"", html);
            Assert.Contains("href=\"/privacy\"", html);
            Assert.Contains("target=\"_blank\" rel=\"noopener noreferrer\"", html);
            Assert.Contains("https://licenses.anduinos.com/Buy", html);
            Assert.Contains("https://licenses.anduinos.com/MySupport", html);
            Assert.Contains("data-challenge-salt=", html);
            Assert.DoesNotContain("get-captcha-image", html);
        }
    }

    [TestMethod]
    public async Task GetChopInsightCaseStudy()
    {
        var response = await Http.GetAsync("/case-study/chopinsight");
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("ChopInsight builds an AI-ready research platform", html);
        Assert.Contains("The challenge", html);
        Assert.Contains("The solution", html);
        Assert.Contains("The results", html);
    }

    [TestMethod]
    public async Task GetPrivacyIncludesPublicWebsiteAiAndCloudflareDisclosures()
    {
        var response = await Http.GetAsync("/privacy");
        response.EnsureSuccessStatusCode();

        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("Public Websites & Optional AI Assistants:", html);
        Assert.Contains("Cloudflare, Inc.:", html);
        Assert.Contains("https://www.anduinos.com/privacy.html", html);
        Assert.Contains("<!--email_off--><a href=\"mailto:privacy@aiursoft.com\">privacy@aiursoft.com</a><!--/email_off-->", html);
    }

    [TestMethod]
    public async Task GetAnduinosIncludesCurrentReleasesProTierAndCorporateBilling()
    {
        var response = await Http.GetAsync("/anduinos");
        response.EnsureSuccessStatusCode();

        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("AnduinOS 2.0 LTS", html);
        Assert.Contains("2.1", html);
        Assert.DoesNotContain("v2.0.2", html);
        Assert.DoesNotContain("2.54 GB", html);
        Assert.DoesNotContain("float-in", html);
        Assert.Contains("https://www.anduinos.com/pro", html);
        Assert.Contains("https://www.anduinos.com/pro/offline-update-package", html);
        Assert.DoesNotContain("https://www.anduinos.com/offline-updates", html);
        Assert.Contains("https://licenses.anduinos.com/Buy", html);
        Assert.Contains("LUKS2", html);
        Assert.Contains("AOS_RECOVERY", html);
        Assert.Contains(".atgz", html);
        Assert.Contains("AIURSOFT LIMITED", html);
    }

    [TestMethod]
    public async Task GetKnowUsHasCompleteStoryNoPlaceholderAvatarAndCleanNavbar()
    {
        var response = await Http.GetAsync("/know-us");
        response.EnsureSuccessStatusCode();

        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("Our Story", html);
        Assert.Contains("In 2024, we launched AnduinOS", html);
        Assert.DoesNotContain("In 2025, we launched AnduinOS", html);
        Assert.Contains("Values & Craft", html);
        Assert.Contains("Corporate Information", html);
        Assert.DoesNotContain("Chapter 1", html);
        Assert.DoesNotContain("anduin.jpg", html);
        Assert.DoesNotContain("dvorak.jpg", html);
        Assert.Contains("navbar-toggler", html);
        Assert.Contains("https://apkg.aiursoft.com", html);
        Assert.DoesNotContain("https://employee.aiursoft.com", html);
        Assert.DoesNotContain("https://kanban.aiursoft.com", html);
    }

    [TestMethod]
    public async Task GetKnowUsAndContactFullyLocalizedInChinese()
    {
        using var knowUsReq = new HttpRequestMessage(HttpMethod.Get, "/know-us");
        knowUsReq.Headers.Add("Cookie", ".AspNetCore.Culture=c=zh-CN|uic=zh-CN");
        var knowUsResp = await Http.SendAsync(knowUsReq);
        knowUsResp.EnsureSuccessStatusCode();
        var knowUsHtml = WebUtility.HtmlDecode(await knowUsResp.Content.ReadAsStringAsync());
        Assert.Contains("我们的故事", knowUsHtml);
        Assert.Contains("2024 年，我们发布了 AnduinOS", knowUsHtml);
        Assert.Contains("公司信息", knowUsHtml);
        Assert.Contains("开源项目", knowUsHtml);

        using var contactReq = new HttpRequestMessage(HttpMethod.Get, "/contact");
        contactReq.Headers.Add("Cookie", ".AspNetCore.Culture=c=zh-CN|uic=zh-CN");
        var contactResp = await Http.SendAsync(contactReq);
        contactResp.EnsureSuccessStatusCode();
        var contactHtml = WebUtility.HtmlDecode(await contactResp.Content.ReadAsStringAsync());
        Assert.Contains("中国大陆支持人民币对公结算并开具增值税发票（苏州艾软科技有限公司）。", contactHtml);
        Assert.Contains("采用隐私优先的反垃圾验证，无需拼图验证码。", contactHtml);
    }

    [TestMethod]
    public async Task GetSubstratumUsesConsistentCurrencyAndAccuratePlans()
    {
        using var zhReq = new HttpRequestMessage(HttpMethod.Get, "/Home/Substratum");
        zhReq.Headers.Add("Cookie", ".AspNetCore.Culture=c=zh-CN|uic=zh-CN");
        var zhResp = await Http.SendAsync(zhReq);
        zhResp.EnsureSuccessStatusCode();
        var zhHtml = WebUtility.HtmlDecode(await zhResp.Content.ReadAsStringAsync());
        Assert.Contains("¥15", zhHtml);
        Assert.Contains("¥23", zhHtml);
        Assert.Contains("¥39", zhHtml);
        Assert.DoesNotContain("$2.49", zhHtml);
        Assert.DoesNotContain("$3.99", zhHtml);
        Assert.DoesNotContain("$6.49", zhHtml);
        Assert.Contains("包含 Core 版的全部功能", zhHtml);
        Assert.DoesNotContain("Includes everything in Starter", zhHtml);
        Assert.Contains("GitLab, Ollama 网关", zhHtml);
    }
}
