# SmartPantry
 
Despensa inteligente y perfil nutricional. Repositorio del Trabajo Práctico Integrador de Desarrollo de Software 2026 (UTN FRCU).
 
## Integrantes
 
- Buet Mia (`buetmia-sudo`)
- Sigales María Juliana (`mjulianasig1-cloud`)
 
## Requisitos
 
- Visual Studio 2022 o 2026 (carga de trabajo "Desarrollo de ASP.NET y web").
- Node.js 24.15.0 o superior.
- Yarn 1.22.x.
- SQL Server Developer o Express.
- SQL Server Management Studio (SSMS).
- ABP Studio.
- Git.
 
## Configuración local
 
Antes de la primera ejecución hay que apuntar la solución a tu base local. Modificá el valor de `ConnectionStrings:Default` en estos dos archivos:
 
1. `src/SmartPantry.HttpApi.Host/appsettings.json`
2. `src/SmartPantry.DbMigrator/appsettings.json`
 
Por defecto el repositorio usa `Server=.`, que es la instancia por defecto de SQL Server en la misma PC (autenticación de Windows, sin usuario ni contraseña):

```json
"ConnectionStrings": {
  "Default": "Server=.;Database=SmartPantry;Trusted_Connection=True;TrustServerCertificate=true"
}
```

Si tu instalación es SQL Server Express, usá `Server=.\\SQLEXPRESS`. Si usás LocalDB, `Server=(localdb)\\MSSQLLocalDB`. El nombre exacto es el que aparece en SSMS al conectarte. Si tenés que cambiarlo para tu PC, no subas ese cambio al repositorio.
 
Si usaras un servidor remoto, un usuario SQL o una contraseña, no los versiones: usá User Secrets o la variable de entorno `ConnectionStrings__Default`.
 
### Variables de configuración
 
Están en `src/SmartPantry.HttpApi.Host/appsettings.json`. No hace falta ninguna clave ni credencial: Open Food Facts es una API pública.

`AuthServer:CertificatePassPhrase` y `StringEncryption:DefaultPassPhrase` son valores de desarrollo generados por la plantilla de ABP; no protegen datos reales. En un entorno productivo se reemplazan con variables de entorno (`AuthServer__CertificatePassPhrase`, `StringEncryption__DefaultPassPhrase`) y no se versionan.
 
| Clave | Para qué sirve | Valor por defecto |
|---|---|---|
| `ConnectionStrings:Default` | Base de datos SQL Server (también en el `appsettings.json` del DbMigrator) | Ver "Configuración local" |
| `OpenFoodFacts:BaseUrl` | Consulta por código de barras | `https://world.openfoodfacts.org/` |
| `OpenFoodFacts:SearchBaseUrl` | Búsqueda por texto (Search-a-licious) | `https://search.openfoodfacts.org/` |
| `OpenFoodFacts:TimeoutSeconds` | Tiempo de espera de cada llamada externa | `15` |
| `OpenFoodFacts:UserAgent` | Identifica a la aplicación ante Open Food Facts | `SmartPantry/1.0 (+https://github.com/DesarrolloSoftware-2026-M-J/SmartPantry)` |
| `App:SelfUrl` | URL del backend | `https://localhost:44391` |
| `App:AngularUrl` | URL del frontend | `http://localhost:4200` |
 
## Cómo arrancar el proyecto
 
**Orden de arranque:** 1) DbMigrator, 2) Backend (API), 3) Frontend (Angular).
 
### 1. Restaurar paquetes e instalar librerías
 
En la carpeta raíz:
 
```powershell
dotnet restore
abp install-libs
```
 
En la carpeta del frontend:
 
```powershell
cd angular
yarn install
```
 
### 2. Crear la base y aplicar migraciones
 
Desde Visual Studio (proyecto `SmartPantry.DbMigrator` como inicio) o por terminal, **siempre desde su carpeta**:
 
