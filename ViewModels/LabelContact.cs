namespace ELabel.ViewModels
{
    /// <summary>An operator block of the label: the indications or terms that head it, then who and where.</summary>
    public sealed record LabelContact(IReadOnlyList<string> Headings, string? Name, string? Address, string? Contact, string? AdditionalInfo = null)
    {
        public bool HasNameOrAddress => !string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(Address);

        public IEnumerable<string> AddressLines =>
            (Address ?? string.Empty).ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
