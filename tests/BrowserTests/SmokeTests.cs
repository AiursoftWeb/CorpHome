using System.Text.RegularExpressions;
using Microsoft.Playwright;
using SkiaSharp;
using static Microsoft.Playwright.Assertions;

namespace Aiursoft.CorpHome.Tests.BrowserTests;

[TestClass]
public class SmokeTests : BrowserTestBase
{
    [TestMethod]
    public async Task LoginPageRendersWithLocalAssets()
    {
        const string assetRoot = "/node_modules/@aiursoft/uistack/dist/";
        var css = Page.WaitForResponseAsync(response => new Uri(response.Url).AbsolutePath == assetRoot + "css/app.css");
        var js = Page.WaitForResponseAsync(response => new Uri(response.Url).AbsolutePath == assetRoot + "js/app.js");
        await NavigateAsync("/Account/Login");
        await Expect(Page.Locator("#EmailOrUserName")).ToBeVisibleAsync();
        await Expect(Page.Locator("#Password")).ToBeVisibleAsync();
        foreach (var response in await Task.WhenAll(css, js))
        {
            Assert.IsTrue(response.Ok, $"{response.Url}: HTTP {response.Status}");
        }
    }

    [TestMethod]
    public async Task LocalLoginGrantsAccessToProtectedPage()
    {
        await SignInThroughBrowserAsync();
        await NavigateAsync("/Manage/Index");
        await Expect(Page).ToHaveURLAsync(new Regex("/Manage/Index$", RegexOptions.IgnoreCase));
        await Expect(Page.Locator("h1.h3")).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task AvatarCanBeUploadedAndReplacedThroughTheBrowser()
    {
        await SignInThroughBrowserAsync();
        var changeAvatar = Page.Locator("a[href='/Manage/ChangeAvatar']");
        await changeAvatar.ClickAsync();
        await UploadAndSaveAvatarAsync("first-avatar.png", SKColors.Blue);
        await changeAvatar.ClickAsync();
        await ExpectCurrentAvatarAsync("first-avatar.png");

        await UploadAndSaveAvatarAsync("replacement-avatar.png", SKColors.Red);
        await changeAvatar.ClickAsync();
        await ExpectCurrentAvatarAsync("replacement-avatar.png");
    }

    private async Task SignInThroughBrowserAsync()
    {
        await NavigateAsync("/Manage/Index");
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login\\?", RegexOptions.IgnoreCase));

        var form = Page.Locator("form").Filter(new() { Has = Page.Locator("#EmailOrUserName") });
        await form.Locator("#EmailOrUserName").FillAsync("admin@default.com");
        await form.Locator("#Password").FillAsync("Admin@123456!");
        await form.Locator("button[type=submit]").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Manage/Index(?:\\?.*)?$", RegexOptions.IgnoreCase));
    }

    private async Task UploadAndSaveAvatarAsync(string name, SKColor color)
    {
        using var bitmap = new SKBitmap(32, 32);
        bitmap.Erase(color);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        var avatarPath = $"avatar/{name}";
        var form = Page.Locator("form[action='/Manage/ChangeAvatar']");
        var uploader = form.Locator(".dropify-wrapper");
        await Expect(uploader).ToBeVisibleAsync();

        var upload = await Page.RunAndWaitForResponseAsync(
            () => uploader.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            {
                Name = name,
                MimeType = "image/png",
                Buffer = png.ToArray()
            }),
            response => response.Request.Method == "POST" && new Uri(response.Url).AbsolutePath == "/upload/avatar");
        Assert.IsTrue(upload.Ok, $"Avatar upload returned HTTP {upload.Status}.");
        await Expect(uploader.Locator(".dropify-render img[src^='data:image/png']")).ToBeVisibleAsync();
        await Expect(form.Locator("input[name=AvatarUrl]")).ToHaveValueAsync(avatarPath);

        await form.Locator("button[type=submit]").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Manage(?:/Index)?\\?Message=ChangeAvatarSuccess$", RegexOptions.IgnoreCase));
        await Expect(Page.Locator(".alert-success[role=alert]")).ToBeVisibleAsync();
    }

    private async Task ExpectCurrentAvatarAsync(string name)
    {
        var avatar = Page.Locator($"img.rounded-circle[src$='/download/avatar/{name}?w=256&square=true']");
        await Expect(avatar).ToBeVisibleAsync();
        await Expect(avatar).ToHaveJSPropertyAsync("complete", true);
        Assert.IsTrue(await avatar.EvaluateAsync<int>("img => img.naturalWidth") > 0,
            $"The saved avatar {name} did not load as an image.");
    }