```powershell
cd src/SmartPantry.DbMigrator
dotnet run
```
 
El DbMigrator crea el usuario administrador `admin` (con la contraseña inicial por defecto de ABP, solo para desarrollo local; ver la documentación de ABP) y da al rol `admin` el permiso `SmartPantry.ViewMetrics`. **Volvé a correrlo cada vez que actualices el proyecto**: sin eso, Métricas responde 403.
 
### 3. Iniciar el backend
 
```powershell
cd src/SmartPantry.HttpApi.Host
dotnet run
```
 
### 4. Iniciar el frontend
 
En otra terminal:
 
```powershell
cd angular
yarn start
```
 
### URLs locales
 
- **Backend (API y Swagger):** `https://localhost:44391` (Swagger en `/swagger`)
- **Frontend (Angular):** `http://localhost:4200`
 
### Cómo detener los procesos
 
En la terminal de cada proceso (API o Angular), presioná `Ctrl + C`. Detené el backend antes de compilar desde Visual Studio.
 
## Verificación
 
Comandos que el grupo ejecutó para comprobar la compilación y las pruebas.
 
Backend (desde la raíz):
 
```powershell
dotnet build ./SmartPantry.slnx --configuration Release --no-restore
dotnet test ./SmartPantry.slnx --configuration Release --no-build
```

### Cobertura unitaria

El mínimo exigido es **70 % de cobertura de líneas con pruebas unitarias**. Se mide solo sobre `SmartPantry.Domain.Tests` y `SmartPantry.Application.Tests`, con `CodeCoverage.runsettings`. Se excluyen DTOs, migraciones, código generado, clases de configuración y arranque, y `Domain.Shared`. **No se cuentan** las pruebas de `EntityFrameworkCore.Tests` (integración con SQLite en memoria).

Los servicios de aplicación se prueban con repositorios simulados (NSubstitute), sin base de datos ni red.

```powershell
dotnet test test\SmartPantry.Domain.Tests --configuration Release --collect:"XPlat Code Coverage" --settings CodeCoverage.runsettings --results-directory TestResults
dotnet test test\SmartPantry.Application.Tests --configuration Release --collect:"XPlat Code Coverage" --settings CodeCoverage.runsettings --results-directory TestResults
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"TestResults\**\*.cobertura.xml" -targetdir:TestResults\report -reporttypes:"Html;TextSummary"
```

**Resultado (12/12/2026): 77,8 % de cobertura de líneas (270 de 347).** Antes de la corrección docente era 26,8 % (93 de 347). La cifra anterior de 97,97 % incluía `EntityFrameworkCore.Tests` y no reflejaba la cobertura unitaria exigida.

Las pruebas de integración (por ejemplo, las que ejecutan `ExpirationWarningWorker` dos veces y comprueban que las advertencias no se duplican) siguen existiendo y corren con `dotnet test ./SmartPantry.slnx`, pero no cuentan para este porcentaje.

Frontend (desde `angular/`):
 
```powershell
yarn build
yarn test --no-watch
```
 
Las pruebas de la integración con Open Food Facts usan un mock de `IExternalProductCatalogClient` y respuestas HTTP simuladas: no se conectan a Internet.
 
> Las pruebas de aplicación usan `AlwaysAllowAuthorizationService`, por lo que no prueban la autorización HTTP. Los códigos 401 y 403 se comprobaron por Swagger y `curl`.
 
---
 
# Funcionalidades
 
## Búsqueda, detalle y guardado de productos (RF-05 a RF-10)
 
