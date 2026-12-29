using System.ComponentModel.DataAnnotations;
using Aiursoft.UiStack.Layout;

namespace Aiursoft.CorpHome.Models.HomeViewModels;

public class ContactViewModel : UiStackLayoutViewModel
{
    public ContactViewModel()
    {
        PageTitle = "Contact Us";
    }

    [Display(Name = "Organization Size")]
    public string? OrganizationSize { get; set; }

    [Required(ErrorMessage = "The {0} is required.")]
    [Display(Name = "Inquiry Topic")]
    public string ConsumeOpenSource { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} is required.")]
    [Display(Name = "How can we help?")]
    public string ServicesProvided { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} is required.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} is required.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Company")]
    public string? Company { get; set; }

    [Display(Name = "Job Title")]
    public string? JobTitle { get; set; }

    [Required(ErrorMessage = "The {0} is required.")]
    [EmailAddress(ErrorMessage = "The {0} is not a valid email address.")]
    [Display(Name = "Work Email")]
    public string Email { get; set; } = string.Empty;

    public string ChallengeToken { get; set; } = string.Empty;

    public string ChallengeSalt { get; set; } = string.Empty;

    public int ChallengeDifficulty { get; set; }

    public string ChallengeSolution { get; set; } = string.Empty;

    // Honeypot field — left blank by humans, filled by naive bots
    public string? Website { get; set; }

    [Display(Name = "I agree to receive product updates and news from Aiursoft (optional).")]
    public bool AgreeToInformation { get; set; }

    [Required(ErrorMessage = "The {0} is required.")]
    [Display(Name = "By submitting this form, I confirm that I have read and agree to Aiursoft's Terms of Service and Privacy Policy.")]
    public bool AgreeToPrivacy { get; set; }
}
