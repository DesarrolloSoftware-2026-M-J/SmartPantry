# SmartPantry

# Desarrollo de Software 2026
Repositorio del Trabajo Práctico Integrador de Desarrollo de Software 2026.

## Integrantes
- Buet Mia (buetmia-sudo)
- Sigales Maria Juliana (mjulianasig1-cloud)

## Requisitos
Para poder obtener este repositorio y ejecutar la aplicación desde cero, es necesario contar con:
* Visual Studio 2022 o 2026 (con la carga de trabajo "Desarrollo de ASP.NET y web").
* Node.js 24.15.0 o superior.
* Yarn 1.22.x.
* SQL Server Developer o Express.
* SQL Server Management Studio (SSMS).
* ABP Studio.
* Git.

## Configuración local
Antes de la primera ejecución, es obligatorio apuntar la solución a tu base de datos local. Debes revisar y modificar el valor de `ConnectionStrings:Default` en los siguientes dos archivos:
1. `src/SmartPantry.HttpApi.Host/appsettings.json`
2. `src/SmartPantry.DbMigrator/appsettings.json`

**Cadena de conexión local utilizada:**
```json
"ConnectionStrings": {
  "Default": "Server=LAPTOP-5SVGC5EI;Database=SmartPantry;Trusted_Connection=True;TrustServerCertificate=True;"
} 
```
Reemplazá `LAPTOP-5SVGC5EI` por el nombre de tu servidor SQL Server (es el que aparece en SSMS al conectarte).

## Variables de configuración

Están en `src/SmartPantry.HttpApi.Host/appsettings.json`. No hace falta ninguna clave ni credencial: Open Food Facts es una API pública. El repositorio no contiene credenciales.

| Clave | Para qué sirve | Valor por defecto |
|---|---|---|
| `ConnectionStrings:Default` | Base de datos SQL Server (también en el `appsettings.json` del DbMigrator) | Ver "Configuración local" (autenticación de Windows, sin usuario ni contraseña) |
| `OpenFoodFacts:BaseUrl` | Consulta por código de barras | `https://world.openfoodfacts.org/` |
| `OpenFoodFacts:SearchBaseUrl` | Búsqueda por texto (Search-a-licious) | `https://search.openfoodfacts.org/` |
| `OpenFoodFacts:TimeoutSeconds` | Tiempo de espera de cada llamada externa | `15` |
| `OpenFoodFacts:UserAgent` | Identifica a la aplicación ante Open Food Facts | `SmartPantry/1.0 (+https://github.com/DesarrolloSoftware-2026-M-J/SmartPantry)` |
| `App:SelfUrl` | URL del backend | `https://localhost:44391` |
| `App:AngularUrl` | URL del frontend | `http://localhost:4200` |

# Cómo arrancar el proyecto:

## Restaurar paquetes de .NET y librerías de cliente:
En la carpeta raíz de la solución, ejecuta: 
    dotnet restore
    abp install-libs

## Instalar paquetes de Angular:
Navega a la carpeta del frontend y utiliza Yarn:
    cd angular
    yarn install  

## Crear la base de datos y aplicar migraciones:
Puedes correr el proyecto migrador desde Visual Studio o por terminal:
    cd src/SmartPantry.DbMigrator
    dotnet run

Después de correr el DbMigrator existe el usuario administrador `admin` con contraseña `1q2w3E*` (la que crea ABP por defecto, solo para desarrollo local). Con ese usuario se entra a la pantalla de Métricas.

Si actualizás el proyecto, volvé a correr el DbMigrator: da al rol `admin` el permiso `SmartPantry.ViewMetrics`. Sin eso, Métricas responde 403.

**Orden de arranque:** 1) DbMigrator, 2) Backend (API), 3) Frontend (Angular).
    

## Iniciar el Backend (API):
    cd src/SmartPantry.HttpApi.Host
    dotnet run
    

## Iniciar el Frontend (Angular):
Abre una nueva terminal, ve a la carpeta de Angular y arranca el servidor web:
    cd angular
    yarn start

### URLs Locales Resultantes
*   **Backend (API):** `https://localhost:44391`
*   **Frontend (Angular):** `http://localhost:4200`

### Cómo detener los procesos
Para detener cualquiera de los procesos (tanto la API en .NET como el servidor de Angular), dirígete a la terminal donde se está ejecutando y presiona `Ctrl + C`.

## Verificación
Comandos utilizados por el grupo para comprobar la correcta compilación y ejecución de las pruebas automatizadas:

* Backend (.NET): (Ejecutados desde la raíz del repositorio)
    dotnet build ./SmartPantry.slnx --configuration Release --no-restore
    dotnet test ./SmartPantry.slnx --configuration Release --no-build