- **Búsqueda por código de barras (RF-05)** y **por texto (RF-06):** ver "Evidencia de la integración externa". La búsqueda por texto es paginada (`skipCount` y `maxResultCount`).
- **Detalle (RF-07 y RF-09):** muestra los datos que informa Open Food Facts. Un dato que no viene se comunica como "No informado", sin inventar valores, y se indica el origen de la información.
- **Guardar y agregar a la despensa (RF-08 y RF-10):** el servicio de guardado (`ProductSaveAppService`) recibe **solo el código de barras** y consulta el catálogo desde el servidor, así que el cliente no puede enviar nombre ni marca. Si ya existe un `Product` con ese código lo reutiliza; si no, lo crea. Después agrega el ítem a la despensa con cantidad, unidad y vencimiento opcionales, todo en una transacción.
- **Sin duplicados:** índice único por código de barras (`UX_AppProducts_Barcode`).
- **Lotes:** se aceptan varios ítems activos del mismo producto; agregar de nuevo crea un ítem nuevo.
- **Datos opcionales de `Product`:** la marca es opcional; el nombre es obligatorio y, si falta, se rechaza el guardado. Los ingredientes y alérgenos se guardan (nulos si no vienen) para calcular advertencias sin volver a consultar Open Food Facts.
- **Productos globales:** el CRUD de `ProductAppService` requiere el permiso `SmartPantry.ManageProducts` (solo administrador). El usuario común guarda productos únicamente por el servicio de guardado.
 
## Mi despensa (RF-11)
 
### Ítems consumidos
 
Los ítems consumidos **no se eliminan automáticamente**: siguen apareciendo con el estado "Consumido", como historial. Un ítem consumido no se puede editar ni volver a consumir (la pantalla oculta esos botones), pero sí se puede eliminar.
 
### Uso de `ListService`
 
Se usa `ListService` de ABP para el listado: maneja la paginación, vuelve a pedir los datos con `get()` después de editar, consumir o eliminar, y cancela una consulta anterior si se pide otra. El error se captura dentro de la función que crea la consulta (`catchError`) para que el botón "Reintentar" pueda volver a consultar.
 
### Criterio de fechas
 
El vencimiento es una fecha sin hora (`DateOnly`) y no tiene zona horaria. Se muestra con el formato regional de la aplicación (`date: 'shortDate'`), sin conversión de zona horaria. El "hoy" del sistema es la fecha de **Argentina (UTC-3)** y se calcula en un único lugar, `ExpirationRules.Today()`. El worker de avisos corre cada hora y usa ese mismo criterio, por lo que un cambio de fecha o estado se refleja en los avisos en la siguiente corrida.
 
### Manejo de errores
 
Las llamadas del listado, la edición, el consumo y la eliminación usan `skipHandleError` para mostrar mensajes propios en lugar del cuadro genérico de ABP:
 
- Fallo al cargar: aviso con botón "Reintentar".
- Ítem inexistente o de otro usuario (404): aviso "El ítem ya no existe" y recarga de la lista. Un ítem ajeno responde **404** (no se revela que existe).
- Otros fallos: aviso "No pudimos completar la acción".
- Datos rechazados por el servidor (400): se muestra el mensaje del servidor y el formulario conserva lo ingresado.
 
### Ancho reducido
 
En pantallas de menos de 768 px la tabla se muestra como una tarjeta por ítem, con cada dato rotulado y los botones de acción visibles, sin desplazamiento horizontal de la página.
 
## Ítems próximos a vencer (RF-13)
 
Un ítem se considera **próximo a vencer** cuando está **activo**, tiene fecha de vencimiento y esa fecha es menor o igual a **hoy + 3 días**. El umbral vive en un solo lugar: `ExpirationWarningConsts.WarningThresholdDays` (`SmartPantry.Domain.Shared`).
 
