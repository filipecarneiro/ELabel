using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ELabel.Localization
{
    /// <summary>
    /// Terms and statements of the label as the law words them, in each language with their grammatical forms.
    /// A view may join them only where no word needs declining (by a translated conjunction, sharing a last word, or before a colon),
    /// or in the gap a statement of the act leaves, with each term in the case that gap governs.
    /// </summary>
    public interface IGlossary
    {
        /// <summary>The wording of the source act in that language, or null when the glossary lacks the term or the language.</summary>
        string? FindOfficial(string term, string language);

        /// <summary>The form of the term in that language, or null when the glossary lacks it.</summary>
        string? Find(string term, string language, GlossaryForm form);

        /// <summary>The term with its source and languages, or null when the glossary lacks it.</summary>
        GlossaryTerm? FindTerm(string term);
    }

    public static class GlossaryExtensions
    {
        /// <summary>The official wording of a term the label always shows; its absence is a defect of the glossary.</summary>
        /// <exception cref="KeyNotFoundException">The glossary lacks the term in that language.</exception>
        public static string GetOfficial(this IGlossary glossary, string term, string language) =>
            glossary.FindOfficial(term, language)
            ?? throw new KeyNotFoundException($"The glossary lacks '{term}' in '{language}'.");
    }

    public enum GrammaticalGender
    {
        Masculine,
        Feminine,
        Neuter,
        Common
    }

    /// <param name="Official">The form whose text is copied from the source act; every other form awaits native review.</param>
    /// <param name="Note">Why the official text is not the act's own term in that language, which also awaits native review.</param>
    public sealed record GlossaryEntry(GlossaryForm Official, IReadOnlyDictionary<GlossaryForm, string> Forms, GrammaticalGender? Gender, string? Note = null)
    {
        public string OfficialText => Forms[Official];

        public IEnumerable<GlossaryForm> UnverifiedForms => Forms.Keys.Where(form => form != Official);
    }

    public sealed record GlossaryTerm(string Source, IReadOnlyDictionary<string, GlossaryEntry> Languages);

    public sealed class Glossary : IGlossary
    {
        public const string ResourceName = "ELabel.Glossary.json";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
        };

        private Glossary(IReadOnlyDictionary<string, string> sources, IReadOnlyDictionary<string, GlossaryTerm> terms)
        {
            Sources = sources;
            Terms = terms;
        }

        public IReadOnlyDictionary<string, string> Sources { get; }

        public IReadOnlyDictionary<string, GlossaryTerm> Terms { get; }

        public static Glossary LoadEmbedded()
        {
            using Stream stream = typeof(Glossary).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"The assembly does not embed {ResourceName}.");

            return Load(stream);
        }

        /// <exception cref="InvalidDataException">The file breaks the glossary format.</exception>
        public static Glossary Load(Stream json)
        {
            GlossaryFile file;
            try
            {
                file = JsonSerializer.Deserialize<GlossaryFile>(json, JsonOptions)
                    ?? throw new InvalidDataException("The glossary is empty.");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"The glossary is not valid: {exception.Message}", exception);
            }

            Dictionary<string, GlossaryTerm> terms = file.Terms.ToDictionary(
                term => term.Key,
                term => ReadTerm(term.Key, term.Value, file.Sources));

            return new Glossary(file.Sources.ToFrozenDictionary(), terms.ToFrozenDictionary());
        }

        public string? FindOfficial(string term, string language) =>
            Entry(term, language)?.OfficialText;

        public string? Find(string term, string language, GlossaryForm form) =>
            Entry(term, language)?.Forms.GetValueOrDefault(form);

        public GlossaryTerm? FindTerm(string term) => Terms.GetValueOrDefault(term);

        private GlossaryEntry? Entry(string term, string language) =>
            Terms.TryGetValue(term, out GlossaryTerm? found) ? found.Languages.GetValueOrDefault(language) : null;

        private static GlossaryTerm ReadTerm(string term, TermFile file, IReadOnlyDictionary<string, string> sources)
        {
            if (!sources.ContainsKey(file.Source))
                throw new InvalidDataException($"'{term}' cites the unknown source '{file.Source}'.");

            Dictionary<string, GlossaryEntry> languages = file.Languages.ToDictionary(
                language => language.Key,
                language => ReadEntry(term, language.Key, language.Value));

            return new GlossaryTerm(file.Source, languages.ToFrozenDictionary());
        }

        private static GlossaryEntry ReadEntry(string term, string language, EntryFile file)
        {
            try
            {
                Dictionary<GlossaryForm, string> forms = file.Forms.ToDictionary(form => GlossaryForm.Parse(form.Key), form => form.Value);
                GlossaryForm official = GlossaryForm.Parse(file.Official);

                if (!forms.ContainsKey(official))
                    throw new InvalidDataException($"its official form '{official}' is missing");
                if (forms.Values.Any(string.IsNullOrWhiteSpace))
                    throw new InvalidDataException("a form is blank");
                if (official.Number == GrammaticalNumber.Invariable && forms.Keys.Any(form => form.Number != GrammaticalNumber.Invariable))
                    throw new InvalidDataException("an invariable term has no other number");
                if (file.Note is not null && string.IsNullOrWhiteSpace(file.Note))
                    throw new InvalidDataException("the note is blank");

                return new GlossaryEntry(official, forms.ToFrozenDictionary(), ReadGender(file.Gender), file.Note);
            }
            catch (Exception exception) when (exception is FormatException or InvalidDataException)
            {
                throw new InvalidDataException($"'{term}' in '{language}': {exception.Message}", exception);
            }
        }

        private static GrammaticalGender? ReadGender(string? gender) => gender switch
        {
            null => null,
            _ when Enum.TryParse(gender, ignoreCase: true, out GrammaticalGender parsed) && gender == gender.ToLowerInvariant() => parsed,
            _ => throw new InvalidDataException($"'{gender}' is not a gender: expected masculine, feminine, neuter or common"),
        };

        private sealed record GlossaryFile(string About, string Read, Dictionary<string, string> Sources, Dictionary<string, TermFile> Terms);

        private sealed record TermFile(string Source, Dictionary<string, EntryFile> Languages);

        private sealed record EntryFile(string Official, Dictionary<string, string> Forms, string? Gender = null, string? Note = null);
    }
}
