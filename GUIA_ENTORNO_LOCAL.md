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

## 3. Restaurar paquetes NuGet (antes de generar el modelo)

Abrí la solución en Visual Studio. Si no ofrece restaurar los paquetes automáticamente:
click derecho en la solución → **Restore NuGet Packages**.

Hacelo **antes** del paso 4: el asistente de Entity Framework necesita encontrar el
paquete `EntityFramework` 6.1.3 que usa el proyecto. Si no lo encuentra, instala otra
versión por su cuenta y te modifica `packages.config`.

`HtmlSanitizer` (sanea el HTML de recetas y notas para evitar XSS) y sus dependencias ya
están en `packages.config`: se descargan con la restauración, no hay que instalar nada a
mano.

> ⚠️ **Restaurá, no actualices.** No uses "Update" / "Actualizar todo" en el administrador
> de NuGet. Con las versiones nuevas de Application Insights (3.x, que trae OpenTelemetry
> y Azure Monitor), la app tira una excepción en cada petición porque exige una cadena de
> conexión de Azure, y en el navegador se ve como `ERR_TOO_MANY_REDIRECTS`. Si actualizás
> un paquete, que sea uno puntual, en una branch aparte y probando la app después.

## 4. Generar el modelo de Entity Framework (y la conexión a la base)

El asistente de Visual Studio genera las entidades conectándose a tu base local, y de paso
escribe la conexión en `Web.config`. No hace falta editar la conexión a mano.

Las instrucciones están probadas en **Visual Studio 2026**; en 2019/2022 los menús son los
mismos.

### 4.1. Limpiar las referencias viejas del `.csproj`

El `.csproj` del repo ya lista `DataBase\DataBaseModel.edmx` y todas sus clases, pero esos
archivos no están en el repo. Visual Studio muestra la carpeta `DataBase` igual, y si
abrís el `.edmx` aparece **vacío**. Si agregás el modelo encima de eso, el asistente choca
con esas referencias. Entonces:

1. En el Explorador de soluciones, click derecho en la carpeta **`DataBase`** →
   **Exclude From Project** (Excluir del proyecto).
2. **Guardá todo (Ctrl+Shift+S)**. Visual Studio no escribe el `.csproj` hasta que
   guardás; sin esto las referencias viejas siguen ahí.

