namespace Aiursoft.CorpHome.Tests.IntegrationTests;

[TestClass]
public class FrontendResourcesTests : TestBase
{
    [TestMethod]
    [DataRow("css/app.css", "text/css")]
    [DataRow("js/app.js", "text/javascript")]
    [DataRow("fonts/poppins-latin-400-normal.woff2", "font/woff2")]
    [DataRow("img/flags/cn.png", "image/png")]
    public async Task ServesApplicationUiStackAssets(string path, string contentType)
    {
        var response = await Http.GetAsync($"/node_modules/@aiursoft/uistack/dist/{path}");
        response.EnsureSuccessStatusCode();
        Assert.AreEqual(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(0, (await response.Content.ReadAsByteArrayAsync()).Length);
    }

    [TestMethod]
    public async Task ServesWellKnownSecurityTxt()
    {
        var response = await Http.GetAsync("/.well-known/security.txt");
        response.EnsureSuccessStatusCode();
        Assert.AreEqual("text/plain", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Contact: https://www.aiursoft.com/Home/Contact", body);
        Assert.Contains("Contact: mailto:leadership@aiursoft.com", body);
        Assert.Contains("Canonical: https://www.aiursoft.com/.well-known/security.txt", body);
        Assert.Contains("Expires:", body);
        Assert.Contains("does NOT operate a paid bug bounty program", body);
    }

    [TestMethod]
    [DataRow("uploader.js")]
    [DataRow("clickable-row.js")]
    [DataRow("auto-submit.js")]
    [DataRow("file-upload.js")]
    [DataRow("jobs.js")]
    [DataRow("delete-account.js")]
    [DataRow("system.js")]
    public async Task ServesExternalizedApplicationScripts(string scriptName)
    {
        var response = await Http.GetAsync($"/scripts/{scriptName}");
        response.EnsureSuccessStatusCode();
        Assert.AreEqual("text/javascript", response.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(0, (await response.Content.ReadAsByteArrayAsync()).Length);
    }
}
