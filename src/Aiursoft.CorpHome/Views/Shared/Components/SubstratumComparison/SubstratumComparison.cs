using Aiursoft.CorpHome.Views.Shared.Components.SubstratumPricing;
using Microsoft.AspNetCore.Mvc;

namespace Aiursoft.CorpHome.Views.Shared.Components.SubstratumComparison;

public class SubstratumComparison : ViewComponent
{
    public IViewComponentResult Invoke() => View(SubstratumPricing.SubstratumPricing.GetPricingForCurrentCulture());
}
