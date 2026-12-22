using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELabel.Models
{
    /// <summary>
    /// How many times a label was opened on one day (UTC), with nothing about who opened it.
    /// </summary>
    [PrimaryKey(nameof(ProductId), nameof(Day))]
    public class LabelVisit
    {
        public required Guid ProductId { get; set; }

        public required DateOnly Day { get; set; }

        public int Count { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }
    }
}
