using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace Aiursoft.CorpHome.Views.Shared.Components.SubstratumPricing;

public class SubstratumPricing : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        return View(GetPricingForCurrentCulture());
    }

    public static SubstratumPricingViewModel GetPricingForCurrentCulture()
    {
        var culture = CultureInfo.CurrentUICulture.Name;

        if (culture.Equals("zh-HK", StringComparison.OrdinalIgnoreCase) ||
            culture.Equals("zh-Hant-HK", StringComparison.OrdinalIgnoreCase))
        {
            return new SubstratumPricingViewModel
            {
                PriceStarter = "HK$18",
                PriceStartup = "HK$28",
                PriceCustom = "HK$48",
                SetupFeeEstimate = "HK$3000"
            };
        }

        if (culture.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) ||
            culture.Equals("zh-Hans-CN", StringComparison.OrdinalIgnoreCase))
        {
            return new SubstratumPricingViewModel
            {
                PriceStarter = "¥15",
                PriceStartup = "¥23",
                PriceCustom = "¥39",
                SetupFeeEstimate = "¥2000"
            };
        }

        return new SubstratumPricingViewModel
        {
            PriceStarter = "$2.49",
            PriceStartup = "$3.99",
            PriceCustom = "$6.49",
            SetupFeeEstimate = "$349"
        };
    }
}
