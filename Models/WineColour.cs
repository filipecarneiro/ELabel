using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    public enum WineColour
    {
        [Display(Name = "White")]
        White = 1,

        [Display(Name = "Red")]
        Red = 2,

        [Display(Name = "Rosé")]
        Rose = 3,

        [Display(Name = "Orange")]
        Orange = 4
    }
}
