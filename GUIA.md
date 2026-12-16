# WindowsAC: guía completa

Herramienta de escritorio para **limpiar, optimizar y proteger la privacidad de Windows 11**, con una regla de oro:
**todo lo que cambia se puede deshacer**. Está escrita desde cero en C# (WinForms, .NET), con un tema oscuro morado
(fondo `#09090B`, superficies `#18181B`, acento `#A78BFA`, texto `#FAFAFA`).

La interfaz está en **inglés** y se puede poner en **español** con el selector *English | Español* de la esquina
superior derecha. La elección se recuerda para la próxima vez.

Siempre pide permisos de administrador al abrirse. Los necesita para tocar HKLM, servicios, tareas, DISM y SFC.

---

## Qué hace

El menú lateral se divide en cuatro bloques.

### General

| Sección | Qué muestra |
|---|---|
| **Panel** | Es la portada. Tiene cuatro cifras: espacio libre en C:, limpieza posible, memoria y ajustes aplicados. El botón grande **«Iniciar análisis del sistema»** mide los temporales y revisa el registro, los restos de programas, los programas de inicio y los ajustes. Con eso calcula una **puntuación de 0 a 100** y muestra una lista de comprobaciones con enlaces «Revisar →» a la sección que corresponde. También muestra los datos de tu equipo (Windows, procesador, gráfica, memoria, tiempo encendido), el progreso de cada categoría de ajustes y cuatro **acciones rápidas**: Privacidad total, Optimizar rendimiento, Liberar espacio y Reparar Windows. |

### Limpieza

| Sección | Qué hace | ¿Se puede deshacer? |
|---|---|---|
| **Limpieza** | Mide y borra estas categorías, y muestra el tamaño antes de borrar: <ul><li>temporales del usuario y de Windows</li><li>cachés de Chrome, Edge, Brave, Vivaldi, Opera y Firefox</li><li>descargas de Windows Update</li><li>cachés de sombreadores (DirectX, NVIDIA, AMD, Intel)</li><li>informes de errores</li><li>miniaturas y papelera</li></ul> | No, porque son temporales que se regeneran. La papelera viene desmarcada. |
| **Restos de programas** | Busca carpetas vacías y carpetas de programas ya desinstalados en Archivos de programa, ProgramData y AppData. | Sí. No se borran: van a una **cuarentena** desde la que se devuelven con un clic. |
| **Registro de Windows** | Busca entradas huérfanas: <ul><li>desinstaladores de programas que ya no existen</li><li>rutas de apps y DLL compartidas</li><li>carpetas de instalador</li><li>cachés del Explorador</li><li>inicio roto</li></ul> Nunca toca nada de `C:\Windows`. | Sí. Antes de borrar exporta las claves a `.reg`, que se restauran desde «Copias de seguridad». |
| **Aplicaciones** | Quita apps preinstaladas. Reconoce unas 60 de Microsoft (Noticias, MSN, Solitaire, Clipchamp, Paint 3D, Correo antiguo, Copilot…) y unas 40 de terceros (Candy Crush, TikTok, Netflix, Disney+, Spotify, McAfee…). También lista los programas de escritorio y abre su desinstalador. | Las apps de la Tienda sí: se quitan solo para tu usuario y se reinstalan desde «Apps quitadas». Los programas de escritorio no, porque se usa su propio desinstalador. |

### Optimización: 67 interruptores reversibles

Las cuatro páginas funcionan igual:

- **Tarjetas por grupo** a dos o tres columnas, según el ancho de la ventana.
- **«Selección rápida ▾»**: recomendados, todo, o desmarcar todo.
- **«Limpiar selección»**: vuelve a como estaba.
- **«Volver a detectar»**: relee el estado real del equipo.
- **Buscador**: no distingue mayúsculas ni tildes, y con 3 letras o menos busca por inicio de palabra.
- **Barra inferior**: muestra los cambios pendientes y el botón **«Aplicar cambios»**.