    [TestMethod]
    public async Task AnduinosPageRendersEditionsAndFitsDesktopAndMobile()
    {
        foreach (var (width, height) in new[] { (1440, 900), (390, 844) })
        {
            await Page.SetViewportSizeAsync(width, height);
            await NavigateAsync("/anduinos");

            var overflow = await Page.EvaluateAsync<int>(
                "() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
            Assert.IsLessThanOrEqualTo(1, overflow, $"Horizontal overflow of {overflow}px at {width}x{height}.");

            var editionsSection = Page.Locator("#editions");
            await Expect(editionsSection).ToBeVisibleAsync();

            var proCta = editionsSection.Locator("a[href='https://www.anduinos.com/pro']");
            await Expect(proCta).ToBeVisibleAsync();
            await proCta.ScrollIntoViewIfNeededAsync();

            var buyCta = editionsSection.Locator("a[href='https://licenses.anduinos.com/Buy']");
            await Expect(buyCta).ToBeVisibleAsync();
            await buyCta.ScrollIntoViewIfNeededAsync();

            var buyHit = await buyCta.EvaluateAsync<bool>(@"el => {
                const r = el.getBoundingClientRect();
                const hit = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
                return hit !== null && (hit === el || el.contains(hit));
            }");
            Assert.IsTrue(buyHit, $"Buy Pro CTA was occluded at {width}x{height}.");

            var recTab = Page.Locator("#rec-reqs-tab");
            await recTab.ScrollIntoViewIfNeededAsync();
            await recTab.ClickAsync();
            await recTab.ClickAsync();
            await Expect(Page.Locator("#recReqs")).ToBeVisibleAsync();

            var minTab = Page.Locator("#min-reqs-tab");
            await minTab.ClickAsync();
            await minTab.ClickAsync();
            await Expect(Page.Locator("#minReqs")).ToBeVisibleAsync();
        }
    }

    [TestMethod]
    public async Task KnowUsAndMobileNavbarRenderCleanlyWithoutOverflow()
    {
        await Page.SetViewportSizeAsync(1440, 900);
        await NavigateAsync("/know-us");
        var desktopOverflow = await Page.EvaluateAsync<int>(
            "() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.IsLessThanOrEqualTo(1, desktopOverflow, $"Desktop overflow of {desktopOverflow}px on /know-us.");
        await Expect(Page.Locator("#corporate-info")).ToBeVisibleAsync();
        await Expect(Page.Locator("#marketingNavbarMain")).ToBeVisibleAsync();

        await Page.SetViewportSizeAsync(390, 844);
        await NavigateAsync("/know-us");
        var mobileOverflow = await Page.EvaluateAsync<int>(
            "() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.IsLessThanOrEqualTo(1, mobileOverflow, $"Mobile overflow of {mobileOverflow}px on /know-us.");

        var toggler = Page.Locator("button.navbar-toggler");
        await Expect(toggler).ToBeVisibleAsync();
        await Expect(Page.Locator("#marketingNavbarMain")).Not.ToBeVisibleAsync();

        await toggler.ClickAsync();
        await Expect(Page.Locator("#marketingNavbarMain")).ToHaveClassAsync(new Regex(@"\bshow\b"));
        var navContact = Page.Locator("#marketingNavbarMain a[href='/contact'], #marketingNavbarMain a[href='/Home/Contact']").First;
        await Expect(navContact).ToBeVisibleAsync();
        var contactHit = await navContact.EvaluateAsync<bool>(@"el => {
            const r = el.getBoundingClientRect();
            const hit = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
            return hit !== null && (hit === el || el.contains(hit));
        }");
        Assert.IsTrue(contactHit, "Mobile navbar Contact CTA was occluded after expanding menu.");
    }

    [TestMethod]
    public async Task ContactFormSolvesChallengeAndSubmitsOnDesktopAndMobile()
    {
        foreach (var (width, height) in new[] { (1440, 900), (390, 844) })
        {
            await Page.SetViewportSizeAsync(width, height);
            await NavigateAsync("/contact");

            var overflow = await Page.EvaluateAsync<int>(
                "() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
            Assert.IsLessThanOrEqualTo(1, overflow, $"Horizontal overflow of {overflow}px on /contact at {width}x{height}.");

            await Page.Locator("#FirstName").FillAsync("Alex");
            await Page.Locator("#LastName").FillAsync("Chen");
            await Page.Locator("#Email").FillAsync($"alex-{width}@example.invalid");
            await Page.Locator("#ConsumeOpenSource").SelectOptionAsync("AnduinOS Pro Volume Licensing");
            await Page.Locator("#ServicesProvided").FillAsync("Looking to purchase 50 Pro seats with corporate invoicing.");
            await Page.Locator("#AgreeToPrivacy").CheckAsync();

            var submitBtn = Page.Locator("#contact-submit-btn");
            await submitBtn.ScrollIntoViewIfNeededAsync();
            await submitBtn.ClickAsync();

            await Expect(Page).ToHaveURLAsync(new Regex("/Home/ContactSuccess$", RegexOptions.IgnoreCase));
        }
    }

    private async Task NavigateAsync(string path)
    {
        var response = await Page.GotoAsync(path);
        Assert.IsNotNull(response);
        Assert.IsTrue(response.Ok, $"{path}: HTTP {response.Status}");
    }
}
