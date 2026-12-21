using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    /// <summary>The wine-growing zones of Appendix I to Annex VII of Regulation (EU) No 1308/2013, grouped as the minimum strength of wine groups them.</summary>
    public enum WineGrowingZone
    {
        [Display(Name = "Zone A or B")]
        AOrB = 1,

        [Display(Name = "Zone C (C I, C II or C III)")]
        C = 2
    }
}
