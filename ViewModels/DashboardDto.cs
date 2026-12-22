namespace ELabel.ViewModels
{
    /// <summary>What a label still lacks, with the place in the admin that fills it in.</summary>
    public enum LabelGap
    {
        NoEnergy,
        NoIngredients,
        MissingTranslations,
        NoImage,
        NoEan,
        NoCategory,
        NoAlcohol,
        NoVolume,
        NoOperator,
        NoSugarContent,
    }

    /// <param name="Untranslated">Each ingredient that some language would show without a name, with the codes of those languages.</param>
    public sealed record IncompleteLabel(Guid Id, string Name, Guid? ImageId, IReadOnlyList<LabelGap> Gaps, IReadOnlyList<UntranslatedIngredient> Untranslated);

    public sealed record UntranslatedIngredient(Guid Id, string Name, IReadOnlyList<string> Languages);

    public sealed record RecentProduct(Guid Id, string Name, Guid? ImageId, DateTime UpdatedOn);

    public sealed record VisitedLabel(Guid Id, string Name, Guid? ImageId, int Recent, int Total);

    /// <param name="Month">The first day of the month.</param>
    public sealed record MonthlyVisits(DateOnly Month, int Count);

    /// <param name="RecentDays">How many days, today included, the recent visit counts cover.</param>
    /// <param name="Monthly">The visits of each of the last months, the current one included, oldest first and zero where nobody visited.</param>
    public sealed record DashboardDto(
        int Products,
        int Ingredients,
        int CustomIngredients,
        int RecentDays,
        int RecentVisits,
        int TotalVisits,
        IReadOnlyList<MonthlyVisits> Monthly,
        IReadOnlyList<RecentProduct> RecentlyChanged,
        IReadOnlyList<IncompleteLabel> Incomplete,
        IReadOnlyList<VisitedLabel> MostVisited);
}
