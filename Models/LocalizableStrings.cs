using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ELabel.Models
{
    [Owned]
    [Display(Name = "Localization", Description = "Localizable strings")]
    public class LocalizableStrings
    {
        [JsonPropertyName("bg")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Bulgarian", Description = "bg")]
        //[IsoLanguageCode("bg")]
        public string? Bulgarian { get; set; }

        [JsonPropertyName("hr")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Croatian", Description = "hr")]
        public string? Croatian { get; set; }

        [JsonPropertyName("cs")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Czech", Description = "cs")]
        public string? Czech { get; set; }

        [JsonPropertyName("da")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Danish", Description = "da")]
        public string? Danish { get; set; }

        [JsonPropertyName("nl")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Dutch", Description = "nl")]
        public string? Dutch { get; set; }

        [JsonPropertyName("en")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "English", Description = "en")]
        public string? English { get; set; }

        [JsonPropertyName("et")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Estonian", Description = "et")]
        public string? Estonian { get; set; }

        [JsonPropertyName("fi")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Finnish", Description = "fi")]
        public string? Finnish { get; set; }

        [JsonPropertyName("fr")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "French", Description = "fr")]
        public string? French { get; set; }

        [JsonPropertyName("de")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "German", Description = "de")]
        public string? German { get; set; }

        [JsonPropertyName("el")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Greek", Description = "el")]
        public string? Greek { get; set; }

        [JsonPropertyName("hu")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Hungarian", Description = "hu")]
        public string? Hungarian { get; set; }

        [JsonPropertyName("ga")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Irish", Description = "ga")]
        public string? Irish { get; set; }

        [JsonPropertyName("it")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Italian", Description = "it")]
        public string? Italian { get; set; }

        [JsonPropertyName("lv")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Latvian", Description = "lv")]
        public string? Latvian { get; set; }

        [JsonPropertyName("lt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Lithuanian", Description = "lt")]
        public string? Lithuanian { get; set; }

        [JsonPropertyName("mt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Maltese", Description = "mt")]
        public string? Maltese { get; set; }

        [JsonPropertyName("pl")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Polish", Description = "pl")]
        public string? Polish { get; set; }

        [JsonPropertyName("pt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Portuguese", Description = "pt")]
        public string? Portuguese { get; set; }

        [JsonPropertyName("ro")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Romanian", Description = "ro")]
        public string? Romanian { get; set; }

        [JsonPropertyName("sk")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Slovak", Description = "sk")]
        public string? Slovak { get; set; }

        [JsonPropertyName("sl")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Slovene", Description = "sl")]
        public string? Slovene { get; set; }

        [JsonPropertyName("es")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Spanish", Description = "es")]
        public string? Spanish { get; set; }

        [JsonPropertyName("sv")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Display(Name = "Swedish", Description = "sv")]
        public string? Swedish { get; set; }

        public string? GetLocalized(string isoLanguageCode)
        {
            // TODO: Use property Display description ou a custom atrribute, like IsoLanguageCode
            switch (isoLanguageCode)
            {
                case "bg":
                    return this.Bulgarian;

                case "hr":
                    return this.Croatian;

                case "cs":
                    return this.Czech;

                case "da":
                    return this.Danish;

                case "nl":
                    return this.Dutch;

                case "en":
                    return this.English;

                case "et":
                    return this.Estonian;

                case "fi":
                    return this.Finnish;

                case "fr":
                    return this.French;

                case "de":
                    return this.German;

                case "el":
                    return this.Greek;

                case "hu":
                    return this.Hungarian;

                case "ga":
                    return this.Irish;

                case "it":
                    return this.Italian;

                case "lv":
                    return this.Latvian;

                case "lt":
                    return this.Lithuanian;

                case "mt":
                    return this.Maltese;

                case "pl":
                    return this.Polish;

                case "pt":
                    return this.Portuguese;

                case "ro":
                    return this.Romanian;

                case "sk":
                    return this.Slovak;

                case "sl":
                    return this.Slovene;

                case "es":
                    return this.Spanish;

                case "sv":
                    return this.Swedish;
            }

            return null;
        }
    }
}
