using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    /// <summary>
    /// Categories of grapevine products in Annex VII Part II of Regulation (EU) No 1308/2013 whose labelling Article 119 rules.
    /// Each value is the number of its point in the annex.
    /// </summary>
    public enum WineCategory
    {
        [Display(Name = "Wine")]
        Wine = 1,

        [Display(Name = "New wine still in fermentation")]
        NewWineStillInFermentation = 2,

        [Display(Name = "Liqueur wine")]
        LiqueurWine = 3,

        [Display(Name = "Sparkling wine")]
        SparklingWine = 4,

        [Display(Name = "Quality sparkling wine")]
        QualitySparklingWine = 5,

        [Display(Name = "Quality aromatic sparkling wine")]
        QualityAromaticSparklingWine = 6,

        [Display(Name = "Aerated sparkling wine")]
        AeratedSparklingWine = 7,

        [Display(Name = "Semi-sparkling wine")]
        SemiSparklingWine = 8,

        [Display(Name = "Aerated semi-sparkling wine")]
        AeratedSemiSparklingWine = 9,

        [Display(Name = "Grape must")]
        GrapeMust = 10,

        [Display(Name = "Partially fermented grape must")]
        PartiallyFermentedGrapeMust = 11,

        [Display(Name = "Concentrated grape must")]
        ConcentratedGrapeMust = 13,

        [Display(Name = "Wine from raisined grapes")]
        WineFromRaisinedGrapes = 15,

        [Display(Name = "Wine of overripe grapes")]
        WineOfOverripeGrapes = 16
    }
}