- **Incluye** los que vencen hoy, el día límite (hoy + 3) y los **ya vencidos**.
- **No se destacan** los consumidos ni los que no tienen fecha (no se inventa ninguna).
- **Dónde se calcula:** en el backend, con la regla pura `ExpirationRules` (`Domain.Shared`), la misma que usa el worker. `PantryItemDto` expone `DaysUntilExpiration` (0 = vence hoy, negativo = vencido, `null` = sin fecha) e `IsExpiringSoon`. Angular solo muestra la insignia.
- **Criterio de "hoy":** `DateOnly` en hora de **Argentina (UTC-3)**, calculado por `ExpirationRules.Today()`. Así, a las 22:00 locales un producto que vence ese día sigue figurando como "Vence hoy" y no como "Vencido".
- **En pantalla:** insignia roja "Vencido" y amarilla ("Vence hoy", "Vence mañana" o "Vence en N días").
- **Limitación conocida:** la zona es fija (Argentina, UTC-3, sin horario de verano desde 2009), no se configura por usuario. Si la aplicación se usara desde otras zonas, habría que guardar la zona de cada usuario.
 
## Notas privadas (RF-14)
 
- **Dónde se guarda:** columna opcional `Note` en `PantryItem` (`nvarchar(500)`). No hay tabla aparte porque cada ítem tiene un único dueño.
- **Límite:** 500 caracteres, definido en `PantryItemConsts.MaxNoteLength`. La pantalla lo repite por usabilidad, pero el servidor es la fuente de verdad.
- **Normalización:** el dominio recorta los espacios. Una nota vacía o en blanco se guarda como `null`.
- **Guardar y borrar:** `PUT /api/app/pantry-item/{id}/note`. Si la nota llega vacía, se borra.
- **Ítems consumidos:** la nota se puede ver y editar también en el historial. Por eso no forma parte de `UpdatePantryItemDto`.
- **Privacidad:** la nota solo viaja en el DTO de su dueño. Un ítem ajeno responde 404, también para un administrador.
- **Errores:** nota demasiado larga responde 400 con mensaje localizado.
- **Pantalla:** botón "Nota" en cada ítem, con panel de edición y contador. La nota se muestra debajo del nombre del producto.

### Consumo parcial y FEFO (M4)

Permite registrar que se usó solo una parte de un ítem y ayuda a gastar primero el lote que vence antes.

**Consumo parcial**

- Endpoint: `POST /api/app/pantry-item/{id}/consume` con `{ "amount": 200 }`. Con `amount` nulo o ausente se consume el ítem completo (también sirve para ítems sin cantidad). `MarkAsConsumedAsync` sigue existiendo.
- La regla vive en el dominio (`PantryItem.Consume`), que valida todo antes de asignar (sin estado parcial):
  - `amount` menor que lo que queda: resta y el ítem sigue activo.
  - `amount` igual a lo que queda: pasa a consumido y se guarda `ConsumedAt`.
  - `amount` mayor que lo que queda: error (`ConsumeAmountExceedsRemaining`). Se rechaza en vez de consumir todo, porque casi siempre es un error de tipeo y descontar de más falsearía el historial.
  - `amount` cero o negativo: error (`QuantityMustBeGreaterThanZero`).
  - Ítem sin cantidad: el consumo parcial da error (`PantryItemQuantityNotTracked`); solo se consume completo.
  - Ítem ya consumido: error (`PantryItemAlreadyConsumed`).
- Los cuatro errores responden **400** con mensaje localizado (por defecto ABP devolvería 403 para un `BusinessException`). Un ítem ajeno responde **404**, como el resto de las acciones.
- `ConsumedAt` es la fecha UTC del consumo total (columna `datetime2` nula, migración `Added_PantryItem_ConsumedAt`). Los ítems consumidos **antes** de este cambio quedan con `ConsumedAt` nulo: no se inventa una fecha.
- El dominio recibe la fecha por parámetro (opcional, por defecto `DateTime.UtcNow`) y no usa `IClock`: `ConsumedAt` es un instante en UTC, mientras que el "hoy" de los vencimientos es la fecha de Argentina (`ExpirationRules`).
- El worker de vencimientos no cambia: sigue siendo idempotente porque consumir parcialmente no modifica la fecha de vencimiento.

**FEFO (usar primero lo que vence antes)**

