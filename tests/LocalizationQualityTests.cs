using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Aiursoft.CorpHome.Tests;

[TestClass]
public class LocalizationQualityTests
{
    private static readonly string[] CheckedHtmlTags =
    [
        "<span", "</span>", "<a ", "</a>", "<strong", "</strong>", "<code", "</code>"
    ];

    private static readonly Regex PlaceholderRegex = new(@"\{\d+\}", RegexOptions.Compiled);
    private static readonly Regex KanaRegex = new(@"[\u3040-\u30ff]", RegexOptions.Compiled);
    private static readonly Regex HangulRegex = new(@"[\uac00-\ud7af\u1100-\u11ff\u3130-\u318f]", RegexOptions.Compiled);
    private static readonly Regex CjkRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);
    private static readonly Regex CjkRunRegex = new(@"[\u4e00-\u9fff]+", RegexOptions.Compiled);
    private static readonly Regex CyrillicRegex = new(@"[\u0400-\u04ff]", RegexOptions.Compiled);
    private static readonly Regex ArabicRegex = new(@"[\u0600-\u06ff]", RegexOptions.Compiled);
    private static readonly Regex ThaiRegex = new(@"[\u0e00-\u0e7f]", RegexOptions.Compiled);
    private static readonly Regex DevanagariRegex = new(@"[\u0900-\u097f]", RegexOptions.Compiled);
    private static readonly Regex GreekRegex = new(@"[\u0370-\u03ff]", RegexOptions.Compiled);
    private static readonly Regex SimplifiedOnlyForJaRegex = new(@"[们这为从个时发对说还给进让无经种题该应驱软网码证统备设启检认闭仅虽并录盘变换]", RegexOptions.Compiled);
    private static readonly Regex SimplifiedOnlyForTcRegex = new(@"[们这为从个时发对会说还给进让将无经种题该应驱软网码证统备设启检认闭仅虽并录盘装随处键业选础运维]", RegexOptions.Compiled);
    private static readonly Regex LatinNonLatinMixedRegex = new(
        @"[A-Za-z][\u0370-\u03ff\u0400-\u04ff\u0621-\u064a\u0900-\u0963\u0966-\u097f\u0e00-\u0e7f\u3040-\u30ff\u4e00-\u9fff\uac00-\ud7af]|[\u0370-\u03ff\u0400-\u04ff\u0621-\u064a\u0900-\u0963\u0966-\u097f\u0e00-\u0e7f\u3040-\u30ff\u4e00-\u9fff\uac00-\ud7af][A-Za-z]",
        RegexOptions.Compiled);

    private static readonly Dictionary<string, (Regex Pattern, string Reason)[]> ForbiddenPatternsByCulture = new(StringComparer.OrdinalIgnoreCase)
    {
        ["zh-HK"] =
        [
            (new Regex(@"[喺嘅嚟啲咗唔咩咁嘢冇乜佢撳]|呢[個啲樣度位]|嗰[個啲樣度]|點樣|點解|邊度|鍾意|睇落|同埋|係咪|唔使畀|返嚟|我哋|仲係|藉住|乜嘢嚟架", RegexOptions.Compiled),
                "Colloquial spoken Cantonese particle in formal Hong Kong written Chinese")
        ],
        ["en-GB"] =
        [
            (new Regex(@"Enterprise Support umfasst|integra sistemas de ensaio|Deploy modeller og agenter|Le logiciel Aiursoft", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Leaked foreign-language text inside British English (en-GB) resource file")
        ],
        ["zh-TW"] =
        [
            (new Regex(@"上海中房智投|空氣間隙隔離|看版|未包含於啟動項目", RegexOptions.Compiled),
                "Hallucinated company name, typo, or literal mistranslation in zh-TW copy")
        ],
        ["zh-CN"] =
        [
            (new Regex(@"不仅仅仅|其他无形损失的损失|未包含在启动项中|企業解决方案", RegexOptions.Compiled),
                "Known typo, Traditional Chinese leak, or mistranslation in zh-CN copy")
        ],
        ["de-DE"] =
        [
            (new Regex(@"Leistungsschwache Agent|Projektvorlagetemplate|Brandingieren|luftgetrennt|Datenschutzschutz|Internfreundlich", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known catastrophic AI mistranslation or non-word in German copy")
        ],
        ["nl-NL"] =
        [
            (new Regex(@"Afspraak met privacy|netwerkdrijving|medewerkersonderdelen|Broncodeopen|Kruimnavigatie|Baantje-ID|Ingeconfigureerd", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known catastrophic AI mistranslation or non-word in Dutch copy")
        ],
        ["fr-FR"] =
        [
            (new Regex(@"Architecture Zéro Fiable|Propriétez vos données|Pacquet complet|Non inclus dans le démarrage|Pouvez les mises à jour", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known catastrophic AI mistranslation or non-word in French copy")
        ],
        ["es-ES"] =
        [
            (new Regex(@"Sovietividad de datos|Personalización personalizada|contribuir hacia arriba", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known catastrophic AI mistranslation or non-word in Spanish copy")
        ],
        ["pt-PT"] =
        [
            (new Regex(@"\bEnforcado\b|em metal nu|Porto Local", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known catastrophic AI mistranslation in European Portuguese copy")
        ],
        ["ro-RO"] =
        [
            (new Regex(@"Noroc Cloud|Portocală de Calitate|Platform Cruce|Supravățuiri|containerelelor|\bSchemen\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                "Known catastrophic AI hallucination or non-word in Romanian copy")
        ],
        ["ar-SA"] =
        [
            (new Regex(@"سبل الانتصاب|جميع الرسومات|كيوiosk|وت sponsor|ج collectively|نشر خارجي|بوابة ألاما|أجهزة الصراف الآلي", RegexOptions.Compiled),
                "Known catastrophic AI mistranslation, typo, or mixed-script corruption in Arabic copy")
        ],
        ["ko-KR"] =
        [
            (new Regex(@"당사 서버에 유지됩니다|터미널형 엔터프라이즈|우분투스|키오크|터니키|스터터|잠금 해제", RegexOptions.Compiled),
                "Known inverted meaning or typo in Korean copy")
        ],
        ["ja-JP"] =
        [
            (new Regex(@"キiosk|間是有効|当お客様|プロラテッド|オープンソース & AI エラ", RegexOptions.Compiled),
                "Known mixed-script typo, Chinese leak, or mistranslation in Japanese copy")
        ]
    };

    private static string FindResourcesRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Aiursoft.CorpHome", "Resources");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate src/Aiursoft.CorpHome/Resources.");
    }

    private static string? ExtractCultureFromPath(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var lastDot = fileName.LastIndexOf('.');
        if (lastDot <= 0 || lastDot >= fileName.Length - 1)
        {
            return null;
        }

        return fileName[(lastDot + 1)..];
    }

    private static IEnumerable<(string FilePath, string RelativePath, string Culture, List<(string Key, string Value)> Entries)> EnumerateAllResx()
    {
        var root = FindResourcesRoot();
        foreach (var file in Directory.EnumerateFiles(root, "*.resx", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            var culture = ExtractCultureFromPath(file);
            if (string.IsNullOrEmpty(culture))
            {
                continue;
            }

            var doc = XDocument.Load(file);
            var entries = doc.Root?
                .Elements("data")
                .Select(d => (
                    Key: d.Attribute("name")?.Value ?? string.Empty,
                    Value: d.Element("value")?.Value ?? string.Empty))
                .ToList() ?? [];

            yield return (file, Path.GetRelativePath(root, file), culture, entries);
        }
    }

    [TestMethod]
    public void AllResxFilesAreValidXmlWithNoDuplicateOrEmptyKeys()
    {
        var errors = new List<string>();
        var totalFiles = 0;

        foreach (var (_, relativePath, _, entries) in EnumerateAllResx())
        {
            totalFiles++;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (key, value) in entries)
            {
                if (string.IsNullOrEmpty(key))
                {
                    errors.Add($"{relativePath}: empty <data name>");
                    continue;
                }

                if (!seen.Add(key))
                {
                    errors.Add($"{relativePath}: duplicate key '{key}'");
                }

                if (string.IsNullOrWhiteSpace(value))
                {
                    errors.Add($"{relativePath}: empty value for key '{key}'");
                }
            }
        }

        Assert.IsGreaterThan(1500, totalFiles, "Expected to scan all CorpHome .resx files.");
        Assert.IsEmpty(errors, "Invalid .resx entries found:\n" + string.Join("\n", errors.Take(30)));
    }

    [TestMethod]
    public void AllResxFilesPreservePlaceholdersAndHtmlTags()
    {
        var errors = new List<string>();

        foreach (var (_, relativePath, _, entries) in EnumerateAllResx())
        {
            foreach (var (key, value) in entries)
            {
                var keyPlaceholders = PlaceholderRegex.Matches(key).Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal).ToArray();
                var valPlaceholders = PlaceholderRegex.Matches(value).Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal).ToArray();
                if (!keyPlaceholders.SequenceEqual(valPlaceholders))
                {
                    errors.Add($"{relativePath}: placeholder mismatch for '{key}' => '{value}'");
                }

                foreach (var tag in CheckedHtmlTags)
                {
                    var keyCount = CountOccurrences(key, tag);
                    var valCount = CountOccurrences(value, tag);
                    if (keyCount != valCount)
                    {
                        errors.Add($"{relativePath}: HTML tag '{tag}' count mismatch for '{key}' => '{value}'");
                    }
                }
            }
        }

        Assert.IsEmpty(errors, "Placeholder or HTML tag mismatches found:\n" + string.Join("\n", errors.Take(30)));
    }

    [TestMethod]
    public void AllResxFilesHaveNoCrossScriptLeaks()
    {
        var errors = new List<string>();

        foreach (var (_, relativePath, culture, entries) in EnumerateAllResx())
        {
            foreach (var (key, value) in entries)
            {
                var valueWithoutSourceCjk = StripSourceCjkRuns(value, key);

                if (!culture.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
                    && !culture.Equals("ja-JP", StringComparison.OrdinalIgnoreCase)
                    && !culture.Equals("ko-KR", StringComparison.OrdinalIgnoreCase)
                    && CjkRegex.IsMatch(valueWithoutSourceCjk))
                {
                    errors.Add($"{relativePath} [{culture}]: CJK leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("ja-JP", StringComparison.OrdinalIgnoreCase) && KanaRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Kana leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("ko-KR", StringComparison.OrdinalIgnoreCase) && HangulRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Hangul leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("ru-RU", StringComparison.OrdinalIgnoreCase)
                    && !culture.Equals("uk-UA", StringComparison.OrdinalIgnoreCase)
                    && CyrillicRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Cyrillic leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("ar-SA", StringComparison.OrdinalIgnoreCase) && ArabicRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Arabic leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("th-TH", StringComparison.OrdinalIgnoreCase) && ThaiRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Thai leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("hi-IN", StringComparison.OrdinalIgnoreCase) && DevanagariRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Devanagari leak in '{key}' => '{value}'");
                }

                if (!culture.Equals("el-GR", StringComparison.OrdinalIgnoreCase) && GreekRegex.IsMatch(value))
                {
                    errors.Add($"{relativePath} [{culture}]: Greek leak in '{key}' => '{value}'");
                }

                if ((culture.Equals("zh-TW", StringComparison.OrdinalIgnoreCase)
                     || culture.Equals("zh-HK", StringComparison.OrdinalIgnoreCase))
                    && SimplifiedOnlyForTcRegex.IsMatch(valueWithoutSourceCjk))
                {
                    errors.Add($"{relativePath} [{culture}]: Simplified Chinese character in '{key}' => '{value}'");
                }

                if (culture.Equals("ja-JP", StringComparison.OrdinalIgnoreCase)
                    && SimplifiedOnlyForJaRegex.IsMatch(valueWithoutSourceCjk))
                {
                    errors.Add($"{relativePath} [{culture}]: Simplified Chinese character in Japanese '{key}' => '{value}'");
                }
            }
        }

        Assert.IsEmpty(errors, "Cross-script leaks found:\n" + string.Join("\n", errors.Take(30)));
    }

    [TestMethod]
    public void AllResxFilesHaveZeroIntraWordMixedScriptTokens()
    {
        var errors = new List<string>();
        var spacingOptionalCultures = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "zh-CN", "zh-TW", "zh-HK", "ja-JP", "ko-KR", "th-TH"
        };

        foreach (var (_, relativePath, culture, entries) in EnumerateAllResx())
        {
            if (spacingOptionalCultures.Contains(culture))
            {
                continue;
            }

            foreach (var (key, value) in entries)
            {
                var normalized = culture.Equals("ar-SA", StringComparison.OrdinalIgnoreCase)
                    ? Regex.Replace(value, @"(^|\s)[وبفكل](?=[A-Za-z])", "$1")
                    : value;

                if (LatinNonLatinMixedRegex.IsMatch(normalized))
                {
                    errors.Add($"{relativePath} [{culture}]: intra-word mixed script in '{key}' => '{value}'");
                }
            }
        }

        Assert.IsEmpty(errors, "Intra-word mixed-script tokens found:\n" + string.Join("\n", errors.Take(30)));
    }

    [TestMethod]
    public void AllResxFilesHaveNoKnownCatastrophicMistranslationsOrCantoneseColloquialisms()
    {
        var errors = new List<string>();

        foreach (var (_, relativePath, culture, entries) in EnumerateAllResx())
        {
            if (!ForbiddenPatternsByCulture.TryGetValue(culture, out var rules))
            {
                continue;
            }

            foreach (var (key, value) in entries)
            {
                foreach (var (pattern, reason) in rules)
                {
                    if (pattern.IsMatch(value))
                    {
                        errors.Add($"{relativePath} [{culture}]: {reason} in '{key}' => '{value}'");
                    }
                }
            }
        }

        Assert.IsEmpty(errors, "Forbidden translation patterns found:\n" + string.Join("\n", errors.Take(30)));
    }

    [TestMethod]
    public void StripSourceCjkRunsExemptsVerbatimSourceCjkButRetainsLeakedCjk()
    {
        const string sourceKey = "Operated by Aiursoft (上海艾尔软件开发有限公司).";

        var validEnTranslation = StripSourceCjkRuns("Operated by Aiursoft (上海艾尔软件开发有限公司).", sourceKey);
        Assert.IsFalse(CjkRegex.IsMatch(validEnTranslation));

        var validTcTranslation = StripSourceCjkRuns("由 Aiursoft（上海艾尔软件开发有限公司）營運。", sourceKey);
        Assert.IsFalse(SimplifiedOnlyForTcRegex.IsMatch(validTcTranslation));

        var validJaTranslation = StripSourceCjkRuns("Aiursoft（上海艾尔软件开发有限公司）が運営しています。", sourceKey);
        Assert.IsFalse(SimplifiedOnlyForJaRegex.IsMatch(validJaTranslation));

        var leakedEnTranslation = StripSourceCjkRuns("Operated by Aiursoft (上海艾尔软件开发有限公司) 欢迎访问.", sourceKey);
        Assert.IsTrue(CjkRegex.IsMatch(leakedEnTranslation));

        var leakedTcTranslation = StripSourceCjkRuns("由 Aiursoft（上海艾尔软件开发有限公司）软件运营。", sourceKey);
        Assert.IsTrue(SimplifiedOnlyForTcRegex.IsMatch(leakedTcTranslation));

        var leakedJaTranslation = StripSourceCjkRuns("Aiursoft（上海艾尔软件开发有限公司）の软件開発。", sourceKey);
        Assert.IsTrue(SimplifiedOnlyForJaRegex.IsMatch(leakedJaTranslation));
    }

    private static string StripSourceCjkRuns(string value, string key)
    {
        var matches = CjkRunRegex.Matches(key);
        if (matches.Count == 0)
        {
            return value;
        }

        var result = value;
        foreach (var run in matches.Select(m => m.Value).Distinct(StringComparer.Ordinal).OrderByDescending(s => s.Length))
        {
            result = result.Replace(run, string.Empty, StringComparison.Ordinal);
        }

        return result;
    }

    private static int CountOccurrences(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
