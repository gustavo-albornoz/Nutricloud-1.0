using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using System.Web.UI;

namespace nutricloud_webforms
{
    public class Global : System.Web.HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {

        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception exception = Server.GetLastError();
            System.Diagnostics.Trace.TraceError(exception.ToString());

            // Si la que falla es la propia pagina de error (por ejemplo, porque el error
            // ocurre en todas las peticiones), redirigir de nuevo a ella genera un bucle
            // infinito (ERR_TOO_MANY_REDIRECTS). En ese caso dejamos que ASP.NET maneje
            // el error con <customErrors>.
            if (Request.Path.EndsWith("/Error.aspx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Server.ClearError();
            Response.Redirect("~/Error.aspx");
        }
    }
}