- `PantryItemDto.UseFirst` es verdadero en el ítem activo con vencimiento más cercano cuando el usuario tiene **2 o más lotes activos con fecha del mismo producto**. Los lotes sin fecha no entran, los consumidos tampoco, y los ya vencidos sí cuentan (van primero).
- La regla es pura y está en `FefoRules.UseFirstIds` (`Domain.Shared`). Ante igual fecha desempata por `Id`, para que el resultado sea estable.
- Se calcula **sobre todos los ítems activos del usuario, no solo la página**, con una sola consulta por petición (proyección de `Id`, `ProductId` y `ExpirationDate`) y sin tocar los de otros usuarios.
- Es informativo: no cambia el orden de la lista ni el estado de las alertas.

**Pantalla "Mi despensa"**

- Un único botón **Consumir** reemplaza a "Marcar consumido". Abre un panel con la cantidad precargada con todo lo que queda, de modo que consumir todo es un clic. Valida que sea mayor que cero y no supere lo que queda.
- Un ítem sin cantidad no muestra el campo: se consume completo.
- Si la cantidad coincide con lo que queda, se envía `amount: null`.
- Insignia **"Usá este primero"** (con ícono, para no depender solo del color) en el lote que corresponde.
- Los errores se manejan con `skipHandleError`: 404 avisa y recarga; 400 muestra el mensaje del servidor y conserva lo escrito.

**Limitaciones**

- Las claves de texto del antiguo "Marcar consumido" (`MarkAsConsumed`, `ConfirmConsume*`, `MarkedAsConsumed`) quedaron sin uso; se limpian en la revisión global.
- `UseFirst` no distingue unidades: dos lotes del mismo producto se comparan solo por fecha.
 
## Preferencias del usuario (RF-03)
 
Pantalla `/preferences` para configurar los alérgenos e ingredientes a vigilar y la opción de mostrar alertas.
 
- **Un registro por usuario**, con índice único por `UserId`. El usuario sale de la sesión y nunca viaja en la petición.
- **Valores por defecto sin escribir en la base:** si nunca guardó preferencias, la lectura devuelve listas vacías y alertas activadas, sin crear ninguna fila. La fila se crea al guardar por primera vez.
- **Alertas activadas por defecto**, para que quien nunca entró a esta pantalla igualmente vea las advertencias.
- **Normalización en el dominio:** se recortan espacios, se pasa a minúsculas y se eliminan vacíos y repetidos. Máximo 64 caracteres por elemento y 50 por lista.
- **Listas como JSON** en una columna de texto, porque no se consultan por separado.
- **Errores de validación con 400.**
- **Frontend:** sin `ListService` (hay un único registro, no una lista paginada) y con `skipHandleError`. Estados: carga, error con reintento y formulario.
- **Alérgenos con lista fija:** Open Food Facts los devuelve como etiquetas en inglés (por ejemplo `en:milk`), por eso se eligen de una lista y se guardan con esa etiqueta. Los ingredientes son texto libre.
 
## Advertencias por preferencias (RF-12)
 
Al abrir un producto, al guardarlo o agregarlo, y al listar la despensa, la app compara los alérgenos e ingredientes del producto con las preferencias de la persona y muestra una advertencia informativa. **No es un diagnóstico ni un consejo médico**: el aviso se muestra siempre en el detalle y en "Mi despensa".
 
- **No se guardan:** se calculan en cada lectura; no hay tabla ni migración y no pueden duplicarse.
- **Regla:** `PreferenceAlertRules` (`Domain.Shared`). Tres resultados:
  - *Coincide:* el producto contiene algo vigilado. Se informa aunque falten otros datos.
  - *No verificable:* no hay coincidencias, pero faltan datos para comparar. Nunca se dice "seguro" con datos faltantes.
  - *Sin coincidencias:* los datos están completos y nada coincide. El texto dice "en los datos disponibles", no "seguro".
  - Si la persona no vigila nada, no hay advertencia.
