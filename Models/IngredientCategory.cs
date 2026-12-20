using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    /// <summary>
    /// Display names are the official category names: Regulation (EU) No 1169/2011, Annex VII Part C (singular),
    /// and for wine Delegated Regulation (EU) 2019/934, Annex I Part A, Table 2 (plural). They key the label translations.
    /// </summary>
    public enum IngredientCategory
    {
        [Display(Name = "Other ingredient")]
        Other = 0,

        [Display(Name = "Acidity regulator")]
        AcidityRegulator = 1,

        //[Display(Name = "Allergen")]
        //Allergen = 2,

        [Display(Name = "Antioxidant")]
        Antioxidant = 3,

        [Display(Name = "Clarifying agents")]
        ClarifyingAgent = 4,

        [Display(Name = "Correction of defects")]
        CorrectionOfDefect = 5,

        // Not a category of 2019/934 since Regulation (EU) 2024/3085; kept for existing ingredients only.
        [Display(Name = "Enrichment substance")]
        EnrichmentSubstance = 6,

        [Display(Name = "Enzymes")]
        Enzyme = 7,

        [Display(Name = "Activators for alcoholic and malolactic fermentation")]
        ActivatorsForAlcoholicAndMalolacticFermentation = 8,

        [Display(Name = "Fermentation agents")]
        FermentationAgent = 9,

        [Display(Name = "Gases and packaging gases")]
        GasesAndPackagingGas = 10,

        [Display(Name = "Preservative")]
        Preservative = 11,

        [Display(Name = "Raw material")]
        RawMaterial = 12,

        [Display(Name = "Sequestrant")]
        Sequestrant = 13,

        [Display(Name = "Stabiliser")]
        Stabiliser = 14,

        [Display(Name = "Sweetener")]
        Sweetener = 15,

        [Display(Name = "Adsorbents")]
        Adsorbents = 16,

        [Display(Name = "Other practices")]
        OtherPractices = 17
    }

    public static class IngredientCategories
    {
        /// <summary>
        /// Categories the law no longer lists: offered only to an ingredient that already has one.
        /// </summary>
        public static readonly IReadOnlySet<IngredientCategory> Retired = new HashSet<IngredientCategory> { IngredientCategory.EnrichmentSubstance };
    }
}