* Frontend (Angular): (Ejecutados desde la carpeta /angular)
    yarn build
    yarn test --no-watch

Las pruebas de la integración con Open Food Facts usan un mock de `IExternalProductCatalogClient` y respuestas HTTP simuladas: no se conectan a Internet.

## TP10 - Pantalla "Mi despensa" (RF-11)

### Ítems consumidos
Los ítems consumidos **no se eliminan automáticamente**: siguen apareciendo en la lista con el estado "Consumido", como historial. Un ítem consumido no se puede editar ni volver a marcar como consumido (la pantalla oculta esos botones), pero sí se puede eliminar. El BackEnd conserva el ítem con su estado cambiado.

### Uso de `ListService`
Se usó `ListService` de ABP para el listado. Maneja la paginación (`skipCount` y `maxResultCount`), vuelve a pedir los datos con `get()` después de editar, consumir o eliminar, y cancela una consulta anterior si se pide otra (`switchMap`). El error se captura dentro de la función que crea la consulta (`catchError`), para que un fallo no corte el flujo y el botón "Reintentar" pueda volver a consultar.

### Criterio de fechas
El vencimiento es una fecha sin hora (`DateOnly`) y no tiene zona horaria. En la pantalla se muestra con el formato regional de la aplicación (`date: 'shortDate'`, que toma el idioma activo de ABP), sin conversión de zona horaria. El worker de avisos calcula "hoy" en **UTC** y corre cada hora, por lo que un cambio de fecha o de estado se refleja en los avisos en la siguiente corrida.

### Ítems próximos a vencer (RF-13)

Un ítem de "Mi despensa" se considera **próximo a vencer** cuando está **activo**, tiene fecha de vencimiento y esa fecha es menor o igual a **hoy + 3 días**. El umbral es de **3 días** y vive en un solo lugar: `ExpirationWarningConsts.WarningThresholdDays` (`SmartPantry.Domain.Shared`).

- **Incluye** los que vencen hoy, el día límite (hoy + 3) y los **ya vencidos**.
- **No se destacan** los ítems consumidos ni los que no tienen fecha de vencimiento (no se inventa ninguna fecha).
- **Dónde se calcula:** en el backend, con la regla pura `ExpirationRules` (`SmartPantry.Domain.Shared`), que es la misma que usa el worker de avisos. `PantryItemDto` expone `DaysUntilExpiration` (0 = vence hoy, negativo = ya vencido, `null` = sin fecha) e `IsExpiringSoon`. Angular no calcula nada: solo muestra la insignia según esos campos.
- **Criterio de "hoy":** el mismo que el resto del sistema, `DateOnly` en **UTC**. Como Argentina está en UTC-3, a partir de las 21:00 hora local "hoy" ya es el día siguiente para el sistema.
- **En pantalla:** insignia roja "Vencido" para los vencidos y amarilla ("Vence hoy", "Vence mañana" o "Vence en N días") para el resto.

### Notas privadas (RF-14)

Cada ítem de la despensa puede tener una nota personal, por ejemplo "comprar en el mayorista".

- **Dónde se guarda:** columna opcional `Note` en `PantryItem` (`nvarchar(500)`). No hay tabla aparte porque cada ítem tiene un único dueño.
- **Límite:** 500 caracteres, definido en un solo lugar del backend: `PantryItemConsts.MaxNoteLength`. La pantalla repite el límite por usabilidad, pero el servidor es la fuente de verdad.
- **Normalización:** el dominio recorta los espacios (`Trim`). Una nota vacía o en blanco se guarda como `null`.
- **Guardar y borrar:** un único endpoint, `PUT /api/app/pantry-item/{id}/note`. Si la nota llega vacía, se borra.
- **Ítems consumidos:** la nota se puede ver y editar también en el historial, a diferencia de cantidad, unidad y vencimiento. Por eso no forma parte de `UpdatePantryItemDto`.
- **Privacidad:** la nota solo viaja en el DTO de su dueño. Un ítem ajeno responde 404, también para un administrador.
- **Errores:** nota demasiado larga responde 400 con el mensaje localizado.
- **Pantalla:** botón "Nota" en cada ítem, con panel de edición y contador de caracteres. La nota se muestra debajo del nombre del producto.

### Advertencias por preferencias (RF-12)

Al abrir un producto o la despensa, la app compara los alérgenos e ingredientes del producto con las preferencias de la persona (RF-03) y muestra una advertencia informativa. **No es un diagnóstico ni un consejo médico**: el aviso se muestra siempre en el detalle y en "Mi despensa".