- **Alérgenos:** se comparan como etiquetas de Open Food Facts (`en:milk`).
- **Ingredientes:** se comparan por palabras completas, sin distinguir mayúsculas ni acentos ni prefijo de idioma. `milk` coincide con `en:skimmed-milk-powder`, pero `nut` no coincide con `en:coconut`. Como Open Food Facts devuelve las etiquetas en inglés, conviene escribir los ingredientes vigilados como figuran allí; para lo más importante están los alérgenos.
- **Dato no informado:** una lista nula o vacía en `Product` significa "no informado". Un producto realmente sin alérgenos figura como "no verificable".
- **Privacidad:** se usan solo las preferencias del usuario actual (`PreferenceAlertCalculator`). No participan las notas.
- **Dónde se calcula:** `PantryItemDto.PreferenceAlert` (despensa, guardar y agregar) y `ProductLookupResultDto.PreferenceAlert` (detalle). El campo `ShowAlerts` viaja en la alerta: Angular oculta la alerta si está desactivado, pero el aviso de no consejo médico se muestra siempre.
 
#### Diccionario es↔en de ingredientes

Las preferencias de ingredientes son texto libre y Open Food Facts devuelve etiquetas en inglés (`en:milk`, `en:peanuts`, muchas en plural). Para que escribir `leche` o `maní` coincida con ellas, la regla usa un diccionario estático.

- **Dónde vive:** `IngredientDictionary` en `Domain.Shared/PreferenceAlerts/`. Unos 140 conceptos comunes, cada uno con sus formas en español e inglés, singular y plural (por ejemplo `maní|manís|cacahuate` ↔ `peanut|peanuts`).
- **Cuándo se aplica:** al comparar, no al guardar. `PreferenceAlertRules` expande cada preferencia a sus equivalentes. Lo que la persona guardó no se modifica, así que mejorar el diccionario corrige retroactivamente las alertas.
- **Fuera del diccionario:** un ingrediente que no está se compara como antes (por palabras completas y consecutivas). La preferencia original se conserva siempre. `nut` sigue sin coincidir con `coconut`.
- **Mostrar en español:** `IngredientDictionary.ToSpanish` devuelve el nombre en español de una etiqueta (`en:added-sugar` → `azúcar añadido`). En Angular, con la interfaz en español, las alertas muestran los coincidentes en español; en inglés se muestran como antes.
- **Angular:** `/preferences` ofrece sugerencias (datalist) con los términos en español e inglés; el texto libre sigue permitido. La lista de Angular (`ingredient-dictionary.data.ts`) **se genera** desde el C# con `scripts/generate-ingredient-dictionary.ps1`; no se edita a mano.
- **Sin cambios de contrato ni migración:** `PreferenceAlertDto` y las tablas no cambian.
- **Cómo agregar un término:** sumar una línea `new("español|plural", "english|plural")` en `IngredientDictionary.cs`, correr el script y los tests. Una prueba de ida y vuelta falla si una forma queda duplicada entre dos conceptos.
- **Pruebas de regresión:** `PreferenceAlertRegressionTests` usa datos reales de Open Food Facts (Nutella, Slendier Rice, Coca-Cola, Prince, Barilla) con el resultado esperado de cada caso.
- **Limitaciones:** solo traduce lo que está en el diccionario (una etiqueta que no figura, como `en:hazelnut-paste`, se muestra en inglés). Un ingrediente vigilado se compara solo con `ingredients_tags`, no con la lista de alérgenos; para lo importante están los alérgenos de las preferencias.

### Perfiles de hogar (M1)

Permite cargar a las personas de la casa (por ejemplo, alguien sin TACC) con sus propios alérgenos e ingredientes a vigilar, para que las alertas digan a quién afecta cada producto.