La carpeta desaparece del Explorador de soluciones y no vuelve a aparecer (ni con "Show All
Files"), porque en el disco nunca existió. Es lo esperado: la creás de nuevo en el paso 4.3.

### 4.2. Vaciar la conexión en `Web.config`

En `nutricloud-webforms/Web.config`, borrá la línea `<add name="nutricloudEntities" ... />`
y dejá la sección vacía:

```xml
<connectionStrings>
</connectionStrings>
```

¿Por qué? El código usa `new nutricloudEntities()`, así que la conexión **tiene** que
llamarse exactamente `nutricloudEntities`. Si ya existe una con ese nombre (la del repo
apunta a `WIN-JG3HPLHUK3A\SQLEXPRESS`, la PC de otro dev), el asistente no la ofrece como
opción y al crear una nueva propone `nutricloudEntities1`, con lo que el proyecto no
compila.

Si Visual Studio avisa que `Web.config` cambió fuera del editor, elegí **Reload**.

### 4.3. Correr el asistente

1. Click derecho en el **proyecto** `nutricloud-webforms` (no en la solución) →
   **Add → New Folder** → `DataBase`.
2. Click derecho en la carpeta `DataBase` → **Add → New Item…**. Si se abre la ventana
   compacta, hacé click en **"Show all templates"**. Buscá **`ADO.NET`**, elegí
   **ADO.NET Entity Data Model**, nombre **`DataBaseModel`** → **Add**.

   Si la plantilla no aparece, falta el componente **"Entity Framework 6 tools"**:
   instalalo desde el Visual Studio Installer (pestaña *Individual components*).
3. Elegí **"EF Designer from database"** → Next. **No** elijas "Empty EF Designer model":
   esa opción genera un `.edmx` vacío.
4. **New Connection…** (si pregunta el origen de datos: **Microsoft SQL Server**):
   - **Server name:** tu instancia, por ejemplo `.\SQLEXPRESS` o `(localdb)\MSSQLLocalDB`.
   - **Authentication:** Windows Authentication.
   - **Trust Server Certificate:** ✅ tildado. Sin esto, Visual Studio 2022/2026 rechaza el
     certificado autofirmado de SQL Express. Si en su lugar ves **Encrypt**, ponelo en
     *Optional* o *False*.
   - **Database name:** `nutricloud`.
   - **Test Connection** → OK.
5. Abajo, en **"Save connection settings in Web.config as:"**, tiene que decir exactamente
   **`nutricloudEntities`**. Corregilo a mano si propone otra cosa.

   Si ya terminaste el asistente y quedó como `nutricloudEntities1` (vas a ver 13 errores
   de compilación `'nutricloudEntities' no se encontró`), no hace falta repetirlo: cambiá
   `nutricloudEntities1` por `nutricloudEntities` en `DataBase\DataBaseModel.Context.cs`
   (3 veces), en `DataBase\DataBaseModel.edmx` (2 veces) y en `Web.config`. Si en
   `Web.config` quedó además la conexión vieja con ese nombre, borrala.
6. Next → **Entity Framework 6.x** → Next.
7. En la selección de objetos:
   - Tildá **Tables**, **Views** y **Stored Procedures and Functions** completos.
   - ❌ **Destildá "Pluralize or singularize generated object names"**. El código usa
     los nombres de las tablas tal cual, en singular (`c.usuario`, `c.alimento`,
     `c.blog_nota`); si los pluraliza, no compila.
   - ✅ "Include foreign key columns in the model".
   - ✅ "Import selected stored procedures and functions into the entity model".
   - Model Namespace: dejá el que propone.
8. **Finish**. Si aparece una advertencia de seguridad sobre "running this text template",
   aceptala: es el generador de las clases. Los warnings de que la vista `v_usuario_muro`
   no tiene clave primaria son normales.

### 4.4. Verificar

Guardá todo y compilá (**Ctrl+Shift+B**). En `DataBase/` tiene que haber
`DataBaseModel.edmx`, `DataBaseModel.Context.cs`, `DataBaseModel.cs`,
`DataBaseModel.Designer.cs`, una clase por tabla (`usuario.cs`, `alimento.cs`,
`blog_nota.cs`, ...), `v_usuario_muro.cs` y los `sp_*_Result.cs`.

Antes de commitear:
- **No commitees `Web.config`**: tiene tu conexión local. Para que git deje de mostrarlo
  como modificado y no lo subas por accidente, corré desde la raíz del repo:
  ```
  git update-index --skip-worktree nutricloud-webforms/Web.config
  ```
  Tu conexión sigue en el archivo y la app la usa igual; git simplemente ignora tus
  cambios locales. **No lo agregues al `.gitignore`**: como el archivo ya está
  versionado, esa regla no tiene efecto, y además `Web.config` tiene configuración que
  todos necesitan (paquetes, módulos, redirecciones).

  Si alguien cambia `Web.config` en el repo, el `pull` te va a avisar que tenés cambios
  locales en ese archivo. En ese caso:
  ```
  git update-index --no-skip-worktree nutricloud-webforms/Web.config
  git stash
  git pull
  git stash pop
  git update-index --skip-worktree nutricloud-webforms/Web.config
  ```
  (si el `stash pop` da conflicto, quedate con la versión del repo y volvé a poner tu
  conexión).
- **El `.csproj`**: el asistente vuelve a agregar las entradas de `DataBase\` que sacaste
  en el 4.1, así que el diff debería quedar casi vacío. Si solo cambian esas entradas
  (orden, una clase de más o de menos), descartá el cambio con
  `git checkout -- nutricloud-webforms/nutricloud-webforms.csproj`.
- La carpeta `DataBase/` está en `.gitignore` a propósito: no la fuerces al repo.

## 5. Compilar y correr

- Marcá `nutricloud-webforms` como **Startup Project**.
- Compilá (**Ctrl+Shift+B**) y fijate que la *Error List* no tenga errores antes de
  correr.
- F5. Levanta con IIS Express en `http://localhost:20676/` (puerto definido en el
  `.csproj`).
- La página inicial (`Default.aspx`) tiene login/registro — registrá un usuario nuevo
  tipo "paciente" o "profesional" para probar.

## 6. Problemas comunes

- **"No se pudo cargar el tipo 'nutricloud_webforms.Global'"** al abrir el sitio: la
  compilación falló y IIS Express levantó igual, sin la DLL del sitio. Mirá la *Error
  List* de Visual Studio: casi siempre es el modelo de Entity Framework (paso 4) sin
  generar o con el nombre de contexto equivocado.
- **`ERR_TOO_MANY_REDIRECTS`** o la página de error en cada pantalla: hay una excepción
  que ocurre en todas las peticiones. Abrí `http://localhost:20676/Error.aspx`
  directamente: en local muestra la excepción real con el detalle. La causa más
  probable es haber actualizado paquetes NuGet (ver la advertencia del paso 3).
- **El asistente de EF no encuentra la base / error de certificado:** revisá que esté
  tildado *Trust Server Certificate* (paso 4.3) y que el servicio de SQL Server esté
  corriendo.

## Notas finales

- El proyecto apunta a **.NET Framework 4.7.2** (se subió desde 4.5.2 para poder usar
  una versión mantenida de HtmlSanitizer, que no soporta 4.5.2). Si Visual Studio se
  queja de que falta ese target pack, instalalo desde el Visual Studio Installer —
  Windows 10/11 ya trae el 4.8 instalado, que es compatible.
- Al restaurar NuGet aparece el warning `NU1903` porque `Newtonsoft.Json` 9.0.1 tiene una
  vulnerabilidad conocida. No impide compilar ni correr; actualizarlo queda pendiente
  (hacerlo en una branch aparte, ver el paso 3).
