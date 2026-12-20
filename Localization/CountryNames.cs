using System.Collections.Frozen;
using System.Text.Json;

namespace ELabel.Localization
{
    /// <summary>
    /// Country names in each official language, keyed by ISO 3166-1 alpha-2 code, from the EU Country authority table.
    /// </summary>
    public interface ICountryNames
    {
        /// <summary>The name in that language, or null when the code or the language is unknown.</summary>
        string? Find(string code, string language);
    }

    public sealed class CountryNames : ICountryNames
    {
        public const string ResourceName = "ELabel.CountryNames.json";

        private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _names;

        private CountryNames(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> names) => _names = names;

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Names => _names;

        public static CountryNames LoadEmbedded()
        {
            using Stream stream = typeof(CountryNames).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"The assembly does not embed {ResourceName}.");

            return Load(stream);
        }

        /// <exception cref="InvalidDataException">The file is not a map of codes to names per language.</exception>
        public static CountryNames Load(Stream json)
        {
            CountryNamesFile? file;
            try
            {
                file = JsonSerializer.Deserialize<CountryNamesFile>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"The country names are not valid: {exception.Message}", exception);
            }

            if (file?.Names is null || file.Names.Count == 0)
                throw new InvalidDataException("The country names are empty.");

            return new CountryNames(file.Names.ToFrozenDictionary(
                country => country.Key,
                country => (IReadOnlyDictionary<string, string>)country.Value.ToFrozenDictionary()));
        }

        public string? Find(string code, string language) =>
            _names.TryGetValue(code, out IReadOnlyDictionary<string, string>? names) ? names.GetValueOrDefault(language) : null;

        private sealed record CountryNamesFile(string Source, string Read, Dictionary<string, Dictionary<string, string>> Names);
    }
}