- **"Yo" sigue siendo `UserPreference`**: no cambió. `ShowAlerts` sigue siendo uno solo por usuario y rige también para los perfiles.
- **Entidad `HouseholdMember`** (`OwnerId`, `Name`, `Allergens`, `Ingredients`), tabla `AppHouseholdMembers`. Las listas se guardan como JSON, igual que en `UserPreference`, con la misma normalización (recorte, minúsculas, sin vacíos ni repetidos) y los mismos límites (`UserPreferenceConsts`).
- **Reglas**: máximo 8 integrantes por usuario, nombre de 1 a 40 caracteres y único por usuario sin distinguir mayúsculas. La unicidad se comprueba en memoria (son 8 como máximo) para que se comporte igual en SQL Server y en las pruebas con SQLite; el índice único `UX_AppHouseholdMembers_OwnerId_Name` es la red de seguridad ante altas simultáneas.
- **API** (`HouseholdMemberAppService`, `[Authorize]`): `GET/POST /api/app/household-member`, `GET/PUT/DELETE /api/app/household-member/{id}`. Solo opera sobre el usuario actual: un integrante ajeno responde **404**, igual que los ítems de la despensa. Los errores de validación (nombre inválido o repetido, más de 8) responden **400** con el mensaje localizado.
- **Alertas**: `PantryItemDto.PreferenceAlert` y `ProductLookupResultDto.PreferenceAlert` quedan para "Yo" (compatibilidad con el proxy y las pruebas existentes). Se agrega `HouseholdAlerts`, una lista de `HouseholdAlertDto` (hereda de `PreferenceAlertDto` y suma `ProfileName`).
- **Cálculo**: `IPreferenceAlertCalculator.GetContextAsync` lee las preferencias y **todos los perfiles en una sola consulta por petición**; `CalculateHousehold` aplica `PreferenceAlertRules.Evaluate` a cada perfil, así que los perfiles heredan el diccionario es↔en. Un perfil que no vigila nada no genera línea. No se guardan alertas: se calculan al abrir.
- **Textos de las alertas**: ninguno dice "apto". Quien no tiene coincidencias ve "No se encontraron coincidencias en los datos disponibles", y si faltan datos del producto, "no verificable".
- **Angular**: pantalla `/household` ("Mi hogar": alta, edición y baja, con la misma lista de alérgenos y las sugerencias de ingredientes de Preferencias). `PreferenceAlertComponent` recibe `householdAlerts` y muestra una línea por perfil ("Lucas: contiene Gluten"). En "Mi despensa" (modo compacto) solo se muestran coincidencias y "no verificable".
- **Limitaciones conocidas**: dos altas simultáneas del mismo nombre o del integrante número 9 pueden pasar el chequeo en memoria y las frena el índice único (una responde error genérico); los perfiles son privados de cada usuario y no se comparten entre cuentas.

## Métricas de la integración (HU-05)
 
Pantalla `/metrics` para que un **administrador** consulte el uso de la integración con Open Food Facts. Se alimenta de los registros `ExternalCallLog`.
 
- **Qué muestra:** total de llamadas, errores, duración promedio (ms) y desglose por tipo (código de barras y texto).
- **Permiso:** `SmartPantry.ViewMetrics`, definido en `SmartPantryPermissionDefinitionProvider`. El rol `admin` lo recibe al correr el DbMigrator. Es un permiso propio y no una comprobación del rol, igual que `ManageProducts`.
- **Endpoint:** `GET /api/app/metrics/integration-metrics` (`MetricsAppService`). Sin sesión responde 401; sin el permiso, 403.
- **Cálculo:** en la base, con una sola consulta agrupada por tipo y resultado. El promedio total es suma de duraciones sobre cantidad de llamadas, no un promedio de promedios.
- **Sin llamadas:** los totales son 0 y el promedio es `null`; la pantalla muestra "No disponible".
- **Desglose:** siempre trae las dos filas (`Barcode` y `Text`), aunque una no tenga llamadas.
- **Privacidad:** solo se leen tipo, duración, resultado y fecha. No hay datos de autenticación, respuestas completas, notas ni preferencias.
- **Sin migración:** es solo lectura.
- **Pantalla:** tarjetas con totales y tabla con el desglose. Estados de carga, error con "Reintentar" y vacío. La ruta usa `authGuard` y `permissionGuard` y el menú solo aparece con el permiso. Ocultar el menú no reemplaza la autorización: el servidor responde 403.
- **Limitación:** no hay filtro por fechas; las métricas son acumuladas.
 
