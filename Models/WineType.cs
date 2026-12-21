namespace ELabel.Models
{
    /// <summary>
    /// The wine type stored before category and colour were split; read only to map old data and old Excel files.
    /// </summary>
    public enum WineType
    {
        White = 1,
        Red = 2,
        Rose = 3,
        Sparkling = 4,
        Fortified = 5,
        Orange = 6
    }

    public static class WineTypeMapping
    {
        public static WineCategory Category(this WineType type) =>
            type switch
            {
                WineType.Sparkling => WineCategory.SparklingWine,
                WineType.Fortified => WineCategory.LiqueurWine,
                _ => WineCategory.Wine,
            };

        public static WineColour? Colour(this WineType type) =>
            type switch
            {
                WineType.White => WineColour.White,
                WineType.Red => WineColour.Red,
                WineType.Rose => WineColour.Rose,
                WineType.Orange => WineColour.Orange,
                _ => null,
            };
    }
}
