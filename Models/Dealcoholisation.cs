using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    /// <summary>The terms of Article 119(1)(a)(i) and (ii) of Regulation (EU) No 1308/2013 for a de-alcoholised grapevine product.</summary>
    public enum Dealcoholisation
    {
        [Display(Name = "None")]
        None = 0,

        [Display(Name = "De-alcoholised", Description = "Actual alcoholic strength of no more than 0,5 % vol.")]
        Dealcoholised = 1,

        [Display(Name = "Partially de-alcoholised", Description = "Above 0,5 % vol. and below the minimum of the category before de-alcoholisation.")]
        PartiallyDealcoholised = 2
    }
}
