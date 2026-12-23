using ELabel.Localization;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Validation
{
    /// <summary>
    /// A country stored as its ISO 3166-1 alpha-2 code, one of the EU country table; the admin shows it as a list of countries.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class CountryCodeAttribute() : ValidationAttribute("Choose the {0} from the list.")
    {
        private static readonly Lazy<CountryNames> Countries = new(CountryNames.LoadEmbedded);

        /// <summary>Only the Member States of the European Union.</summary>
        public bool MemberStateOnly { get; init; }

        public static CountryNames Names => Countries.Value;

        public override bool IsValid(object? value) =>
            value is not string code || string.IsNullOrEmpty(code)
            || (Names.Names.ContainsKey(code) && (!MemberStateOnly || MemberStates.Codes.Contains(code)));
    }
}
