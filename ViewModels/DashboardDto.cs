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
    }

    /// <param name="Untranslated">Each ingredient that some language would show without a name, with the codes of those languages.</param>
    public sealed record IncompleteLabel(Guid Id, string Name, IReadOnlyList<LabelGap> Gaps, IReadOnlyList<UntranslatedIngredient> Untranslated);

    public sealed record UntranslatedIngredient(Guid Id, string Name, IReadOnlyList<string> Languages);

    public sealed record RecentProduct(Guid Id, string Name, DateTime UpdatedOn, string UpdatedBy);

    public sealed record VisitedLabel(Guid Id, string Name, int Recent, int Total);

    /// <param name="RecentDays">How many days, today included, the recent visit counts cover.</param>
    public sealed record DashboardDto(
        int Products,
        int Ingredients,
        int RecentDays,
        int RecentVisits,
        int TotalVisits,
        IReadOnlyList<RecentProduct> RecentlyChanged,
        IReadOnlyList<IncompleteLabel> Incomplete,
        IReadOnlyList<VisitedLabel> MostVisited);
}
