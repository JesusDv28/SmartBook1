using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace SmartBook.Aplicacion.Extensions
{
    public static class StringExtensions
    {
        public static string Sanitize(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            var decoded = HttpUtility.HtmlDecode(input);
            string clean = Regex.Replace(decoded, "<.*?>", string.Empty);
            clean = Regex.Replace(clean, "(?i)script|onerror|onload|alert|eval|javascript", string.Empty);

            return clean.Trim();
        }

        public static string RemoveAccents(this string texto)
        {
            var acentos = new Dictionary<char, char>
            {
                { 'á', 'a' }, { 'é', 'e' }, { 'í', 'i' }, { 'ó', 'o' }, { 'ú', 'u' },
                { 'Á', 'A' }, { 'É', 'E' }, { 'Í', 'I' }, { 'Ó', 'O' }, { 'Ú', 'U' }
            };

            var sb = new StringBuilder();
            foreach (char c in texto)
                sb.Append(acentos.ContainsKey(c) ? acentos[c] : c);

            return sb.ToString();
        }
    }
}
