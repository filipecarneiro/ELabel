namespace ELabel.Models
{
    /// <summary>
    /// How the label declares nutrients present in negligible amounts; Article 34(5) of Regulation (EU) No 1169/2011 makes the statement optional.
    /// </summary>
    public enum NegligibleNutrientsFormat
    {
        /// <summary>Every nutrient keeps its row, a negligible one shown as "&lt;" its tolerance.</summary>
        Table = 0,

        /// <summary>The negligible nutrients leave the table for the statement of Article 34(5).</summary>
        Statement = 1,
    }
}