| Sección | Grupos y ajustes |
|---|---|
| **Privacidad** (27) | <ul><li>*Telemetría y diagnóstico*: DiagTrack, tareas CEIP, comentarios, informe de errores, telemetría de .NET/PowerShell y de NVIDIA</li><li>*Anuncios y contenido sugerido*: ID de publicidad, consejos y apps sugeridas, pantalla de bloqueo, Bing en la búsqueda, página Inicio de Configuración, notificaciones</li><li>*Inteligencia artificial*: Copilot, Recall, Click to Do, IA de Edge, Chrome, Paint y Bloc de notas</li><li>*Ubicación, actividad y permisos*: historial de actividad, datos de escritura y voz, portapapeles en la nube, permisos de apps, ubicación, «Buscar mi dispositivo»</li><li>*Navegadores*: datos de Edge, anuncios y noticias de Edge</li></ul> |
| **Rendimiento** (12) | <ul><li>*Efectos visuales*: animaciones, transparencia, menús rápidos</li><li>*Arranque y segundo plano*: retraso de inicio, apps en segundo plano, cierre rápido</li><li>*Juegos y multimedia*: Game DVR, Modo de juego, programación de GPU por hardware, prioridad multimedia</li><li>*Energía y disco*: plan Alto rendimiento, marca de último acceso NTFS</li></ul> |
| **Sistema** (13) | <ul><li>*Windows Update*: entrega P2P, no reiniciar solo, no recibir novedades en pruebas, no instalar apps complementarias, no instalar controladores</li><li>*Almacenamiento y memoria*: Sensor de almacenamiento, paginación automática, hibernación</li><li>*Arranque, seguridad y controladores*: inicio rápido, cifrado automático BitLocker, tareas de actualización de NVIDIA</li><li>*Teclado y ratón*: aceleración del ratón, atajo de Teclas especiales</li></ul> |
| **Personalización** (15) | <ul><li>*Explorador*: abrir en «Este equipo», extensiones, archivos ocultos, ocultar «Inicio» y «Galería», menú contextual clásico</li><li>*Barra de tareas*: alinear a la izquierda, búsqueda como icono, ocultar Vista de tareas, Widgets, «Finalizar tarea», último clic, no combinar botones</li><li>*Menú Inicio*: ocultar «Recomendado»</li><li>*Apariencia*: tema oscuro</li></ul> |

Varios de estos ajustes, sobre todo los de IA, barra de tareas, Explorador y Windows Update, se inspiran en la lista
de funciones del proyecto libre Win11Debloat. Están reescritos desde cero y todos se pueden deshacer. Si un ajuste
necesita reiniciar el Explorador, WindowsAC ofrece hacerlo al terminar.

### Herramientas

| Sección | Qué hace | ¿Se puede deshacer? |
|---|---|---|
| **Programas de inicio** | Activa y desactiva lo que se abre al iniciar sesión, igual que el Administrador de tareas (claves `StartupApproved`). | Sí, con el botón contrario. |
| **Tareas programadas** | Lista, busca, activa y desactiva tareas. Las de Microsoft están ocultas por defecto. | Sí, con el botón contrario. |
| **Reparar Windows** | `DISM /RestoreHealth` + `sfc /scannow` con salida en directo y botón Cancelar. También limpia componentes antiguos (WinSxS) y vacía la caché DNS. | No aplica: reparan, no cambian ajustes. |
| **Historial** | Todo lo hecho (o simulado), con fecha y hora. | — |

### Cómo funciona el «deshacer» de los interruptores

1. Al **aplicar** un ajuste por primera vez, WindowsAC guarda el valor exacto que tenía cada cosa
   (valor del registro, tipo de inicio de un servicio, estado de una tarea, plan de energía…) en
   `Escritorio\Backups WindowsAC\copias\<ajuste>.txt`.