## Evidencia de la integración externa (Open Food Facts)
 
La aplicación consulta Open Food Facts desde el backend. Angular nunca lo llama: usa solo la API propia.
 
- **Código de barras:** `OpenFoodFactsProductCatalogClient` (en `HttpApi.Host`), registrado con `IHttpClientFactory` y usado desde `Application` a través de la interfaz `IExternalProductCatalogClient`.
- **Texto libre:** Search-a-licious (`OpenFoodFacts:SearchBaseUrl`).
- **Configuración:** ver "Variables de configuración". La API externa no requiere claves; los passphrases de ABP son sólo de desarrollo.
- **Origen de los datos:** el detalle indica que la información viene de Open Food Facts. La aplicación no garantiza que los datos de terceros sean completos ni exactos, y no ofrece consejo médico.
- **Registro de cada llamada:** tipo (código o texto), duración, resultado (éxito o error) y fecha, en la tabla `AppExternalCallLogs`. No se guardan tokens, datos de autenticación ni la respuesta completa.
- **Pruebas:** mock de `IExternalProductCatalogClient` y respuestas HTTP simuladas, sin Internet.
 
### Casos comprobados
 
Las capturas de cada caso están en la sección "Evidencia" del [Pull Request #49](https://github.com/DesarrolloSoftware-2026-M-J/SmartPantry/pull/49).
 
| Caso | Qué se vio |
|---|---|
| Búsqueda por código de barras | Resultado del producto encontrado |
| Producto no encontrado | Mensaje de que no hay resultados |
| Búsqueda por texto | Lista de resultados |
| Error al buscar (backend apagado) | Mensaje de error con botón para reintentar |
| Detalle de un producto | Datos del producto y advertencia informativa |
| Métricas como administrador | Totales y desglose por tipo de llamada |
 
## Revisión global de pantallas (issue #48)
 
Se recorrieron todas las pantallas a 375 px y en escritorio, con los estados de carga, error y no encontrado o vacío, y cambiando el idioma entre español e inglés. La carga se probó con el perfil de red Slow 3G y el error apagando el backend con la app abierta.
 
Hallazgo corregido: la Home era la plantilla por defecto de ABP, con textos fijos en inglés. Se reemplazó por una Home de SmartPantry con textos localizados (`Home:*`). Una búsqueda de textos fijos en plantillas y archivos `.ts` no encontró otros casos.
 
| Pantalla | Ruta | 375 px | Escritorio | Carga | Error con Reintentar | No encontrado o vacío | es/en |
|---|---|---|---|---|---|---|---|
| Home | `/` | OK | OK | no aplica | no aplica | no aplica | OK (corregido) |
| Búsqueda de productos | `/products/search` | OK | OK | OK | OK | OK | OK |
| Detalle de producto | `/products/:barcode` | OK | OK | OK | OK | OK | OK |
| Guardar y agregar | detalle | OK | OK | no aplica | OK | validaciones OK | OK |
| Mi despensa | `/pantry` | OK | OK | OK | OK | OK | OK |
| Preferencias | `/preferences` | OK | OK | OK | OK | no aplica | OK |
| Métricas (admin) | `/metrics` | OK | OK | OK | OK | OK | OK |
| Cuenta y administración | ABP | OK | OK | no aplica | no aplica | no aplica | OK |
 
Decisión: la fecha de vencimiento ya pasada se permite a propósito, porque el ítem se destaca como "Vencido" en Mi despensa. Un aviso al cargar una fecha vencida queda como posible mejora.