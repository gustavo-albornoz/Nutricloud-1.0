using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using nutricloud_webforms.DataBase;
using nutricloud_webforms.Models;

namespace nutricloud_webforms.Repositories
{
    public class FavoritosRepository
    {
        private nutricloudEntities c = new nutricloudEntities();


        public List<usuario_alimento_favorito> Listar()
        {
            var list = (from bn in c.usuario_alimento_favorito select bn).ToList();
            return list;
        }

        public usuario_alimento_favorito get(int id)
        {
            return c.usuario_alimento_favorito.Find(id);
        }

        public void add(usuario_alimento_favorito fav)
        {
            c.usuario_alimento_favorito.Add(fav);
            c.SaveChanges();
        }

        public void update(usuario_alimento_favorito fav)
        {
            c.Entry(fav);
            c.SaveChanges();
        }

        public void delete(usuario_alimento_favorito fav)
        {
            c.usuario_alimento_favorito.Remove(fav);
            c.SaveChanges();
        }

        public usuario_alimento_favorito BuscarAliFav(int id1,int id2)
        {

           var resultado = (from a in c.usuario_alimento_favorito where a.id_alimento == id1 && a.id_usuario == id2 select a).FirstOrDefault();

            return resultado;
        }

        public List<Favorito> ListarFavoritos(int idusu)
        {
            var resultado = (from a in c.usuario_alimento_favorito join b in c.alimento on a.id_alimento equals b.id_alimento where a.id_usuario == idusu select b).ToList();

            List<Favorito> favoritos = new List<Favorito>();

            foreach (alimento r in resultado)
            {
                Favorito favorito = new Favorito();
                favorito.nombre = r.nombre_alimento;
                favorito.id = r.id_alimento;
                favorito.kcal = r.energia_kcal;
                favoritos.Add(favorito);
            }

            return favoritos;
        }
    }
}
