using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using nutricloud_webforms.DataBase;

namespace nutricloud_webforms.Repositories
{
    public class IngestaRepository
    {
        private nutricloudEntities c = new nutricloudEntities();

        public usuario_idr GetIDR(int id)
        {
            return (from i in c.usuario_idr where id == i.id_usuario select i).FirstOrDefault();
        }

        public void InsertarIngesta(usuario_idr ingesta)
        {
            c.usuario_idr.Add(ingesta);
            c.SaveChanges();
        }

        public void ActualizarIngesta(usuario_idr ingesta)
        {
            c.Entry(ingesta);
            c.SaveChanges();
        }

        public void BorrarIngesta(usuario_idr ingesta)
        {
            c.usuario_idr.Remove(ingesta);
            c.SaveChanges();
        }

    }
}
