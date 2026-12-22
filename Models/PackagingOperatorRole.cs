using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    /// <summary>
    /// The economic operator that Regulation (EU) 2025/40 makes give its contact: the manufacturer (Article 15(6)) or the importer (Article 18(3)).
    /// </summary>
    /// <see cref="https://eur-lex.europa.eu/eli/reg/2025/40/oj/eng"/>
    public enum PackagingOperatorRole
    {
        [Display(Name = "(not shown)")]
        None = 0,

        [Display(Name = "Manufacturer", Description = "Whoever has the packaged product made under its own name or trademark, normally the filler; a micro-enterprise's packaging supplier in the same Member State instead.")]
        Manufacturer = 1,

        [Display(Name = "Importer", Description = "Whoever, established in the Union, places packaging from a third country on the market. Article 18(3) of Regulation (EU) 2025/40 wants these details on the packaging itself; the e-label serves only where that is not possible.")]
        Importer = 2
    }
}
