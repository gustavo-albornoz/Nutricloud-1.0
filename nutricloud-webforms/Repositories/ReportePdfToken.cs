using System;
using System.Security.Cryptography;
using System.Text;

namespace nutricloud_webforms.Repositories
{
    /// <summary>
    /// ReportesPDF.aspx se renderiza a través de SelectPdf (HtmlToPdf.ConvertUrl), que hace su
    /// propia petición HTTP sin las cookies de sesión del usuario que pidió el PDF. Por eso esa
    /// página no puede autenticarse por sesión como el resto del sitio: necesita un dato en la URL
    /// que le diga para qué usuario generar el reporte.
    ///
    /// Este token firma ese id de usuario (con expiración corta) para que solo pueda usarse el
    /// que generó Reportes.aspx al momento de pedir la descarga, y no cualquier id adivinado en la URL.
    /// </summary>
    public static class ReportePdfToken
    {
        private const int ValidezSegundos = 60;
        private static readonly byte[] Clave = GenerarClave();
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // DateTimeOffset.ToUnixTimeSeconds() no existe en .NET Framework 4.5.2 (se agregó en 4.6).
        private static long AhoraUnix()
        {
            return (long)(DateTime.UtcNow - Epoch).TotalSeconds;
        }

        private static byte[] GenerarClave()
        {
            byte[] clave = new byte[32];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(clave);
            }
            return clave;
        }

        public static string Generar(int idUsuario)
        {
            long expira = AhoraUnix() + ValidezSegundos;
            string firma = Firmar(idUsuario, expira);

            return idUsuario + "." + expira + "." + firma;
        }

        /// Devuelve el id de usuario si el token es válido y no expiró, o null en cualquier otro caso.
        public static int? Validar(string token)
        {
            if (string.IsNullOrEmpty(token))
                return null;

            string[] partes = token.Split('.');
            if (partes.Length != 3)
                return null;

            int idUsuario;
            long expira;
            if (!int.TryParse(partes[0], out idUsuario) || !long.TryParse(partes[1], out expira))
                return null;

            if (!SonIguales(Firmar(idUsuario, expira), partes[2]))
                return null;

            if (AhoraUnix() > expira)
                return null;

            return idUsuario;
        }

        private static string Firmar(int idUsuario, long expira)
        {
            using (var hmac = new HMACSHA256(Clave))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(idUsuario + "." + expira));
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        // Comparación en tiempo constante para no filtrar información por timing attack.
        private static bool SonIguales(string a, string b)
        {
            if (a.Length != b.Length)
                return false;

            int diferencia = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diferencia |= a[i] ^ b[i];
            }

            return diferencia == 0;
        }
    }
}