- **No se guardan**: se calculan en cada lectura, así que no hay tabla ni migración, y no pueden duplicarse.
- **Regla**: `PreferenceAlertRules` (`Domain.Shared`). Tres resultados:
  - *Coincide*: el producto contiene algo vigilado. Se informa aunque falten otros datos.
  - *No verificable*: no hay coincidencias, pero faltan los alérgenos o ingredientes que hacían falta para comparar. Nunca se dice "seguro" con datos faltantes (regla 2).
  - *Sin coincidencias*: los datos están completos y nada coincide. El texto dice "en los datos disponibles", no "seguro".
  - Si la persona no vigila nada, no hay advertencia.
- **Alérgenos**: se comparan como etiquetas de Open Food Facts (`en:milk`), el mismo formato de la lista fija de preferencias.
- **Ingredientes**: se comparan por palabras completas, sin distinguir mayúsculas ni acentos y sin el prefijo de idioma. `milk` coincide con `en:skimmed-milk-powder`, pero `nut` no coincide con `en:coconut`. Open Food Facts devuelve las etiquetas en inglés, por lo que conviene escribir los ingredientes vigilados como figuran allí. Para lo más importante están los alérgenos.
- **Dato no informado**: una lista nula o vacía en `Product` significa "no informado". Un producto realmente sin alérgenos figura como "no verificable".
- **Privacidad (regla 3)**: se usan solo las preferencias del usuario actual (`PreferenceAlertCalculator`). No participan las notas.
- **Dónde se calcula**: `PantryItemDto.PreferenceAlert` (despensa, también al guardar y agregar) y `ProductLookupResultDto.PreferenceAlert` (detalle). El campo `ShowAlerts` viaja en la alerta: Angular oculta la alerta si está desactivado, pero el aviso de no consejo médico se muestra siempre.

### Métricas de la integración (HU-05)

Pantalla `/metrics` para que un **administrador** consulte cómo se está usando la integración con Open Food Facts y detecte errores o uso excesivo. Se alimenta de los registros `ExternalCallLog` que guarda el registro de llamadas externas.

- **Qué muestra:** total de llamadas, cantidad de errores, duración promedio (ms) y un desglose por tipo de llamada (código de barras y texto).
- **Permiso:** `SmartPantry.ViewMetrics` (`SmartPantryPermissions.ViewMetrics`), definido en `SmartPantryPermissionDefinitionProvider`. El rol `admin` lo recibe al correr el DbMigrator, así que **después de actualizar hay que correrlo** o el administrador recibe 403. Es un permiso propio y no una comprobación del rol, igual que `ManageProducts`.
- **Endpoint:** `GET /api/app/metrics/integration-metrics` (`MetricsAppService`, con `[Authorize(SmartPantryPermissions.ViewMetrics)]` en la clase). Sin sesión responde 401; un usuario sin el permiso responde 403.
- **Cálculo:** se hace en la base, con una sola consulta agrupada por tipo y resultado, sin cargar los registros en memoria. El promedio total es suma de duraciones sobre cantidad de llamadas, no un promedio de promedios.
- **Sin llamadas:** los totales son 0 y el promedio es `null`; la pantalla lo muestra como "No disponible", sin inventar un 0.
- **Desglose por tipo:** siempre trae las dos filas (`Barcode` y `Text`), aunque una no tenga llamadas, para que la pantalla no tenga que adivinar.
- **Privacidad:** solo se leen los registros de `ExternalCallLog` (tipo, duración, resultado y fecha). No se guardan ni se muestran datos de autenticación, respuestas completas, notas ni preferencias de nadie.
- **Sin migración:** es solo lectura. Lo único nuevo en la base es el permiso, que se carga con el DbMigrator.
- **Pantalla:** tarjetas con los totales y tabla con el desglose. Estados de carga, error con "Reintentar" y vacío (sin llamadas registradas). La ruta usa `authGuard` y `permissionGuard`, y el menú "Métricas" solo aparece con el permiso. Ocultar el menú no reemplaza la autorización: el servidor es quien responde 403.
- **Pruebas:** las pruebas de aplicación usan `AlwaysAllowAuthorizationService`, así que no prueban la política HTTP. Solo verifican el cálculo y que la clase exija `ViewMetrics`; el 401 y el 403 se comprobaron por Swagger y `curl`.
- **Limitación:** no hay filtro por fechas; las métricas son acumuladas desde el primer registro.

### Revisión global de pantallas (issue #48)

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

Decisiones: la fecha de vencimiento ya pasada se permite a propósito, porque el ítem se destaca como "Vencido" en Mi despensa. Un aviso al cargar una fecha vencida queda como posible mejora.

