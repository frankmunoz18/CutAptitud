# CutAptitud

![ArcGIS Pro 3.7+](https://img.shields.io/badge/ArcGIS%20Pro-3.7%2B-2C7AC3)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Licencia MIT](https://img.shields.io/badge/licencia-MIT-green)

Add-In para **ArcGIS Pro** que recorta un polígono de interés (predio, grupo de predios, resguardo, etc.) contra las capas de **Zonificación de Aptitud** y **Frontera Agrícola** de la UPRA, y guarda los recortes en una geodatabase de salida.

Trabajo de grado (monografía) de la **Especialización en Sistemas de Información Geográfica**, Universidad Distrital Francisco José de Caldas, Bogotá, 2024.

- **Autores:** Juan Mateo Aristizabal Henao · Frank Stiven Muñoz Duitama
- **Director:** MSc. Salomón Einstein Ramírez Fernández
- **Informe completo:** [`informe/MunozDuitamaFrankStiven2024.pdf`](informe/MunozDuitamaFrankStiven2024.pdf)

> *English summary at the end of this file.*

## Contenido

1. [Requisitos](#requisitos)
2. [Instalación](#instalación)
3. [Uso](#uso)
4. [Datos de prueba](#datos-de-prueba-pruebas)
5. [Arquitectura (MVVM)](#arquitectura-mvvm)
6. [Cambiar o agregar capas](#cambiar-o-agregar-capas)
7. [Limitaciones conocidas](#limitaciones-conocidas)
8. [Estructura del proyecto](#estructura-del-proyecto)
9. [Firma digital del Add-In (opcional)](#firma-digital-del-add-in-opcional)
10. [Créditos y cómo citar](#créditos-y-cómo-citar)
11. [Licencia](#licencia)
12. [Historial de versiones](#historial-de-versiones)

---

## Requisitos

| Componente | Versión |
|---|---|
| Windows | 10 / 11 (64 bits) |
| ArcGIS Pro | **3.7 o superior**, instalado en `C:\Program Files\ArcGIS\Pro` |
| .NET SDK | **10** o superior |
| Visual Studio | 2022 / 2026 con la carga de trabajo *Desarrollo de escritorio de .NET* |
| ArcGIS Pro SDK for .NET (extensión de Visual Studio) | Opcional: solo se necesita para crear proyectos nuevos |

## Instalación

### 1. Clonar el repositorio en `C:\CutAptitud_2`

El Add-In lee su archivo de configuración desde **`C:\CutAptitud_2\ArchivoPrueba.json`**, y ese archivo apunta a los datos de prueba en `C:\CutAptitud_2\Pruebas`. Por eso hay que clonar exactamente en esa carpeta:

```bash
git clone https://github.com/frankmunoz18/CutAptitud.git C:\CutAptitud_2
```

> Si prefieres otra carpeta, consulta [Cambiar la ubicación del JSON](#cambiar-la-ubicación-del-json).

### 2. Compilar

Abre `cutapitud_2.sln` en Visual Studio y ejecuta **Compilar → Compilar solución**. También puedes compilar desde una terminal:

```bash
dotnet build cutapitud_2.sln
```

La compilación genera `bin\Debug\net10.0-windows\cutapitud_2.esriAddinX` y lo instala automáticamente en ArcGIS Pro. Para depurar, pulsa **F5**: el perfil de `Properties\launchSettings.json` abre `ArcGISPro.exe` con el depurador conectado.

### 3. Instalar (si no se instaló al compilar)

Haz doble clic en `cutapitud_2.esriAddinX` y pulsa **Install Add-In**. Después **reinicia ArcGIS Pro**.

## Uso

1. Abre ArcGIS Pro con un **mapa activo**.
2. Agrega al mapa el polígono de interés. Para probar puedes usar `Pruebas\SHP\251750000000000060825000000000.shp`, un predio en Chía (Cundinamarca).
3. Crea o elige una **geodatabase de archivos (.gdb) de salida**. Usa una GDB vacía en cada ejecución (ver [Limitaciones conocidas](#limitaciones-conocidas)).
4. En la pestaña **Add-In**, pulsa **CutAptitud**.
5. En la ventana:
   - **Polígono Interés:** elige la capa en el desplegable (solo aparecen las capas de polígonos del mapa activo).
   - **GDB Salida Resultados:** pulsa `...` y selecciona la GDB de salida.
   - Marca uno o varios grupos: **Frontera Agrícola** (grupo `FronteraAgricola` del JSON), **Zonificaciones** (grupo `Zonificaciones`) o **Seguridad Alimentaria** (grupo `SeguidadAlimentaria`).
6. Pulsa **Generar Recorte**. Por cada capa se crea en la GDB de salida una Feature Class `Resultado_<nombre_capa>` con el recorte y el área en hectáreas (`area_ha`).

<p align="center">
  <img src="docs/img/interfaz.png" alt="Ventana de CutAptitud" width="560"><br>
  <em>Ventana de CutAptitud. Elaboración propia, 2024.</em>
</p>

<p align="center">
  <img src="docs/img/resultado_frontera.png" alt="Resultado del recorte con la Frontera Agrícola" width="660"><br>
  <em>Recorte de un predio con la capa de Frontera Agrícola 2024 (<code>fa_2024</code>). Elaboración propia, 2024.</em>
</p>

## Datos de prueba (`Pruebas/`)

| Contenido | Descripción |
|---|---|
| `Zonificaciones.gdb` | 19 capas de Zonificación de Aptitud de la UPRA (las mismas que lista `ArchivoPrueba.json`) |
| `Frontera_Agricola_Jun2025.gdb` | Extracto de la Frontera Agrícola (junio 2025) para Chía y municipios vecinos |
| `SHP/251750000000000060825000000000.shp` | Polígono de prueba (predio en Chía) |
| `SHP/Aptitud_Fresa.shp` | Zonificación de aptitud de fresa en formato shapefile (solo para verla en el mapa: el Add-In no lee shapefiles como capa UPRA) |
| `251750000000000060119000000000.json` | Otro predio de prueba en formato GeoJSON |

Fuente de los datos: Unidad de Planificación Rural Agropecuaria (UPRA), [SIPRA](https://sipra.upra.gov.co/).

---

## Arquitectura (MVVM)

El Add-In es una ventana WPF (`ProWindow`) construida con el **ArcGIS Pro SDK for .NET** y organizada con el patrón **Modelo-Vista-VistaModelo (MVVM)**:

<p align="center">
  <img src="docs/img/mvvm.png" alt="Patrón MVVM en CutAptitud" width="100%"><br>
  <em>Patrón MVVM aplicado a CutAptitud. Elaboración propia, adaptado de Kaiser (2021).
  Fuente editable: <a href="docs/img/mvvm.svg"><code>docs/img/mvvm.svg</code></a>.</em>
</p>

- **Vista** (`Views/`): la interfaz en XAML. `Window.xaml` declara los controles y los enlaza (*binding*) a propiedades y comandos de la VistaModelo. El *code-behind* `Window.xaml.cs` asigna `DataContext = new CortarViewModel()`, llena el desplegable con las capas de polígonos del mapa activo y, al elegir una, escribe su URI en `SelectedPolygonUri`. `ShowWindow.cs` es el botón de la cinta que abre la ventana.
- **VistaModelo** (`ViewModels/CortarViewModels.cs`, clase `CortarViewModel`): la lógica de negocio. Expone los comandos `generar_recorte` y `guardar_resultado` (`RelayCommand`) y las propiedades enlazadas (`ruta_gdb_salida`, `FronteraAgricolaChecked`, `Top10Checked`, `SeguridadAlimentariaChecked`), que avisan a la Vista con `PropertyChanged`. Todo el acceso a datos corre dentro de `QueuedTask.Run`, en el hilo de ArcGIS Pro (MCT), como exige el SDK.
- **Modelo**: los datos. `ArchivoPrueba.json` guarda las rutas de las capas por grupo; `prueba.cs` define las clases (`Rootobject`, `FronteraAgricola`, `Zonificaciones`, `SeguidadAlimentaria`) a las que se deserializa ese JSON con Newtonsoft.Json; las geodatabases de la UPRA y la de salida se leen y escriben con `ArcGIS.Core.Data`.

### Qué pasa al pulsar *Generar Recorte*

1. `generar_recorte` valida que haya al menos un grupo marcado, un polígono elegido y una ruta que termine en `.gdb`.
2. `leer_json()` lee `ArchivoPrueba.json` **en cada ejecución** y devuelve una lista `(gdb, capa)` con las capas de los grupos marcados. Separa cada ruta en el último `\`.
3. Para cada capa, según su **nombre**:
   - Si empieza por `fa` o contiene `frontera`, es **Frontera Agrícola**: `crear_feature_class()` copia el esquema completo de la capa y `procesar_recorte_frontera()` copia todos los atributos y recalcula `area_ha`.
   - Si no, es **Zonificación**: `crear_individual_feature_class()` crea un esquema fijo (`gridcode`, `cultivo`, `aptitud`, `area_ha`) y `procesar_recorte_aptitud()` lo llena.
4. Cada polígono de interés se reproyecta al sistema de coordenadas de la capa UPRA (`GeometryEngine.Project`), se intersecta con cada entidad (`GeometryEngine.Intersection`) y el resultado se guarda con una `EditOperation`. El área es `Area / 10000` (hectáreas).

### Diagramas de diseño (informe del trabajo de grado)

En el informe, la clase **Interfaz** corresponde hoy a `Views/Window` y la clase **Logica** a `ViewModels/CortarViewModel`.

<p align="center">
  <img src="docs/img/diagrama_clases.png" alt="Diagrama de clases" width="620"><br>
  <em>Diagrama de clases. Elaboración propia, 2024.</em>
</p>

<p align="center">
  <img src="docs/img/diagrama_secuencia.png" alt="Diagrama de secuencia CU-01" width="720"><br>
  <em>Diagrama de secuencia del caso de uso CU-01 (generar recorte). Elaboración propia, 2024.</em>
</p>

---

## Cambiar o agregar capas

Las capas a recortar **no se eligen en la ventana**: se configuran en `ArchivoPrueba.json`, y cada clave del JSON debe existir como propiedad en las clases de `prueba.cs`.

```
ArchivoPrueba.json  ──(Newtonsoft.Json)──►  prueba.cs (Rootobject)  ──(reflexión)──►  leer_json()  ──►  lista (gdb, capa)
```

`leer_json()` recorre con reflexión **las propiedades de la clase de C#**, no las claves del JSON. Eso tiene dos consecuencias:

| Situación | Resultado |
|---|---|
| Clave en el JSON **sin** propiedad en `prueba.cs` | Se ignora en silencio: la capa nunca se recorta. |
| Propiedad en `prueba.cs` **sin** clave en el JSON | La propiedad queda en `null` y la ejecución **se detiene** con *"Error processing polygon: Object reference not set…"*. |
| Clave con valor vacío (`""`) | Se omite esa capa sin error. |
| Ruta a una GDB o capa que no existe | Aviso *"La capa … no se encontró"* y se continúa con las demás. |

### Requisitos de las capas UPRA

- Deben ser **Feature Classes de polígonos dentro de una geodatabase de archivos (.gdb)**. El código abre la GDB con `FileGeodatabaseConnectionPath`, así que no sirven shapefiles, GDB empresariales ni servicios web sin modificar el código.
- Deben estar en un **sistema de coordenadas proyectado en metros** (por ejemplo MAGNA-SIRGAS / Origen-Nacional, EPSG:9377), porque `area_ha` se calcula como `Area / 10000` en las unidades de la capa.
- **Frontera Agrícola:** el nombre de la capa debe empezar por `fa` (p. ej. `fa_2024`) o contener `frontera` (p. ej. `Frontera_Agricola_Jun2025`). `area_ha` solo se recalcula si la capa tiene ese campo.
- **Zonificación:** debe tener los campos `gridcode` (entero) y `aptitud` (texto de hasta 20 caracteres), y su nombre **no** debe empezar por `fa` ni contener `frontera` (si no, se trataría como Frontera Agrícola).
- Cada valor del JSON es la ruta completa `...\archivo.gdb\nombre_capa`. En JSON cada `\` se escribe `\\`.

### Caso A: actualizar una capa existente (nueva versión de la UPRA)

**Solo se edita el JSON; no hay que recompilar ni reiniciar ArcGIS Pro**, porque el archivo se lee en cada clic de *Generar Recorte*.

Ejemplo: la UPRA publica una nueva Frontera Agrícola y una nueva zonificación de café (rutas de ejemplo):

```json
"FronteraAgricola": {
    "UrlFA2025": "D:\\UPRA\\Frontera_Agricola_2026.gdb\\Frontera_Agricola_2026"
},
"Zonificaciones": {
    "URLCafe": "D:\\UPRA\\Zonificaciones_2026.gdb\\Aptitud_Cafe_2026",
    "...": "..."
}
```

- La clave (`UrlFA2025`, `URLCafe`) es solo un identificador: puede quedarse igual aunque la versión cambie. Si quieres renombrarla (p. ej. `UrlFA2026`), renombra también la propiedad en `prueba.cs` y recompila.
- Si la nueva capa de Frontera Agrícola no empieza por `fa` ni contiene `frontera`, renómbrala en ArcGIS Pro (*Catalog → Rename*) o ajusta la condición en `generar_recorte` (`capaInfo.StartsWith("fa", ...) || capaInfo.Contains("frontera", ...)`).
- Revisa que la nueva versión siga teniendo los campos requeridos (`gridcode` y `aptitud` en zonificaciones).

### Caso B: agregar una capa a un grupo

Se edita el JSON **y** `prueba.cs`, y se recompila. Ejemplo con una zonificación nueva (nombre de ejemplo):

```json
"Zonificaciones": {
    "...": "...",
    "URLTrucha": "C:\\CutAptitud_2\\Pruebas\\Zonificaciones.gdb\\Aptitud_Trucha_Febrero2018",
    "URLAguacate": "D:\\UPRA\\Zonificaciones.gdb\\Aptitud_Aguacate_2026"
}
```

```csharp
// prueba.cs
public class Zonificaciones
{
    // ...
    public string URLTrucha { get; set; }
    public string URLAguacate { get; set; }   // nueva capa: mismo nombre que la clave del JSON
}
```

Usa exactamente el mismo nombre en la clave y en la propiedad. Newtonsoft no distingue mayúsculas, pero así se evitan confusiones. El nombre de la Feature Class de salida sale de la ruta (`Resultado_Aptitud_Aguacate_2026`), no de la clave.

### Caso C: quitar una capa

- **Sin recompilar:** deja su valor vacío en el JSON (`"URLPimenton": ""`). La capa se omite.
- **Definitivo:** borra la clave del JSON **y** la propiedad de `prueba.cs`, y recompila. Si borras solo la clave, la ejecución se detiene (ver la tabla anterior).

### Caso D: agregar un grupo nuevo (otra casilla en la ventana)

1. **`prueba.cs`**: crea la clase del grupo y agrégala a `Rootobject`:
   ```csharp
   public class MiGrupo
   {
       public string URLCapa1 { get; set; }
   }
   // en Rootobject:
   public MiGrupo MiGrupo { get; set; }
   ```
2. **`ArchivoPrueba.json`**: agrega el objeto `"MiGrupo": { "URLCapa1": "...\\archivo.gdb\\capa" }`.
3. **`CortarViewModels.cs`**: agrega una propiedad `MiGrupoChecked` (copia el patrón de `SeguridadAlimentariaChecked`) e inclúyela en la validación del inicio de `generar_recorte`.
4. **`Window.xaml`**: agrega un `CheckBox` dentro del `GroupBox` con `IsChecked="{Binding MiGrupoChecked, Mode=TwoWay}"`.
5. **`leer_json()`**: hoy usa un `switch` con las 7 combinaciones posibles de 3 casillas. Con 4 casillas serían 15. Es más simple reemplazarlo por un método auxiliar que agrega las rutas de cada grupo marcado:

   ```csharp
   private List<(string gdb, string capaInfo)> leer_json(bool FronteraAgricolaChecked, bool SeguridadAlimentariaChecked, bool Top10Checked)
   {
       string jsonPath = @"C:\CutAptitud_2\ArchivoPrueba.json";
       Rootobject rootObject = JsonConvert.DeserializeObject<Rootobject>(File.ReadAllText(jsonPath));
       var results = new List<(string gdb, string capaInfo)>();

       if (Top10Checked) agregar_rutas(rootObject.Zonificaciones, results);
       if (SeguridadAlimentariaChecked) agregar_rutas(rootObject.SeguidadAlimentaria, results);
       if (FronteraAgricolaChecked) agregar_rutas(rootObject.FronteraAgricola, results);
       // if (MiGrupoChecked) agregar_rutas(rootObject.MiGrupo, results);

       return results;
   }

   // Agrega (gdb, capa) por cada propiedad del grupo. Omite valores nulos o vacíos
   // y capas repetidas entre grupos.
   private static void agregar_rutas(object grupo, List<(string gdb, string capaInfo)> results)
   {
       if (grupo == null) return;
       foreach (var property in grupo.GetType().GetProperties())
       {
           string fullPath = property.GetValue(grupo) as string;
           if (string.IsNullOrWhiteSpace(fullPath)) continue;
           int i = fullPath.LastIndexOf('\\');
           if (i <= 0) continue;
           var capa = (fullPath.Substring(0, i), fullPath.Substring(i + 1));
           if (!results.Contains(capa)) results.Add(capa);
       }
   }
   ```

   Este cambio también evita que una clave faltante detenga la ejecución y que una capa presente en dos grupos se recorte dos veces.

### Cambiar la ubicación del JSON

La ruta está fija en `leer_json()` (`ViewModels/CortarViewModels.cs`):

```csharp
string jsonPath = @"C:\CutAptitud_2\ArchivoPrueba.json";
```

Cámbiala, recompila y actualiza las rutas dentro del JSON si moviste también los datos. `rutas.json` es una copia antigua que el programa **no usa**.

---

## Limitaciones conocidas

- **GDB de salida reutilizada:** si ya existe `Resultado_<capa>`, el esquema no se vuelve a crear y las filas nuevas se **agregan** a la Feature Class existente (quedan duplicadas). Usa una GDB vacía en cada ejecución.
- **Zonificaciones + Seguridad Alimentaria a la vez:** las 15 capas de *Seguridad Alimentaria* también están en *Zonificaciones*. Con las dos casillas marcadas, esas capas se recortan dos veces en la misma `Resultado_<capa>`. El método auxiliar del [Caso D](#caso-d-agregar-un-grupo-nuevo-otra-casilla-en-la-ventana) lo evita.
- **Rendimiento:** el recorte recorre **todas** las entidades de cada capa UPRA (`WhereClause = "1=1"`) para cada polígono de interés. Con las capas nacionales completas puede tardar. Mejora sugerida: usar un `SpatialQueryFilter` con la geometría del polígono para leer solo las entidades que se intersectan.
- **Ruta fija del JSON** en `C:\CutAptitud_2` y **solo geodatabases de archivos** como fuente (ver arriba).

## Estructura del proyecto

| Archivo | Función |
|---|---|
| `Config.daml` | Manifiesto del Add-In: nombre, autores (`<Author>`), versión y botón *CutAptitud* en la pestaña Add-In |
| `Module1.cs` | Módulo del Add-In |
| `Views/ShowWindow.cs` | Botón que abre la ventana |
| `Views/Window.xaml`, `Window.xaml.cs` | Interfaz de usuario (Vista) |
| `ViewModels/CortarViewModels.cs` | Lógica de negocio (VistaModelo): lectura del JSON, creación de Feature Classes y recortes |
| `prueba.cs` | Clases que representan la estructura de `ArchivoPrueba.json` (Modelo) |
| `ArchivoPrueba.json` | Rutas de las capas de cada grupo |
| `Daml.cs` | Constantes de IDs DAML de ArcGIS Pro (archivo autogenerado) |
| `Images/`, `DarkImages/` | Íconos del botón (tema claro y oscuro) |
| `Pruebas/` | Datos de prueba |
| `docs/img/` | Imágenes de este README |
| `informe/` | Informe del trabajo de grado (PDF) |
| `LICENSE`, `CITATION.cff` | Licencia y metadatos de citación |

## Firma digital del Add-In (opcional)

ArcGIS Pro permite firmar el archivo `.esriAddinX` con un certificado X.509. La firma **prueba que el archivo no fue modificado y quién lo publicó**: el instalador y el *Add-In Manager* (*Project → Add-In Manager*) muestran su estado (*None*, *Un-trusted*, *Invalid* o *Authenticated*), y algunas organizaciones configuran ArcGIS Pro para cargar solo complementos firmados por un editor de confianza.

La herramienta viene con ArcGIS Pro: `C:\Program Files\ArcGIS\Pro\bin\ArcGISSignAddIn.exe`.

Firmar a mano, con un certificado del almacén de Windows (`/n:` recibe parte del nombre *Issued To* del certificado):

```bat
"C:\Program Files\ArcGIS\Pro\bin\ArcGISSignAddIn.exe" "C:\CutAptitud_2\bin\Debug\net10.0-windows\cutapitud_2.esriAddinX" /n:"Nombre del certificado"
```

Firmar en cada compilación: agrega este `Target` al final de `cutapitud_2.csproj`, antes de `</Project>` y después del `Import` de `Esri.ProApp.SDK.Desktop.targets` que ya existe:

```xml
<Target Name="SignAddIn" AfterTargets="PackageArcGISContents">
  <Exec Command="&quot;C:\Program Files\ArcGIS\Pro\bin\ArcGISSignAddIn.exe&quot; $(TargetDir)$(TargetName).esriAddInX /n:&quot;Nombre del certificado&quot; /s" />
</Target>
```

Ten en cuenta:

- Para que ArcGIS Pro muestre la firma como *de confianza*, el certificado de firma de código debe venir de una autoridad certificadora comercial. Desde el 1 de junio de 2023 su clave privada debe estar en un HSM (token físico o Azure Key Vault). Un certificado autofirmado solo sirve para uso personal o pruebas.
- Cualquier cambio en el `.esriAddinX` después de firmarlo invalida la firma.
- La firma protege el **archivo que ustedes publican** (por ejemplo, en *GitHub Releases*). Quien clone el repositorio y compile obtiene un Add-In **sin firma**. El reconocimiento de autoría en el código lo dan la [licencia](#licencia), el archivo [`CITATION.cff`](CITATION.cff) y la etiqueta `<Author>` de `Config.daml`.

Guía oficial de Esri: [ProGuide: Digitally signed add-ins and configurations](https://doc.esri.com/en/arcgis-pro/3.7/sdk/api-reference/conceptdocs/docs/ProGuide-Digitally-signed-add-ins-and-configurations.html).

## Créditos y cómo citar

- **Autores:** Juan Mateo Aristizabal Henao y Frank Stiven Muñoz Duitama, Ingenieros Catastrales y Geodestas.
- **Director:** MSc. Salomón Einstein Ramírez Fernández.
- **Institución:** Universidad Distrital Francisco José de Caldas, Facultad de Ingeniería, Especialización en Sistemas de Información Geográfica.

Si usas, modificas o redistribuyes este Add-In:

1. **Conserva el archivo [`LICENSE`](LICENSE) y su aviso de copyright** en todas las copias o adaptaciones. Es la condición de la licencia MIT.
2. **Cita el trabajo.** GitHub muestra el botón **"Cite this repository"** (barra lateral derecha), generado desde [`CITATION.cff`](CITATION.cff), con la cita en APA y BibTeX.
3. **Conserva los autores en `Config.daml`** (`<Author>Frank Munoz;Juan Aristizabal</Author>`). Si publicas tu propia versión, agrega tu nombre a esa etiqueta en lugar de reemplazar los existentes. ArcGIS Pro muestra este campo en el instalador y en el *Add-In Manager*.

Citas en formato APA:

> Aristizabal Henao, J. M., & Muñoz Duitama, F. S. (2024). *CutAptitud: Add-In para ArcGIS Pro para el recorte de polígonos de interés con zonificaciones de aptitud y frontera agrícola* (Versión 1.0) [Software]. https://github.com/frankmunoz18/CutAptitud

> Aristizabal Henao, J. M., & Muñoz Duitama, F. S. (2024). *CutAptitud: Add-In en ArcGIS Pro para el recorte de polígonos de interés con zonificaciones de aptitud y frontera agrícola* [Monografía de especialización, Universidad Distrital Francisco José de Caldas]. Bogotá D.C.

## Licencia

- **Código fuente:** licencia [MIT](LICENSE). Permite usar, copiar, modificar y redistribuir el código, siempre que se conserve el aviso de copyright de los autores.
- **Datos de `Pruebas/`:** pertenecen a la UPRA y se incluyen solo como datos de prueba. Consulta sus condiciones de uso en [SIPRA](https://sipra.upra.gov.co/).
- **Figura MVVM:** adaptada de Kaiser (2021), *ArcGIS Pro SDK for .NET: Practical Dockpane Design and Implementation* [video], Esri. https://mediaspace.esri.com/media/t/1_8px1fa5w. Las demás figuras son de elaboración propia del informe.

## Historial de versiones

| Fecha | Cambio |
|---|---|
| 2024 | Versión original del trabajo de grado (ArcGIS Pro 3.2, .NET 6; luego .NET 8) |
| Dic. 2026 | Actualización para **ArcGIS Pro 3.7 (.NET 10)**. Rutas de configuración y datos de prueba en `C:\CutAptitud_2`. El recorte de Frontera Agrícola acepta las distintas versiones de la capa de la UPRA (2024 y 2025). Ajustes menores de textos en la interfaz. README con arquitectura y guía para cambiar capas; licencia MIT y `CITATION.cff`. |

---

## English summary

**CutAptitud** is an ArcGIS Pro add-in (C#, WPF, MVVM, ArcGIS Pro SDK for .NET). It clips a polygon of interest against the agricultural suitability zonings (*Zonificación de Aptitud*) and the agricultural frontier (*Frontera Agrícola*) layers published by UPRA, Colombia, and writes the clipped features with their area in hectares to an output file geodatabase. It was developed as a GIS specialization thesis at Universidad Distrital Francisco José de Caldas (2024).

- **Requirements:** ArcGIS Pro 3.7+, .NET 10 SDK, Visual Studio 2022/2026.
- **Setup:** clone into `C:\CutAptitud_2` (`git clone https://github.com/frankmunoz18/CutAptitud.git C:\CutAptitud_2`), because the add-in reads `C:\CutAptitud_2\ArchivoPrueba.json`. Build `cutapitud_2.sln`; the build installs the add-in. Restart ArcGIS Pro.
- **Architecture:** MVVM. View = `Views/Window.xaml(.cs)`; ViewModel = `ViewModels/CortarViewModels.cs` (commands, bound properties, JSON reading, clipping inside `QueuedTask.Run`); Model = `ArchivoPrueba.json` + the classes in `prueba.cs` + the geodatabases.
- **Changing layers:** layers are configured in `ArchivoPrueba.json`, not in the UI. To point to a new UPRA edition, edit the path only (no rebuild needed, the JSON is read on every run). To add or remove a layer, change both the JSON key and the matching property in `prueba.cs`, then rebuild. A property without a JSON key aborts the run; a JSON key without a property is silently ignored. Source layers must be polygon feature classes in a file geodatabase, in a projected CRS in meters. Frontier layer names must start with `fa` or contain `frontera`; zoning layers need `gridcode` and `aptitud` fields.
- **Signing (optional):** sign the published `.esriAddinX` with `C:\Program Files\ArcGIS\Pro\bin\ArcGISSignAddIn.exe` (see the Spanish section above).
- **Credits:** MIT license. Keep the copyright notice, cite the work with GitHub's "Cite this repository" button (`CITATION.cff`), and keep the authors in `Config.daml`.
