using ELabel.Models;
using System.Reflection;

namespace ELabel.Tests
{
    public class LocalizableStringsTests
    {
        public static TheoryData<string, string> Languages => new()
        {
            { "bg", nameof(LocalizableStrings.Bulgarian) },
            { "hr", nameof(LocalizableStrings.Croatian) },
            { "cs", nameof(LocalizableStrings.Czech) },
            { "da", nameof(LocalizableStrings.Danish) },
            { "nl", nameof(LocalizableStrings.Dutch) },
            { "en", nameof(LocalizableStrings.English) },
            { "et", nameof(LocalizableStrings.Estonian) },
            { "fi", nameof(LocalizableStrings.Finnish) },
            { "fr", nameof(LocalizableStrings.French) },
            { "de", nameof(LocalizableStrings.German) },
            { "el", nameof(LocalizableStrings.Greek) },
            { "hu", nameof(LocalizableStrings.Hungarian) },
            { "ga", nameof(LocalizableStrings.Irish) },
            { "it", nameof(LocalizableStrings.Italian) },
            { "lv", nameof(LocalizableStrings.Latvian) },
            { "lt", nameof(LocalizableStrings.Lithuanian) },
            { "mt", nameof(LocalizableStrings.Maltese) },
            { "pl", nameof(LocalizableStrings.Polish) },
            { "pt", nameof(LocalizableStrings.Portuguese) },
            { "ro", nameof(LocalizableStrings.Romanian) },
            { "sk", nameof(LocalizableStrings.Slovak) },
            { "sl", nameof(LocalizableStrings.Slovene) },
            { "es", nameof(LocalizableStrings.Spanish) },
            { "sv", nameof(LocalizableStrings.Swedish) }
        };

        [Theory]
        [MemberData(nameof(Languages))]
        public void Each_language_code_reads_its_own_translation(string isoLanguageCode, string propertyName)
        {
            LocalizableStrings strings = EveryLanguageNamedAfterItsProperty();

            Assert.Equal(propertyName, strings.GetLocalized(isoLanguageCode));
        }

        [Fact]
        public void Every_translation_has_a_language_code()
        {
            Assert.Equal(typeof(LocalizableStrings).GetProperties().Length, Languages.Count);
        }

        [Theory]
        [InlineData("ja")]
        [InlineData("")]
        [InlineData("PT")]
        [InlineData("pt-PT")]
        public void A_code_outside_the_union_languages_has_no_translation(string isoLanguageCode)
        {
            Assert.Null(EveryLanguageNamedAfterItsProperty().GetLocalized(isoLanguageCode));
        }

        [Fact]
        public void A_missing_translation_is_null()
        {
            Assert.Null(new LocalizableStrings().GetLocalized("pt"));
        }

        private static LocalizableStrings EveryLanguageNamedAfterItsProperty()
        {
            LocalizableStrings strings = new();
            foreach (PropertyInfo property in typeof(LocalizableStrings).GetProperties())
                property.SetValue(strings, property.Name);

            return strings;
        }
    }
}
