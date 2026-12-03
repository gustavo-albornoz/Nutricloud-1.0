# NutriCloud

Aplicación web de seguimiento nutricional para pacientes y profesionales: diario de
alimentos, reportes de nutrientes (con exportación a PDF), recetas, blog de notas, muro
social con seguidores y mensajería entre usuarios.

## Stack

- ASP.NET WebForms sobre **.NET Framework 4.7.2**
- Entity Framework 6 (modelo Database First, `.edmx`)
- SQL Server
- Librerías principales: Select.Pdf (exportación de reportes), Newtonsoft.Json,
  HtmlSanitizer (sanitizado de HTML en recetas/notas), jqPlot (gráficos)

## Estructura del repositorio

```
nutricloud-webforms.sln        Solución de Visual Studio
nutricloud-webforms/
  pages/                       Páginas .aspx (diario, reportes, recetas, notas, perfil, ...)
  User_Control/                Controles de usuario (login, mensajes, ...)
  Repositories/                Acceso a datos y helpers (seguridad, sanitizado, uploads)
  DataBase/                    Modelo EF generado (NO versionado, ver paso 4)
scripts-bd/                    Scripts SQL de creación de tablas, datos y stored procedures
```

---

# Cómo levantar el proyecto en un entorno local

## ⚠️ Antes de empezar

La carpeta `nutricloud-webforms/DataBase/` (el `.edmx` de Entity Framework y todas las
clases generadas: `usuario.cs`, `usuario_receta.cs`, `blog_nota.cs`, etc.) está en
`.gitignore` y **no está en el repo**. El proyecto **no va a compilar** hasta que la
regenerés desde tu base local (paso 4). No es un paso opcional.

## 1. Prerrequisitos

- Visual Studio (2017/2019/2022) con los workloads **".NET desktop development"** y
  **"ASP.NET and web development"** (trae IIS Express y las herramientas de Entity
  Framework 6).
- Targeting pack de **.NET Framework 4.7.2** (si Visual Studio se queja de que falta,
  instalalo desde el Visual Studio Installer; Windows 10/11 ya trae el runtime 4.8, que es
  compatible).
- SQL Server Express / LocalDB / Developer Edition instalado localmente.
- Opcional: SQL Server Management Studio, para correr los scripts más fácil.

## 2. Crear la base de datos

Los scripts en `scripts-bd/` **no crean la base**, asumen que `nutricloud` ya existe
(empiezan con `use nutricloud`). Entonces primero:

```sql
CREATE DATABASE nutricloud;
```

Después corré, **en este orden**, contra esa base:

1. `1 - Creacion de tablas.sql` (crea todas las tablas)
2. `2.1 - Insercion de datos en general.sql`
3. `2.2 - Inserta datos de alimentos (supuestamente anda).sql` (pesado, ~2 MB, puede tardar)
4. `2.3 - Inserta datos de diario.sql`
5. Los 6 stored procedures:
   - `sp_alimento_diario.sql`
   - `sp_listar_alimento_dia.sql`
   - `sp_listar_alimento_quincena.sql`
   - `sp_notificacion_blog_nota_insertar.sql`
   - `sp_notificacion_blog_nota_obtener.sql`
   - `sp_notificacion_blog_nota_obtener_cantidad_notificaciones_no_leidas.sql`
6. `3 - Agrega bloqueo por intentos fallidos de login.sql` — agrega las columnas
   `intentos_fallidos` y `f_bloqueo_hasta` a `usuario` (necesarias para el login). Si
   corriste `1 - Creacion de tablas.sql` ya actualizado no es necesario: ese script es
   para bases creadas antes de este cambio. Es idempotente, así que correrlo de más no
   rompe nada.

**No ejecutes** `Script datos completos (no va, pero no eliminar por ahora).sql` — está
marcado como roto.

`Script datos completos.sql` es un set de datos alternativo (usuarios "Daniela",
"Marcelo", etc.). Usá **uno u otro** (ese o el combo `2.1`+`2.2`+`2.3`), no los dos
juntos, o vas a chocar con las mismas claves primarias.

Las contraseñas en los INSERT ya están hasheadas (SHA1, formato legado que la app
sigue aceptando), así que no vas a poder loguearte con esos usuarios sin conocer la
clave en texto plano. Lo más simple es **registrar un usuario nuevo** desde la propia
app una vez levantada.

## 3. Ajustar `Web.config`

Editá `nutricloud-webforms/Web.config`, sección `connectionStrings`, y cambiá:

```
data source=WIN-JG3HPLHUK3A\SQLEXPRESS
```

por tu instancia local, por ejemplo:

```
data source=.\SQLEXPRESS;initial catalog=nutricloud;integrated security=True
```

o si usás LocalDB: `data source=(localdb)\MSSQLLocalDB`.

## 4. Regenerar el modelo de Entity Framework

En Visual Studio, con el proyecto abierto:

1. Click derecho en el proyecto → **Add → New Item → ADO.NET Entity Data Model**.
2. Nombralo `DataBaseModel` y ubicalo en una carpeta `DataBase` (así coincide con las
   referencias del `.csproj`).
3. Elegí **"EF Designer from database"**, conectate a tu `nutricloud` local, seleccioná
   **Entity Framework 6.x**.
4. Importá todas las tablas, vistas y stored procedures.

Esto genera `DataBaseModel.edmx`, `DataBaseModel.cs`, `DataBaseModel.Designer.cs`,
`DataBaseModel.Context.cs` y una clase por tabla — lo que usan los `Repositories/*.cs`.

## 5. Restaurar paquetes NuGet

Al abrir la solución, Visual Studio debería ofrecer restaurar automáticamente. Si no:
click derecho en la solución → **Restore NuGet Packages**.

Además, instalá el paquete `HtmlSanitizer` (usado para sanear el HTML de recetas/notas y
evitar XSS): en **Tools → NuGet Package Manager → Package Manager Console**, corré:

```
Install-Package HtmlSanitizer
```

No está agregado a mano en `packages.config` porque trae varias dependencias
transitivas (AngleSharp, AngleSharp.Css, System.Collections.Immutable) que NuGet tiene
que resolver él mismo.

## 6. Compilar y correr

- Marcá `nutricloud-webforms` como **Startup Project**.
- F5. Levanta con IIS Express en `http://localhost:20676/` (puerto definido en el
  `.csproj`).
- La página inicial (`Default.aspx`) tiene login/registro — registrá un usuario nuevo
  tipo "paciente" o "profesional" para probar.

## Notas

- El proyecto se subió de .NET Framework 4.5.2 a **4.7.2** para poder usar una versión
  mantenida de HtmlSanitizer, que no soporta 4.5.2.
- Las contraseñas nuevas se guardan con PBKDF2 + salt por usuario; las cuentas con hash
  SHA1 legado siguen pudiendo loguearse.
- Después de varios intentos fallidos de login la cuenta se bloquea temporalmente.
- Los errores no controlados se registran con `Trace` y redirigen a `Error.aspx`.
