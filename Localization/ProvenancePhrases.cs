using System.Collections.Frozen;
using System.Text.Json;

namespace ELabel.Localization
{
    /// <summary>
    /// The 'product of (…)' indication of Article 45(1)(a) of 2019/33, per country and language, with the country inflected as each language requires.
    /// </summary>
    public interface IProvenancePhrases
    {
        /// <summary>The phrase in that language, or null when the country or the language has none.</summary>
        string? Find(string country, string language);
    }

    public sealed class ProvenancePhrases : IProvenancePhrases
    {
        public const string ResourceName = "ELabel.ProvenancePhrases.json";

        private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _phrases;

        private ProvenancePhrases(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> phrases) => _phrases = phrases;

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Phrases => _phrases;

        public IReadOnlyDictionary<string, string> Terms { get; private init; } = FrozenDictionary<string, string>.Empty;

        public static ProvenancePhrases LoadEmbedded()
        {
            using Stream stream = typeof(ProvenancePhrases).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"The assembly does not embed {ResourceName}.");

            return Load(stream);
        }

        /// <exception cref="InvalidDataException">The file is not a map of countries to phrases per language.</exception>
        public static ProvenancePhrases Load(Stream json)
        {
            ProvenanceFile? file;
            try
            {
                file = JsonSerializer.Deserialize<ProvenanceFile>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"The provenance phrases are not valid: {exception.Message}", exception);
            }

            if (file?.Phrases is null || file.Phrases.Count == 0)
                throw new InvalidDataException("The provenance phrases are empty.");

            return new ProvenancePhrases(file.Phrases.ToFrozenDictionary(
                country => country.Key,
                country => (IReadOnlyDictionary<string, string>)country.Value.ToFrozenDictionary()))
            {
                Terms = (file.Terms ?? []).ToFrozenDictionary(),
            };
        }

        public string? Find(string country, string language) =>
            _phrases.TryGetValue(country, out IReadOnlyDictionary<string, string>? phrases) ? phrases.GetValueOrDefault(language) : null;

        /// <summary>
        /// The phrase, or for a country without one the Article 45 particular followed by the country's name (its code when the authority table lacks it).
        /// </summary>
        public static string Line(IProvenancePhrases phrases, IGlossary glossary, ICountryNames countries, string country, string language) =>
            phrases.Find(country, language)
            ?? $"{glossary.GetOfficial("indication of provenance", language)}{Punctuation.Colon(language)}{countries.Find(country, language) ?? country}";

        private sealed record ProvenanceFile(string Source, string Read, Dictionary<string, string>? Terms, Dictionary<string, string>? Notes, Dictionary<string, Dictionary<string, string>> Phrases);
    }
}
