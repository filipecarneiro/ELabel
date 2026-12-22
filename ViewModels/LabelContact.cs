namespace ELabel.ViewModels
{
    /// <summary>An operator block of the label: the indications or terms that head it, then who and where.</summary>
    public sealed record LabelContact(IReadOnlyList<string> Headings, string? Name, string? Address, string? Contact)
    {
        public string? TradeName { get; init; }

        /// <summary>The code of Article 46(5) of Delegated Regulation (EU) 2019/33.</summary>
        public string? Code { get; init; }

        /// <summary>The place of bottling of Article 46(2), already introduced in the label's language.</summary>
        public string? Place { get; init; }

        /// <summary>The company that bottled on the operator's behalf, named in the heading.</summary>
        public LabelContact? Bottler { get; init; }

        public bool HasNameOrAddress => !string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(Address);

        public IEnumerable<string> AddressLines => Lines(Address);

        /// <summary>The name, the trade name and the address, one line each.</summary>
        public IEnumerable<string> IdentityLines =>
            new[] { Name, TradeName }.OfType<string>().Where(text => !string.IsNullOrWhiteSpace(text)).Concat(AddressLines);

        public static IEnumerable<string> Lines(string? text) =>
            (text ?? string.Empty).ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
