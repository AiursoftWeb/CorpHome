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
        Assert.Contains("Paddle (Paddle.com Market Limited and affiliated entities):", html);
        Assert.Contains("https://www.paddle.com/legal/privacy", html);
        Assert.Contains("Vultr & VoxiHost:", html);
        Assert.Contains("Cloudflare, Inc.:", html);
        Assert.Contains("https://www.anduinos.com/privacy.html", html);
        Assert.DoesNotContain("Stripe", html);
        Assert.DoesNotContain("S1 Core", html);
    }

    [TestMethod]
    public async Task GetTermsReflectsPaddleAndEnterpriseBillingWithoutStripe()
    {
        foreach (var culture in new[] { "en-US", "zh-CN", "fr-FR", "de-DE" })
        {
            using var termsRequest = new HttpRequestMessage(HttpMethod.Get, "/terms");
            termsRequest.Headers.Add("Cookie", $".AspNetCore.Culture=c={culture}|uic={culture}");
            var termsResponse = await Http.SendAsync(termsRequest);
            termsResponse.EnsureSuccessStatusCode();
            var termsHtml = WebUtility.HtmlDecode(await termsResponse.Content.ReadAsStringAsync());
            Assert.Contains("Paddle", termsHtml);
            Assert.Contains("https://www.anduinos.com/terms.html", termsHtml);
            Assert.Contains("https://www.anduinos.com/refund.html", termsHtml);
            Assert.Contains("https://paddle.net/", termsHtml);
            Assert.DoesNotContain("Stripe", termsHtml);
            Assert.DoesNotContain("Aiursoft Billing Dashboard", termsHtml);

            using var privacyRequest = new HttpRequestMessage(HttpMethod.Get, "/privacy");
            privacyRequest.Headers.Add("Cookie", $".AspNetCore.Culture=c={culture}|uic={culture}");
            var privacyResponse = await Http.SendAsync(privacyRequest);
            privacyResponse.EnsureSuccessStatusCode();
            var privacyHtml = WebUtility.HtmlDecode(await privacyResponse.Content.ReadAsStringAsync());
            Assert.Contains("Paddle", privacyHtml);
            Assert.Contains("Vultr", privacyHtml);
            Assert.Contains("VoxiHost", privacyHtml);
            Assert.DoesNotContain("Stripe", privacyHtml);
        }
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
        Assert.Contains("https://licenses.anduinos.com/Buy", html);
        Assert.Contains("LUKS2", html);
        Assert.Contains("AOS_RECOVERY", html);
        Assert.Contains(".atgz", html);
        Assert.Contains("AIURSOFT LIMITED", html);
    }
}
