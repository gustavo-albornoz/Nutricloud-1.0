using System;
using System.Collections.Generic;
using System.Linq;
using nutricloud_webforms.DataBase;

namespace nutricloud_webforms.Repositories
{
    public class RecetaRepository
    {
        private nutricloudEntities c = new nutricloudEntities();

        public List<usuario_receta> Listar()
        {
            return (from ur in c.usuario_receta select ur).ToList();
        }

        public usuario_receta getReceta(int id)
        {
            return c.usuario_receta.Find(id);
        }

        public void addReceta(usuario_receta receta)
        {
            c.usuario_receta.Add(receta);
            c.SaveChanges();
        }

        public void updateReceta(usuario_receta receta)
        {
            c.Entry(receta);
            c.SaveChanges();
        }

        public void deleteReceta(usuario_receta receta)
        {
            c.usuario_receta.Remove(receta);
            c.SaveChanges();
        }
    }
}