### Manejo de errores
Las llamadas del listado, la edición, el consumo y la eliminación usan `skipHandleError`, para mostrar mensajes propios en lugar del cuadro genérico de ABP:
- Fallo al cargar: aviso con botón "Reintentar".
- Ítem inexistente o de otro usuario (404): aviso "El ítem ya no existe" y recarga de la lista.
- Otros fallos: aviso "No pudimos completar la acción".
- Datos rechazados por el servidor (400): se muestra el mensaje que devuelve el servidor y el formulario conserva lo ingresado.

Un ítem de otro usuario se responde con **404** (no se revela que existe).

### Ancho reducido
En pantallas de menos de 768 px la tabla se muestra como una tarjeta por ítem, con cada dato rotulado (las etiquetas salen de la localización de ABP) y los botones de acción visibles, sin desplazamiento horizontal de la página. En pantallas más anchas se mantiene la tabla. Se comprobó a 375 px.

## Preferencias del usuario (RF-03)

Pantalla `/preferences` para configurar los alérgenos e ingredientes a vigilar y la opción de mostrar alertas en pantalla.

**Decisiones**

- **Un registro por usuario.** Cada persona tiene una única fila de preferencias, con índice único por `UserId`. El usuario siempre sale de la sesión (`CurrentUser.GetId()`) y nunca viaja en la petición, así que nadie puede leer ni modificar las preferencias de otra persona.
- **Valores por defecto sin escribir en la base.** Si la persona nunca guardó preferencias, la lectura devuelve listas vacías y las alertas activadas, sin crear ninguna fila. La fila se crea al guardar por primera vez.
- **Alertas activadas por defecto.** Así quien nunca entró a esta pantalla igualmente ve las advertencias de RF-12.
- **Normalización en el dominio.** Se recortan espacios, se pasa a minúsculas y se eliminan vacíos y repetidos. Máximo 64 caracteres por elemento y 50 elementos por lista.
- **Listas como JSON.** Alérgenos e ingredientes se guardan en una columna de texto con las listas serializadas, porque no se consultan por separado.
- **Errores de validación con 400.** Los dos códigos de error de preferencias se mapean a HTTP 400, para distinguirlos de un problema de permisos.

**Frontend**

- **Sin `ListService`.** Hay un único registro por usuario y no una lista paginada, así que alcanza con una llamada simple al servicio generado.
- **Con `skipHandleError`.** El componente maneja sus propios errores: reintento al cargar y mensaje del servidor al guardar. No se muestran códigos de estado como único mensaje.
- **Estados de la pantalla.** Carga, error con reintento y formulario con datos. No tiene estado "vacío": sin preferencias se muestra el formulario con los valores por defecto.
- **Alérgenos con lista fija.** Open Food Facts devuelve los alérgenos como etiquetas en inglés (por ejemplo `en:milk`), por eso se eligen de una lista y se guardan con esa etiqueta. Los ingredientes son texto libre.

## Evidencia de la integración externa (Open Food Facts)

La aplicación consulta Open Food Facts desde el backend. Angular nunca lo llama: usa solo la API propia.

- **Código de barras:** `OpenFoodFactsProductCatalogClient` (en `HttpApi.Host`), registrado con `IHttpClientFactory` y usado desde `Application` a través de la interfaz `IExternalProductCatalogClient`.
- **Texto libre:** Search-a-licious (`OpenFoodFacts:SearchBaseUrl`).
- **Configuración:** ver "Variables de configuración". No se usan claves ni credenciales.
- **Origen de los datos:** el detalle del producto indica que la información viene de Open Food Facts. La aplicación no garantiza que los datos de terceros sean completos ni exactos, y no ofrece consejo médico.
- **Registro de cada llamada:** se guarda el tipo (código o texto), la duración, el resultado (éxito o error) y la fecha, en la tabla `AppExternalCallLogs`. No se guardan tokens, datos de autenticación ni la respuesta completa.
- **Métricas:** la pantalla `/metrics` (solo administrador) se calcula a partir de esos registros.
- **Pruebas:** se usan un mock de `IExternalProductCatalogClient` y respuestas HTTP simuladas, sin Internet.


### Casos comprobados

Casos comprobados durante la revisión de pantallas, con la aplicación conectada a Open Food Facts. Las capturas de cada caso están en la sección "Evidencia" del [Pull Request #49](https://github.com/DesarrolloSoftware-2026-M-J/SmartPantry/pull/49).

| Caso | Qué se vio |
|---|---|
| Búsqueda por código de barras | Resultado del producto encontrado |
| Producto no encontrado | Mensaje de que no hay resultados |
| Búsqueda por texto | Lista de resultados |
| Error al buscar (backend apagado) | Mensaje de error con botón para reintentar |
| Detalle de un producto | Datos del producto y advertencia informativa |
| Métricas como administrador | Totales y desglose por tipo de llamada |
