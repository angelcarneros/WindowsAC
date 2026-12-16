using System.Collections.Generic;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    /// <summary>Todos los ajustes reversibles, por categoría (página) y grupo (tarjeta).</summary>
    public static class Catalogo
    {
        public const string Privacidad = "privacidad";
        public const string Rendimiento = "rendimiento";
        public const string SistemaCat = "sistema";
        public const string Personalizacion = "personalizacion";

        public static readonly string[] Categorias = { Privacidad, Rendimiento, SistemaCat, Personalizacion };

        private const string Pol = @"SOFTWARE\Policies\Microsoft\Windows\";
        private const string CuPol = @"Software\Policies\Microsoft\Windows\";
        private const string Cv = @"Software\Microsoft\Windows\CurrentVersion\";
        private const string Cdm = Cv + "ContentDeliveryManager";
        private const string ExplorerAdv = Cv + @"Explorer\Advanced";
        private const string Consent = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
        private const string Multimedia = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        private const string Edge = @"SOFTWARE\Policies\Microsoft\Edge";
        private const string Chrome = @"SOFTWARE\Policies\Google\Chrome";

        public static string AvisoReinicio { get { return L.T("Requiere reiniciar", "Requires restart"); } }
        public static string AvisoSesion { get { return L.T("Requiere cerrar sesión", "Requires sign-out"); } }
        public static string AvisoExplorador { get { return L.T("Requiere reiniciar el Explorador", "Requires restarting Explorer"); } }

        private static List<Ajuste> todos;

        public static List<Ajuste> Todos
        {
            get
            {
                if (todos == null) todos = Crear();
                return todos;
            }
        }

        /// <summary>Vuelve a crear el catálogo (por ejemplo, tras cambiar de idioma).</summary>
        public static void Reiniciar()
        {
            todos = null;
        }

        public static string NombreCategoria(string cat)
        {
            switch (cat)
            {
                case Privacidad: return L.T("Privacidad", "Privacy");
                case Rendimiento: return L.T("Rendimiento", "Performance");
                case SistemaCat: return L.T("Sistema", "System");
                default: return L.T("Personalización", "Personalization");
            }
        }

        // ---- ayudantes ----
        private static Paso LM(string ruta, string nombre, int v) { return new PasoRegistro(RegistryHive.LocalMachine, ruta, nombre, RegistryValueKind.DWord, v, null); }
        private static Paso LM(string ruta, string nombre, int v, int def) { return new PasoRegistro(RegistryHive.LocalMachine, ruta, nombre, RegistryValueKind.DWord, v, def); }
        private static Paso CU(string ruta, string nombre, int v) { return new PasoRegistro(RegistryHive.CurrentUser, ruta, nombre, RegistryValueKind.DWord, v, null); }
        private static Paso CU(string ruta, string nombre, int v, int def) { return new PasoRegistro(RegistryHive.CurrentUser, ruta, nombre, RegistryValueKind.DWord, v, def); }
        private static Paso CUs(string ruta, string nombre, string v, string def) { return new PasoRegistro(RegistryHive.CurrentUser, ruta, nombre, RegistryValueKind.String, v, def); }
        private static Paso LMs(string ruta, string nombre, string v, string def) { return new PasoRegistro(RegistryHive.LocalMachine, ruta, nombre, RegistryValueKind.String, v, def); }
        private static Paso CuClave(string ruta, string nombre, int v) { return new PasoRegistro(RegistryHive.CurrentUser, ruta, nombre, RegistryValueKind.DWord, v, PasoRegistro.BorrarClave); }
        private static Paso Servicio(string nombre, int porDefecto) { return new PasoServicio(nombre, 4, porDefecto); }
        private static Paso Tarea(string ruta) { return new PasoTarea(ruta); }

        private static string catActual;
        private static string grupoActual;

        private static void Grupo(string cat, string grupo)
        {
            catActual = cat;
            grupoActual = L.Ingles ? CatalogoIngles.Grupo(grupo) : grupo;
        }

        private static void A(List<Ajuste> l, string id, string nombre, string desc, bool recomendado, string aviso, params Paso[] pasos)
        {
            Ajuste a = new Ajuste();
            a.Categoria = catActual;
            a.Grupo = grupoActual;
            a.Id = id;
            a.Nombre = nombre;
            a.Descripcion = desc;
            if (L.Ingles) CatalogoIngles.Traducir(a);
            a.Recomendado = recomendado;
            a.Aviso = aviso;
            a.Pasos.AddRange(pasos);
            l.Add(a);
        }

        private static List<Ajuste> Crear()
        {
            List<Ajuste> l = new List<Ajuste>();

            // ====================================================================== PRIVACIDAD
            Grupo(Privacidad, "Telemetría y diagnóstico");
            A(l, "telemetria", "Desactivar la telemetría de Windows",
                "Datos de diagnóstico al mínimo; desactiva DiagTrack («Experiencias del usuario y telemetría asociadas») y el servicio de mensajes push WAP.", true, AvisoReinicio,
                LM(Pol + "DataCollection", "AllowTelemetry", 0),
                LM(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0),
                LM(Pol + "DataCollection", "DoNotShowFeedbackNotifications", 1),
                LM(Pol + "DataCollection", "LimitDiagnosticLogCollection", 1),
                LM(Pol + "DataCollection", "LimitDumpCollection", 1),
                Servicio("DiagTrack", 2),
                Servicio("dmwappushservice", 3));
            A(l, "tareas_telemetria", "Desactivar tareas de recopilación de datos",
                "Tareas del Programa para la mejora de la experiencia, el evaluador de compatibilidad y el diagnóstico de disco.", true, null,
                Tarea(@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser"),
                Tarea(@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp"),
                Tarea(@"\Microsoft\Windows\Application Experience\ProgramDataUpdater"),
                Tarea(@"\Microsoft\Windows\Application Experience\PcaPatchDbTask"),
                Tarea(@"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator"),
                Tarea(@"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip"),
                Tarea(@"\Microsoft\Windows\Autochk\Proxy"),
                Tarea(@"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector"),
                Tarea(@"\Microsoft\Windows\Feedback\Siuf\DmClient"),
                Tarea(@"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload"));
            A(l, "comentarios", "No pedir comentarios a Microsoft",
                "Desactiva las ventanas que preguntan tu opinión sobre Windows.", true, null,
                CU(@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0));
            A(l, "errores", "Desactivar el informe de errores de Windows",
                "Los cierres inesperados de programas dejan de enviarse a Microsoft.", false, null,
                LM(@"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1),
                LM(Pol + "Windows Error Reporting", "Disabled", 1));
            A(l, "telemetria_dev", "Desactivar la telemetría de .NET y PowerShell",
                "Variables de entorno que piden a la CLI de .NET y a PowerShell 7 que no envíen datos de uso.", true, AvisoSesion,
                LMs(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "DOTNET_CLI_TELEMETRY_OPTOUT", "1", null),
                LMs(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "POWERSHELL_TELEMETRY_OPTOUT", "1", null));
            A(l, "nvidia_telemetria", "Desactivar la telemetría de NVIDIA",
                "Tareas de informes de NVIDIA (NvTmRep, NvTmMon) y su contenedor de telemetría, si existe.", true, null,
                new PasoTareasPatron("nvidia-telemetria", @"^(NvTmRep|NvTmMon)"),
                Servicio("NvTelemetryContainer", 2));

            Grupo(Privacidad, "Anuncios y contenido sugerido");
            A(l, "publicidad", "Desactivar el ID de publicidad",
                "Las apps dejan de poder usar un identificador para mostrarte anuncios personalizados.", true, null,
                CU(Cv + "AdvertisingInfo", "Enabled", 0, 1),
                LM(Pol + "AdvertisingInfo", "DisabledByGroupPolicy", 1));
            A(l, "experiencias", "Quitar consejos, trucos y contenido sugerido",
                "Sin apps sugeridas en Inicio, consejos en Configuración, apps instaladas en silencio ni recomendaciones basadas en tus datos.", true, AvisoSesion,
                CU(Cv + "Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1),
                CU(CuPol + "CloudContent", "DisableTailoredExperiencesWithDiagnosticData", 1),
                CU(Cdm, "SubscribedContent-338388Enabled", 0, 1),
                CU(Cdm, "SubscribedContent-338389Enabled", 0, 1),
                CU(Cdm, "SubscribedContent-338393Enabled", 0, 1),
                CU(Cdm, "SubscribedContent-353694Enabled", 0, 1),
                CU(Cdm, "SubscribedContent-353696Enabled", 0, 1),
                CU(Cdm, "SystemPaneSuggestionsEnabled", 0, 1),
                CU(Cdm, "SilentInstalledAppsEnabled", 0, 1),
                CU(Cdm, "SoftLandingEnabled", 0, 1),
                CU(ExplorerAdv, "ShowSyncProviderNotifications", 0, 1),
                CU(ExplorerAdv, "Start_IrisRecommendations", 0, 1),
                LM(Pol + "CloudContent", "DisableWindowsConsumerFeatures", 1));
            A(l, "pantalla_bloqueo", "Quitar consejos y trucos de la pantalla de bloqueo",
                "La pantalla de bloqueo muestra solo tu fondo, sin datos curiosos ni anuncios.", true, null,
                CU(Cdm, "RotatingLockScreenOverlayEnabled", 0, 1),
                CU(Cdm, "SubscribedContent-338387Enabled", 0, 1));
            A(l, "bing", "Quitar Bing y Copilot de la búsqueda",
                "La búsqueda de Inicio solo busca en tu equipo: más rápida y sin enviar lo que escribes.", true, AvisoSesion,
                CU(CuPol + "Explorer", "DisableSearchBoxSuggestions", 1),
                CU(Cv + "Search", "BingSearchEnabled", 0),
                CU(Cv + "SearchSettings", "IsDynamicSearchBoxEnabled", 0, 1));
            A(l, "config_home", "Ocultar la página Inicio de Configuración",
                "Quita la portada de Configuración, donde Windows muestra anuncios de Microsoft 365, Copilot y Game Pass.", false, null,
                LMs(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "SettingsPageVisibility", "hide:home", null));
            A(l, "notificaciones", "Desactivar todas las notificaciones",
                "Ninguna app ni Windows mostrará avisos emergentes. Útil para concentrarse; ojo, también los de mensajería.", false, null,
                CU(Cv + "PushNotifications", "ToastEnabled", 0, 1));

            Grupo(Privacidad, "Inteligencia artificial");
            A(l, "copilot", "Desactivar Microsoft Copilot",
                "Quita el asistente Copilot de Windows y su botón de la barra de tareas.", true, AvisoSesion,
                CU(CuPol + "WindowsCopilot", "TurnOffWindowsCopilot", 1),
                LM(Pol + "WindowsCopilot", "TurnOffWindowsCopilot", 1),
                CU(ExplorerAdv, "ShowCopilotButton", 0));
            A(l, "recall", "Desactivar Windows Recall",
                "Impide que Windows haga capturas periódicas de la pantalla para «recordar» lo que hiciste.", true, AvisoReinicio,
                LM(Pol + "WindowsAI", "DisableAIDataAnalysis", 1),
                CU(CuPol + "WindowsAI", "DisableAIDataAnalysis", 1),
                LM(Pol + "WindowsAI", "AllowRecallEnablement", 0));
            A(l, "clicktodo", "Desactivar Click to Do (análisis de texto e imágenes)",
                "Windows deja de analizar con IA lo que hay en pantalla.", true, null,
                CU(CuPol + "WindowsAI", "DisableClickToDo", 1),
                LM(Pol + "WindowsAI", "DisableClickToDo", 1));
            A(l, "ia_edge", "Desactivar la IA de Microsoft Edge",
                "Quita Copilot de la barra lateral, la escritura asistida y el acceso de Copilot al contenido de las páginas.", true, null,
                LM(Edge, "HubsSidebarEnabled", 0),
                LM(Edge, "CopilotPageContext", 0),
                LM(Edge, "CopilotCDPPageContext", 0),
                LM(Edge, "ComposeInlineEnabled", 0),
                LM(Edge, "Microsoft365CopilotChatIconEnabled", 0));
            A(l, "ia_chrome", "Desactivar la IA de Google Chrome",
                "Desactiva Gemini, el modelo local de IA, «Ayúdame a escribir» y la comparación de pestañas con IA.", false, null,
                LM(Chrome, "GeminiSettings", 1),
                LM(Chrome, "GenAILocalFoundationalModelSettings", 1),
                LM(Chrome, "HelpMeWriteSettings", 2),
                LM(Chrome, "TabCompareSettings", 2));
            A(l, "ia_paint", "Desactivar la IA de Paint",
                "Quita Cocreator, el relleno y el borrado generativos, el creador de imágenes y la eliminación de fondo.", true, null,
                LM(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableCocreator", 1),
                LM(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeFill", 1),
                LM(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator", 1),
                LM(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeErase", 1),
                LM(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableRemoveBackground", 1));
            A(l, "ia_notepad", "Desactivar la IA del Bloc de notas",
                "Quita las funciones de reescritura y resumen con IA del Bloc de notas.", true, null,
                LM(@"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1));

            Grupo(Privacidad, "Ubicación, actividad y permisos");
            A(l, "actividad", "Desactivar el historial de actividad",
                "Windows deja de guardar y enviar las aplicaciones y archivos que usas.", true, null,
                LM(Pol + "System", "EnableActivityFeed", 0),
                LM(Pol + "System", "PublishUserActivities", 0),
                LM(Pol + "System", "UploadUserActivities", 0));
            A(l, "escritura", "No recopilar datos de escritura, entintado ni voz",
                "Windows deja de aprender de lo que escribes y dices y de enviarlo para mejorar el reconocimiento.", true, null,
                CU(@"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1, 0),
                CU(@"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1, 0),
                CU(@"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0, 1),
                CU(@"Software\Microsoft\Personalization\Settings", "AcceptedPrivacyPolicy", 0),
                CU(@"Software\Microsoft\Input\TIPC", "Enabled", 0, 1),
                CU(@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0));
            A(l, "portapapeles", "No sincronizar el portapapeles en la nube",
                "El historial del portapapeles sigue funcionando, pero solo en este equipo.", true, null,
                LM(Pol + "System", "AllowCrossDeviceClipboard", 0));
            A(l, "permisos", "Bloquear a las apps el acceso a diagnósticos e información de cuenta",
                "Las apps de la Tienda no podrán leer tu nombre, tu foto de cuenta ni diagnósticos de otras apps.", true, null,
                LMs(Consent + "appDiagnostics", "Value", "Deny", "Allow"),
                LMs(Consent + "userAccountInformation", "Value", "Deny", "Allow"));
            A(l, "ubicacion", "Desactivar el acceso a la ubicación",
                "Ninguna app podrá usar tu ubicación (mapas, tiempo local…).", false, null,
                LMs(Consent + "location", "Value", "Deny", "Allow"));
            A(l, "buscar_dispositivo", "Desactivar «Buscar mi dispositivo»",
                "Windows deja de enviar periódicamente la ubicación del portátil a tu cuenta de Microsoft.", false, null,
                LM(@"SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice", 0));

            Grupo(Privacidad, "Navegadores");
            A(l, "edge", "Limitar la recopilación de datos de Microsoft Edge",
                "Sin datos de diagnóstico opcionales, personalización de anuncios ni búsquedas sugeridas.", false, null,
                LM(Edge, "DiagnosticData", 0),
                LM(Edge, "PersonalizationReportingEnabled", 0),
                LM(Edge, "SearchSuggestEnabled", 0));
            A(l, "edge_anuncios", "Quitar anuncios, sugerencias y noticias de Edge",
                "Nueva pestaña sin noticias ni sitios patrocinados, sin asistente de compras, recompensas ni pestañas promocionales.", true, null,
                LM(Edge, "ShowRecommendationsEnabled", 0),
                LM(Edge, "SpotlightExperiencesAndRecommendationsEnabled", 0),
                LM(Edge, "NewTabPageContentEnabled", 0),
                LM(Edge, "NewTabPageHideDefaultTopSites", 1),
                LM(Edge, "EdgeShoppingAssistantEnabled", 0),
                LM(Edge, "ShowMicrosoftRewards", 0),
                LM(Edge, "PromotionalTabsEnabled", 0));

            // ====================================================================== RENDIMIENTO
            Grupo(Rendimiento, "Efectos visuales");
            A(l, "animaciones", "Reducir animaciones y efectos visuales",
                "Quita animaciones de ventanas y barra de tareas, Aero Peek y sombras de iconos. Windows se nota más ágil.", true, AvisoSesion,
                CUs(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", "1"),
                CU(ExplorerAdv, "TaskbarAnimations", 0, 1),
                CU(ExplorerAdv, "ListviewAlphaSelect", 0, 1),
                CU(ExplorerAdv, "ListviewShadow", 0, 1),
                CU(@"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0, 1));
            A(l, "transparencia", "Desactivar los efectos de transparencia",
                "Menos trabajo para la GPU y la batería.", false, null,
                CU(Cv + @"Themes\Personalize", "EnableTransparency", 0, 1));
            A(l, "menus", "Menús y descripciones más rápidos",
                "Los menús se abren sin la espera por defecto de 400 ms.", true, AvisoSesion,
                CUs(@"Control Panel\Desktop", "MenuShowDelay", "100", "400"),
                CUs(@"Control Panel\Mouse", "MouseHoverTime", "200", "400"));

            Grupo(Rendimiento, "Arranque y segundo plano");
            A(l, "retraso_inicio", "Quitar el retraso de los programas de inicio",
                "Windows no espera unos segundos antes de lanzar los programas de inicio.", true, null,
                CU(Cv + @"Explorer\Serialize", "StartupDelayInMSec", 0),
                CU(Cv + @"Explorer\Serialize", "WaitForIdleState", 0));
            A(l, "segundo_plano", "Impedir que las apps de la Tienda funcionen en segundo plano",
                "Ahorra memoria y batería. Puede retrasar notificaciones de algunas apps de la Tienda.", false, null,
                LM(Pol + "AppPrivacy", "LetAppsRunInBackground", 2));
            A(l, "cerrar_rapido", "Cerrar más rápido las apps que no responden",
                "Al apagar, Windows espera menos a los programas colgados. Puede cerrar sin guardar un programa bloqueado.", false, AvisoSesion,
                CUs(@"Control Panel\Desktop", "WaitToKillAppTimeout", "5000", null),
                CUs(@"Control Panel\Desktop", "HungAppTimeout", "3000", null));

            Grupo(Rendimiento, "Juegos y multimedia");
            A(l, "gamedvr", "Desactivar la grabación en segundo plano (Game DVR)",
                "La Barra de juego deja de grabar continuamente los últimos minutos de juego: libera GPU y disco.", true, null,
                CU(@"System\GameConfigStore", "GameDVR_Enabled", 0, 1),
                CU(Cv + "GameDVR", "AppCaptureEnabled", 0),
                LM(Pol + "GameDVR", "AllowGameDVR", 0));
            A(l, "modo_juego", "Activar el Modo de juego",
                "Windows da prioridad al juego en primer plano y aplaza Windows Update mientras juegas.", true, null,
                CU(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1),
                CU(@"Software\Microsoft\GameBar", "AllowAutoGameMode", 1));
            A(l, "hags", "Programación de GPU acelerada por hardware",
                "La tarjeta gráfica (RTX y similares) gestiona su propia memoria: menos latencia en juegos.", true, AvisoReinicio,
                LM(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2));
            A(l, "multimedia", "Dar prioridad a juegos y multimedia",
                "Menos CPU reservada para tareas de fondo y más prioridad de CPU, GPU y disco para juegos. Sin limitación de red al reproducir.", true, AvisoReinicio,
                LM(Multimedia, "SystemResponsiveness", 10, 20),
                LM(Multimedia, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF), 10),
                LM(Multimedia + @"\Tasks\Games", "GPU Priority", 8, 8),
                LM(Multimedia + @"\Tasks\Games", "Priority", 6, 2),
                new PasoRegistro(RegistryHive.LocalMachine, Multimedia + @"\Tasks\Games", "Scheduling Category", RegistryValueKind.String, "High", "Medium"),
                new PasoRegistro(RegistryHive.LocalMachine, Multimedia + @"\Tasks\Games", "SFIO Priority", RegistryValueKind.String, "High", "Normal"));

            Grupo(Rendimiento, "Energía y disco");
            A(l, "plan_energia", "Plan de energía Alto rendimiento",
                "La CPU baja menos de frecuencia. Ideal enchufado; gasta más batería. Al deshacer vuelve tu plan.", false, null,
                new PasoPlanEnergia());
            A(l, "ntfs", "No registrar la fecha de último acceso de archivos",
                "Ahorra una escritura en disco cada vez que se lee un archivo.", true, AvisoReinicio,
                LM(@"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", unchecked((int)0x80000001), unchecked((int)0x80000002)));

            // ====================================================================== SISTEMA
            Grupo(SistemaCat, "Windows Update");
            A(l, "p2p", "Desactivar compartir actualizaciones con otros equipos",
                "Windows Update descarga solo de Microsoft y no usa tu conexión para enviar actualizaciones a otros (entrega P2P).", true, null,
                LM(Pol + "DeliveryOptimization", "DODownloadMode", 0));
            A(l, "no_reinicio", "No reiniciar solo tras actualizar con la sesión iniciada",
                "Windows Update espera a que tú reinicies si estás usando el equipo.", true, null,
                LM(Pol + @"WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", 1));
            A(l, "actualizaciones_pronto", "No recibir las novedades en cuanto salen",
                "Desactiva «Obtener las actualizaciones más recientes en cuanto estén disponibles» (funciones en pruebas).", false, null,
                LM(@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "IsContinuousInnovationOptedIn", 0));
            A(l, "apps_complemento", "No instalar solas las apps complementarias de dispositivos",
                "Windows deja de descargar apps de fabricantes al conectar ratones, impresoras, auriculares…", true, null,
                LM(Pol + "Device Metadata", "PreventDeviceMetadataFromNetwork", 1));
            A(l, "drivers_wu", "No instalar controladores desde Windows Update",
                "Evita que Windows sustituya tu controlador de NVIDIA u otros por versiones genéricas o antiguas.", false, null,
                LM(Pol + "WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1));

            Grupo(SistemaCat, "Almacenamiento y memoria");
            A(l, "sensor", "Activar el Sensor de almacenamiento",
                "Windows borra solo los temporales y vacía la papelera periódicamente cuando falta espacio.", true, null,
                CU(Cv + @"StorageSense\Parameters\StoragePolicy", "01", 1, 0));
            A(l, "paginacion", "Archivo de paginación administrado automáticamente",
                "Windows decide el tamaño del archivo de paginación. Al deshacer vuelve tu configuración anterior.", true, AvisoReinicio,
                new PasoRegistro(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "PagingFiles",
                    RegistryValueKind.MultiString, new[] { @"?:\pagefile.sys" }, new[] { @"?:\pagefile.sys" }));
            A(l, "hibernacion", "Desactivar la hibernación",
                "Libera hiberfil.sys (≈40 % de la RAM: unos 9-10 GB con 24 GB). También desactiva el inicio rápido.", false, null,
                new PasoHibernacion());

            Grupo(SistemaCat, "Arranque, seguridad y controladores");
            A(l, "inicio_rapido", "Desactivar el inicio rápido",
                "El apagado es un apagado completo: evita problemas con controladores y actualizaciones pendientes. Arranca un poco más lento.", false, null,
                LM(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0, 1));
            A(l, "bitlocker", "Impedir el cifrado automático del dispositivo (BitLocker)",
                "Evita que Windows cifre el disco por su cuenta al iniciar sesión con una cuenta Microsoft. No descifra un disco ya cifrado.", false, null,
                LM(@"SYSTEM\CurrentControlSet\Control\BitLocker", "PreventDeviceEncryption", 1));
            A(l, "nvidia_update", "Desactivar las tareas de actualización de NVIDIA",
                "Las comprobaciones automáticas de controladores y perfiles de NVIDIA dejan de ejecutarse.", true, null,
                new PasoTareasPatron("nvidia-actualizacion", @"^(NvDriverUpdateCheck|NvProfileUpdater|NVIDIA .*SelfUpdate|NvBatteryBoostCheck)"));

            Grupo(SistemaCat, "Teclado y ratón");
            A(l, "raton", "Desactivar la precisión del puntero (aceleración del ratón)",
                "El puntero se mueve siempre la misma distancia por movimiento: más preciso en juegos.", false, AvisoSesion,
                CUs(@"Control Panel\Mouse", "MouseSpeed", "0", "1"),
                CUs(@"Control Panel\Mouse", "MouseThreshold1", "0", "6"),
                CUs(@"Control Panel\Mouse", "MouseThreshold2", "0", "10"));
            A(l, "teclas_especiales", "Desactivar el atajo de Teclas especiales (5 × Mayús)",
                "Pulsar Mayús cinco veces ya no abre el aviso de Teclas especiales (molesto al jugar).", true, null,
                CUs(@"Control Panel\Accessibility\StickyKeys", "Flags", "506", "510"));

            // ====================================================================== PERSONALIZACIÓN
            Grupo(Personalizacion, "Explorador de archivos");
            A(l, "abrir_este_equipo", "Abrir el Explorador en «Este equipo»",
                "Al abrir el Explorador ves tus unidades en lugar de «Inicio».", false, null,
                CU(ExplorerAdv, "LaunchTo", 1));
            A(l, "extensiones", "Mostrar las extensiones de los archivos",
                "Ayuda a detectar archivos peligrosos como «factura.pdf.exe».", true, null,
                CU(ExplorerAdv, "HideFileExt", 0, 1));
            A(l, "ocultos", "Mostrar archivos, carpetas y unidades ocultos", "", false, null,
                CU(ExplorerAdv, "Hidden", 1, 2));
            A(l, "ocultar_inicio_nav", "Ocultar «Inicio» del panel de navegación", "", false, AvisoExplorador,
                CuClave(@"Software\Classes\CLSID\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}", "System.IsPinnedToNameSpaceTree", 0));
            A(l, "ocultar_galeria", "Ocultar «Galería» del panel de navegación", "", false, AvisoExplorador,
                CuClave(@"Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree", 0));
            A(l, "menu_clasico", "Menú contextual clásico (estilo Windows 10)",
                "El clic derecho muestra directamente el menú completo, sin «Mostrar más opciones».", false, AvisoExplorador,
                new PasoRegistro(RegistryHive.CurrentUser, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "",
                    RegistryValueKind.String, "", PasoRegistro.BorrarClave));

            Grupo(Personalizacion, "Barra de tareas");
            A(l, "alinear_izquierda", "Alinear la barra de tareas a la izquierda",
                "Botón Inicio y apps a la izquierda, como en Windows 10.", false, null,
                CU(ExplorerAdv, "TaskbarAl", 0, 1));
            A(l, "busqueda_icono", "Búsqueda como icono en la barra de tareas",
                "Sustituye el cuadro de búsqueda por un icono y deja más espacio.", false, null,
                CU(Cv + "Search", "SearchboxTaskbarMode", 1, 2));
            A(l, "ocultar_vista_tareas", "Ocultar el botón «Vista de tareas»", "", false, null,
                CU(ExplorerAdv, "ShowTaskViewButton", 0, 1));
            A(l, "widgets", "Desactivar Widgets (barra de tareas y pantalla de bloqueo)",
                "Quita el panel de noticias e intereses y sus procesos en segundo plano.", true, AvisoSesion,
                LM(@"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0));
            A(l, "finalizar_tarea", "Mostrar «Finalizar tarea» al hacer clic derecho en una app",
                "Cierra a la fuerza un programa colgado desde la barra de tareas.", true, null,
                CU(ExplorerAdv + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 1));
            A(l, "ultimo_clic", "Clic en una app agrupada abre su última ventana",
                "Comportamiento «Last Active Click»: no hace falta elegir en las miniaturas.", false, AvisoExplorador,
                CU(ExplorerAdv, "LastActiveClick", 1));
            A(l, "no_combinar", "No combinar nunca los botones de la barra de tareas",
                "Cada ventana tiene su propio botón con su título.", false, null,
                CU(ExplorerAdv, "TaskbarGlomLevel", 2, 0));

            Grupo(Personalizacion, "Menú Inicio");
            A(l, "ocultar_recomendados", "Ocultar la sección «Recomendado» del menú Inicio",
                "Quita los archivos recientes y apps sugeridas de Inicio. En algunas ediciones de Windows Home puede no tener efecto.", false, AvisoExplorador,
                LM(Pol + "Explorer", "HideRecommendedSection", 1),
                LM(@"SOFTWARE\Microsoft\PolicyManager\current\device\Start", "HideRecommendedSection", 1),
                LM(@"SOFTWARE\Microsoft\PolicyManager\current\device\Education", "IsEducationEnvironment", 1));

            Grupo(Personalizacion, "Apariencia");
            A(l, "tema_oscuro", "Tema oscuro para Windows y las apps", "", false, null,
                CU(Cv + @"Themes\Personalize", "AppsUseLightTheme", 0, 1),
                CU(Cv + @"Themes\Personalize", "SystemUsesLightTheme", 0, 1));

            return l;
        }
    }
}
