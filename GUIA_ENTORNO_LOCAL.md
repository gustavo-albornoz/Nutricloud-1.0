# Guía para levantar NutriCloud en un entorno local

Proyecto ASP.NET WebForms (.NET Framework 4.7.2) + Entity Framework 6 + SQL Server.

## ⚠️ Antes de empezar

La carpeta `nutricloud-webforms/DataBase/` (el `.edmx` de Entity Framework y todas las
clases generadas: `usuario.cs`, `usuario_receta.cs`, `blog_nota.cs`, etc.) está en
`.gitignore` y **no está en el repo**. El proyecto **no va a compilar** hasta que la
regenerés desde tu base local (paso 4). No es un paso opcional.

## 1. Prerrequisitos

- Visual Studio (2017/2019/2022) con los workloads **".NET desktop development"** y
  **"ASP.NET and web development"** (trae IIS Express y las herramientas de Entity
  Framework 6).
- SQL Server Express / LocalDB / Developer Edition instalado localmente, versión
  **2016 SP1 o posterior** (los scripts usan `DROP ... IF EXISTS` y `CREATE OR ALTER`).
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
   `intentos_fallidos` y `f_bloqueo_hasta` a `usuario` (necesarias para el login; si
   corriste `1 - Creacion de tablas.sql` ya actualizado no es necesario, ese script es
   para bases creadas antes de este cambio).

Todos los scripts se pueden volver a correr sin problemas: `1 - Creacion de tablas.sql`
borra las tablas solo si existen (sirve para resetear la base, **borra todos los
datos**), y los stored procedures usan `CREATE OR ALTER`.

Los scripts de datos traen las fechas en formato año-día-mes (`2016-31-07`), porque se
generaron en un servidor en español. Por eso empiezan con `SET DATEFORMAT ydm`: no lo
saques, o fallan (o cargan las fechas con día y mes invertidos) en un SQL Server en inglés.

### Alternativa: correrlos por línea de comandos con `sqlcmd`

Si no usás SSMS, desde la raíz del repo en PowerShell (ajustá `-S` a tu instancia). Los
scripts no comparten codificación, por eso algunos llevan `-f`:

```powershell
$S = ".\SQLEXPRESS"
sqlcmd -S $S -E -C -b -Q "CREATE DATABASE nutricloud"
sqlcmd -S $S -E -C -b -f65001 -i "scripts-bd\1 - Creacion de tablas.sql"
sqlcmd -S $S -E -C -b -f1252  -i "scripts-bd\2.1 - Insercion de datos en general.sql"
sqlcmd -S $S -E -C -b         -i "scripts-bd\2.2 - Inserta datos de alimentos (supuestamente anda).sql"
sqlcmd -S $S -E -C -b -f65001 -i "scripts-bd\2.3 - Inserta datos de diario.sql"
Get-ChildItem scripts-bd\sp_*.sql | ForEach-Object { sqlcmd -S $S -E -C -b -i $_.FullName }
sqlcmd -S $S -E -C -b -f65001 -i "scripts-bd\3 - Agrega bloqueo por intentos fallidos de login.sql"
```

Escribí `-f65001` pegado (sin espacio): con algunas versiones de `sqlcmd` la forma
`-f 65001` combinada con otras opciones da "Unexpected argument".

**No ejecutes** `Script datos completos (no va, pero no eliminar por ahora).sql` — los
propios devs lo marcaron como roto.

`Script datos completos.sql` es un set de datos alternativo (usuarios "Daniela",
"Marcelo", etc.). Usá **uno u otro** (ese o el combo `2.1`+`2.2`+`2.3`), no los dos
juntos, o vas a chocar con las mismas claves primarias.

Las contraseñas en los INSERT ya están hasheadas (SHA1), así que no vas a poder
loguearte con esos usuarios sin conocer la clave en texto plano. Lo más simple es
**registrar un usuario nuevo** desde la propia app una vez levantada.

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

Es un cambio de tu máquina: **no lo commitees**, o le cambiás la conexión al resto del
equipo.

## 4. Regenerar el modelo de Entity Framework

En Visual Studio, con el proyecto abierto:

1. Click derecho en el proyecto → **Add → New Item → ADO.NET Entity Data Model**.
2. Nombralo `DataBaseModel` y ubicalo en una carpeta `DataBase` (así coincide con las
   referencias del `.csproj`).
3. Elegí **"EF Designer from database"**, conectate a tu `nutricloud` local, seleccioná
   **Entity Framework 6.x**. Cuando pida el nombre de la conexión en `Web.config`, poné
   **`nutricloudEntities`** (el nombre que ya tiene la conexión del paso 3 y que usa el
   código).
4. Importá todas las tablas, vistas y stored procedures.

Esto genera `DataBaseModel.edmx`, `DataBaseModel.cs`, `DataBaseModel.Designer.cs`,
`DataBaseModel.Context.cs` y una clase por tabla — lo que usan los `Repositories/*.cs`.

## 5. Restaurar paquetes NuGet

Al abrir la solución, Visual Studio debería ofrecer restaurar automáticamente. Si no:
click derecho en la solución → **Restore NuGet Packages**.

## 6. Compilar y correr

- Instalá el paquete `HtmlSanitizer` (usado para sanear el HTML de recetas/notas y
  evitar XSS): en Visual Studio, **Tools → NuGet Package Manager → Package Manager
  Console**, y corré:
  ```
  Install-Package HtmlSanitizer
  ```
  No lo agregué a mano en `packages.config` porque trae varias dependencias
  transitivas (AngleSharp, AngleSharp.Css, System.Collections.Immutable) que NuGet
  tiene que resolver él mismo.
- Marcá `nutricloud-webforms` como **Startup Project**.
- F5. Levanta con IIS Express en `http://localhost:20676/` (puerto definido en el
  `.csproj`).
- La página inicial (`Default.aspx`) tiene login/registro — registrá un usuario nuevo
  tipo "paciente" o "profesional" para probar.

## Notas finales

- El proyecto apunta a **.NET Framework 4.7.2** (se subió desde 4.5.2 para poder usar
  una versión mantenida de HtmlSanitizer, que no soporta 4.5.2). Si Visual Studio se
  queja de que falta ese target pack, instalalo desde el Visual Studio Installer —
  Windows 10/11 ya trae el 4.8 instalado, que es compatible.