2. Al **apagar** el interruptor, restaura ese estado exacto y borra la copia. Si el ajuste creó claves
   nuevas, solo borra las que hayan quedado vacías.
3. Si no hay copia (por ejemplo, porque el ajuste ya estaba hecho a mano o con otra herramienta), vuelve a los
   **valores por defecto de Windows**.

El interruptor encendido significa «ajuste aplicado». WindowsAC **detecta al abrir** lo que ya está configurado, así que
verás encendido lo que ya tuvieras. Un cambio pendiente se marca en ámbar y no se toca nada hasta pulsar
**«Aplicar cambios»**, que antes enseña un resumen.

### Punto de restauración y registro

- Antes del **primer cambio** de cada sesión se crea un punto de restauración del sistema. Se activa o desactiva con el
  interruptor del pie del menú lateral. Si la Protección del sistema está desactivada en C:, la app avisa y te deja
  elegir si continuar.
- Todo queda anotado en `Escritorio\Backups WindowsAC\registro.log` (sección **Historial**).

| Qué | Dónde |
|---|---|
| Registro de acciones | `Escritorio\Backups WindowsAC\registro.log` |
| Copias de los ajustes | `Escritorio\Backups WindowsAC\copias\*.txt` |
| Copias del registro (.reg) | `Escritorio\Backups WindowsAC\copias\registro\<fecha>\` |
| Apps quitadas | `Escritorio\Backups WindowsAC\copias\apps-quitadas.txt` |
| Cuarentena de carpetas | `Escritorio\Backups WindowsAC\cuarentena\` |

La carpeta **Backups WindowsAC** se crea en tu Escritorio la primera vez que la app guarda algo. No la borres mientras
quieras poder deshacer cambios. Si venías de la versión 1.0.0, las copias que había en `C:\ProgramData\WindowsAC` se
trasladan solas a esta carpeta al abrir la 1.0.1.

---

## Compilar

### Requisitos

- Windows 10 u 11 de 64 bits.
- **SDK de .NET 8 o posterior**. Se recomienda .NET 10 (LTS), porque .NET 8 y 9 ya no reciben parches.
  El SDK 10 compila sin problemas este proyecto, que apunta a `net8.0-windows`.

  ```powershell
  winget install Microsoft.DotNet.SDK.10
  ```

  Comprueba que está con `dotnet --list-sdks`.

### Compilar y ejecutar

Desde la carpeta del proyecto (donde está `WindowsAC.csproj`):

```powershell
dotnet build -c Release
```

El ejecutable queda en `bin\Release\net8.0-windows\WindowsAC.exe`. Al abrirlo, Windows pide permiso de administrador.

El proyecto usa `RollForward=LatestMajor`, así que funciona con el runtime de escritorio 8, 9 o 10, el que tengas.

### Un único .exe para llevar a otro PC (opcional)

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Queda en `bin\Release\net8.0-windows\win-x64\publish\WindowsAC.exe` y no necesita .NET instalado.

---

## Usar

1. Abre `WindowsAC.exe` y acepta el aviso de administrador.
2. **Prueba primero en modo simulación**. No modifica nada: solo anota lo que haría.

   ```powershell
   .\WindowsAC.exe --simulacion
   ```

   La cabecera muestra la píldora «Modo simulación» y el Historial dice qué se habría hecho.
3. Recorrido recomendado:
   - **Panel** → *Iniciar análisis del sistema* → sigue los enlaces «Revisar →».
   - **Limpieza** → revisa tamaños → *Limpiar lo marcado*. Cierra antes los navegadores.
   - **Privacidad** → *Selección rápida ▾ → Privacidad total* → revisa → *Aplicar cambios*.
   - **Rendimiento**, **Sistema** y **Personalización** → *Selección rápida ▾ → Marcar los recomendados* → *Aplicar cambios*.
   - Algunos ajustes piden **cerrar sesión, reiniciar o reiniciar el Explorador**. Lo indica su etiqueta y el resumen final.
4. Para deshacer: apaga el interruptor y pulsa *Aplicar cambios*. También puedes usar *Selección rápida ▾ → Desmarcar todo*.

Para abrir directamente una sección:

`--pagina=panel|limpieza|restos|registro|apps|privacidad|rendimiento|sistema|personalizacion|inicio|tareas|reparar|historial`

Para abrirla en un idioma solo esta vez (sin cambiar la elección guardada): `--lang=es` o `--lang=en`.

### Avisos

- En **Restos de programas** se usa una heurística: las carpetas que no están vacías son *sospechosas*, no seguras
  (pueden ser partidas guardadas o datos de programas portátiles). Por eso no vienen marcadas y van a cuarentena.
- **Limpiar el registro** apenas acelera Windows. Sirve para quitar restos y entradas rotas.
- **Plan Alto rendimiento**, **Desactivar hibernación** e **Inicio rápido** gastan más batería o alargan el arranque.
  No están entre los «Recomendados».
- **Ocultar «Recomendado» de Inicio** puede no tener efecto en algunas ediciones de Windows 11 Home.
- **Impedir apps en segundo plano** puede retrasar las notificaciones de apps de la Tienda.
- En Windows 11 Home algunas directivas (por ejemplo, `AllowTelemetry=0`) se aplican como el nivel mínimo que permite la edición.
- La app trabaja sobre el usuario con el que se ejecuta como administrador. Si usas una cuenta estándar y otra de
  administrador, los ajustes de usuario se aplican a la cuenta de administrador.

---

## Estructura del código

```
WindowsAC.csproj       Proyecto (.NET 8, WinForms, x64)
app.manifest           Pide administrador (requireAdministrator)
app.ico                Icono
Program.cs             Arranque y argumentos (--simulacion, --pagina=, --lang=)
Idioma.cs              Idioma de la interfaz: L.T("español", "English"), inglés por defecto
Nucleo/
  Sistema.cs           Rutas, procesos, PowerShell, modo simulación, reinicio del Explorador
  Registro.cs          Registro de acciones (registro.log)
  PuntoRestauracion.cs Punto de restauración antes del primer cambio
  Ajustes.cs           Pasos reversibles (registro, servicio, tarea, energía) y gestor de copias
  Catalogo.cs          Los 67 interruptores, por categoría y grupo
  InfoEquipo.cs        Datos del equipo y análisis del panel principal
  Limpieza.cs          Medición y borrado de temporales y cachés
  Restos.cs            Carpetas sobrantes y cuarentena
  LimpiezaRegistro.cs  Entradas huérfanas con copia .reg
  Aplicaciones.cs      Apps de la Tienda y programas instalados
  Inicio.cs            Programas de inicio (StartupApproved)
  Tareas.cs            Tareas programadas
  Reparacion.cs        DISM/SFC con salida en directo
Interfaz/
  Tema.cs              Colores, fuentes, iconos y fábricas de controles oscuros
  Controles.cs         Botones, tarjetas, pestañas, barras, buscador, menú lateral y logotipo
  Interruptor.cs       Interruptor dibujado a mano
  VentanaPrincipal.cs  Ventana con menú lateral por secciones
  PaginaPanel.cs       Panel principal (dashboard)
  PaginaAjustes.cs     Páginas de interruptores con tarjetas, buscador y selección rápida
  Pagina*.cs           Resto de secciones
```

Para añadir un interruptor nuevo basta con una entrada en `Nucleo/Catalogo.cs`, dentro del grupo que toque. Si solo usa
pasos de registro, servicio o tarea, el deshacer funciona solo.

> El código evita a propósito las novedades de C# posteriores a la versión 5. Así también se puede comprobar
> con el compilador que trae Windows (`csc.exe` de .NET Framework) sin instalar el SDK.
