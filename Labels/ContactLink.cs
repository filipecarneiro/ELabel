using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ELabel.Labels
{
    /// <summary>
    /// Turns the free-text contact of an operator into a link the label can offer: an email, a website or a phone number.
    /// </summary>
    public static partial class ContactLink
    {
        public static string? Href(string? contact)
        {
            if (string.IsNullOrWhiteSpace(contact))
                return null;

            string value = contact.Trim();

            if (Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                return uri.AbsoluteUri;

            if (!value.Contains(' ') && MailAddress.TryCreate(value, out MailAddress? mail) && mail.Address == value)
                return "mailto:" + mail.Address;

            if (Phone().IsMatch(value))
                return "tel:" + string.Concat(value.Where(c => char.IsAsciiDigit(c) || c == '+'));

            return null;
        }

        // At least six digits, with the separators people write in phone numbers.
        [GeneratedRegex(@"^\+?[\d\s().-]{6,}$")]
        private static partial Regex Phone();
    }
}
