using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web;

namespace nutricloud_webforms.Repositories
{
    /// <summary>
    /// Valida los archivos subidos por los FileUpload de recetas, notas y foto de perfil antes de
    /// guardarlos en ~/Content/img/..., que está dentro del webroot. Sin esta validación, cualquier
    /// usuario autenticado podía subir un archivo con cualquier extensión (ej. .aspx) a una carpeta
    /// servida por IIS.
    /// </summary>
    public static class ImagenUploadHelper
    {
        private static readonly string[] ExtensionesPermitidas = { ".jpg", ".jpeg", ".png", ".gif" };
        private const long TamanioMaximoBytes = 5 * 1024 * 1024; // 5 MB

        public static bool EsImagenValida(HttpPostedFile archivo, out string error)
        {
            string extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();

            if (!ExtensionesPermitidas.Contains(extension))
            {
                error = "Formato de imagen no permitido. Usá JPG, PNG o GIF.";
                return false;
            }

            if (archivo.ContentLength <= 0 || archivo.ContentLength > TamanioMaximoBytes)
            {
                error = "La imagen no puede superar los 5 MB.";
                return false;
            }

            try
            {
                // Si el contenido no es realmente una imagen decodificable, Image.FromStream tira
                // excepción. Esto evita que un ejecutable renombrado con extensión de imagen pase la
                // validación anterior (que solo mira el nombre del archivo).
                using (var imagen = Image.FromStream(archivo.InputStream))
                {
                }
            }
            catch
            {
                error = "El archivo no es una imagen válida.";
                return false;
            }
            finally
            {
                archivo.InputStream.Position = 0;
            }

            error = null;
            return true;
        }
    }
}
