using Ganss.Xss;

namespace nutricloud_webforms.Repositories
{
    /// <summary>
    /// El cuerpo de recetas y notas se edita con TinyMCE (ValidateRequestMode="Disabled" en el
    /// TextBox correspondiente) y se renderiza con .InnerHtml, así que el HTML que escribe el
    /// autor se interpreta literalmente en el navegador de quien lo lee. Sin sanitizar, cualquiera
    /// que pueda crear una receta o nota puede inyectar <script> u otros vectores de XSS que se
    /// ejecutan para todo el que la visite.
    /// </summary>
    public static class HtmlSanitizerHelper
    {
        public static string Sanitizar(string html)
        {
            if (string.IsNullOrEmpty(html))
                return html;

            var sanitizer = new HtmlSanitizer();
            return sanitizer.Sanitize(html);
        }
    }
}
