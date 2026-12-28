using Havit.Blazor.Components.Web;
using Havit.Blazor.Components.Web.Bootstrap;
using Microsoft.AspNetCore.Authentication;
using MudBlazor.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using SuvesaPosSitioAplicacion.ApiConexion;
using SuvesaPosSitioAplicacion.ApiConexion.Generated;
using SuvesaPosSitioAplicacion.ApiConexion.ProxyClass;
using SuvesaPosSitioAplicacion.ApiConexion.ProxyInterface;
using SuvesaPosSitioAplicacion.Class;
using SuvesaPosSitioAplicacion.DTOs.Generated;
using SuvesaPosSitioAplicacion.DTOs.Reportes;
using SuvesaPosSitioAplicacion.Helpers;
using SuvesaPosSitioAplicacion.Security;
using SuvesaPosSitioAplicacion.Services;
using SuvesaPosSitioAplicacion.Views.Shared;
using CatalogoReportes = SuvesaPosSitioAplicacion.Views.Reportes.CatalogoReportes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Componentes de interfaz sobre Bootstrap 5.
builder.Services.AddHxServices();
builder.Services.AddHxMessenger();
builder.Services.AddHxMessageBoxHost();

// MudBlazor: solo por MudDataGrid en consultas pesadas. Registra sus servicios
// (popover, resize, keyinterceptor); el CSS/JS y los proveedores van aparte, y
// solo se activan en las pantallas que montan <MudIsla>.
builder.Services.AddMudServices();

// ---------------------------------------------------------------------------
// Sesion y autorizacion
// ---------------------------------------------------------------------------

// Respalda el almacen de tickets. En una sola instancia basta con memoria;
// para varias, cambiar por Redis o SQL sin tocar AlmacenTickets.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<RegistroSesiones>();
builder.Services.AddSingleton<AlmacenTickets>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/cuenta/ingresar";
        opciones.LogoutPath = "/cuenta/salir";
        opciones.AccessDeniedPath = "/cuenta/sin-permiso";
        opciones.ExpireTimeSpan = TimeSpan.FromHours(12);
        opciones.SlidingExpiration = true;

        opciones.Cookie.Name = "seepos.sesion";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SameSite = SameSiteMode.Lax;
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

// El ticket completo (token del API y ~82 permisos) se guarda en servidor.
// La cookie del navegador solo lleva la llave.
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<AlmacenTickets>((opciones, almacen) => opciones.SessionStore = almacen);

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization(opciones =>
{
    // Todo exige sesion salvo lo que se marque con [AllowAnonymous].
    opciones.FallbackPolicy = opciones.DefaultPolicy;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IContextoSesion, ContextoSesion>();
builder.Services.AddScoped<ApiAuthHeaderHandler>();
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
builder.Services.AddScoped<IRelojEquipo, RelojEquipo>();

// Espacio de trabajo por pestanas. Scope de circuito, persistido en el navegador.
// Sistema de diseno: dialogos y errores del API, cada uno en un solo sitio.
builder.Services.AddScoped<IServicioDialogos, ServicioDialogos>();
builder.Services.AddScoped<IManejadorRespuestas, ManejadorRespuestas>();

// Comprueba si la SPA React esta viva, para no mostrar un iframe en blanco.
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ISondaLegado, SondaLegado>();

// PDF. QuestPDF exige aceptar su licencia al arrancar; la comunitaria es gratuita
// solo por debajo de cierto umbral de facturacion. VERIFICAR antes de produccion.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
builder.Services.AddSingleton<IGeneradorPdf, GeneradorPdfQuestPdf>();
builder.Services.AddScoped<MembreteReporte>();
builder.Services.AddSingleton<IGeneradorReporteOperacion, GeneradorReporteOperacion>();

builder.Services.AddScoped<IAlmacenEspacioTrabajo, AlmacenEspacioTrabajoNavegador>();
builder.Services.AddScoped<IEstadoEspacioTrabajo, EstadoEspacioTrabajo>();
builder.Services.AddScoped<IEstadoReportes, EstadoReportes>();
builder.Services.AddScoped<IPreferenciasReportes, PreferenciasReportes>();

// ---------------------------------------------------------------------------
// ApiConexion: un HttpClient tipado por cada cliente generado desde el OpenAPI.
// Todos comparten la URL base y el handler que inyecta el token.
// ---------------------------------------------------------------------------
var urlApi = builder.Configuration["SeePos:ApiBaseUrl"]
             ?? throw new InvalidOperationException(
                 "Falta SeePos:ApiBaseUrl. Configurelo en appsettings.Development.json o por variable de entorno.");

void ClienteApi<TInterfaz, TImplementacion>()
    where TInterfaz : class
    where TImplementacion : class, TInterfaz
{
    builder.Services.AddHttpClient<TInterfaz, TImplementacion>(c => c.BaseAddress = new Uri(urlApi))
        .AddHttpMessageHandler<ApiAuthHeaderHandler>();
}

// Excepcion puntual para endpoints cuyo contrato OpenAPI tiene un tipo incorrecto.
// Conserva la misma URL base y el mismo handler que los clientes tipados.
builder.Services.AddHttpClient("SeePosApi", c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();

ClienteApi<IUsuarioApiCliente, UsuarioApiCliente>();

// Cliente hecho a mano para /seguridad/* (contratos NSwag no regenerables en local).
builder.Services.AddHttpClient<ISeguridadApiCliente, SeguridadApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();

// Cliente hecho a mano para aprobaciones, tipos de cambio y revaluación de Contabilidad (Ola 2).
builder.Services.AddHttpClient<IAprobacionesApiCliente, AprobacionesApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();

// Cliente hecho a mano para el CRUD de /ConfiguracionBonificacion/* (§3.1, contratos NSwag no regenerables en local).
builder.Services.AddHttpClient<IBonificacionApiCliente, BonificacionApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
// Cliente a mano para lotes / movimientos / toma física (MEJORA_LOTES_API.md).
builder.Services.AddHttpClient<ILotesApiCliente, LotesApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
builder.Services.AddHttpClient<IProduccionApiCliente, ProduccionApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
builder.Services.AddHttpClient<ICostoLoteApiCliente, CostoLoteApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
builder.Services.AddHttpClient<IMargenProduccionApiCliente, MargenProduccionApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
builder.Services.AddHttpClient<IConsignacionInvApiCliente, ConsignacionInvApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
builder.Services.AddHttpClient<IAlistamientoApiCliente, AlistamientoApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
builder.Services.AddHttpClient<IReciboApiCliente, ReciboApiCliente>(c => c.BaseAddress = new Uri(urlApi))
    .AddHttpMessageHandler<ApiAuthHeaderHandler>();
// ReportesOperacion recibe IHttpClientFactory y toma el cliente nombrado SeePosApi
// ya configurado arriba. No es un cliente HTTP tipado (que exige HttpClient directo).
builder.Services.AddScoped<IReportesOperacion, ReportesOperacion>();
builder.Services.AddScoped<SuvesaPosSitioAplicacion.ApiConexion.ProxyInterface.IIvaReportes, SuvesaPosSitioAplicacion.ApiConexion.ProxyClass.IvaReportes>();
builder.Services.AddScoped<IAuditoria, Auditoria>();
ClienteApi<ICentrosApiCliente, CentrosApiCliente>();
ClienteApi<IBancosApiCliente, BancosApiCliente>();
ClienteApi<IInventarioApiCliente, InventarioApiCliente>();
ClienteApi<ISubFamiliasApiCliente, SubFamiliasApiCliente>();
ClienteApi<IBodegaApiCliente, BodegaApiCliente>();
ClienteApi<IArticulosImagenesApiCliente, ArticulosImagenesApiCliente>();
ClienteApi<IArticulosRelacionadosApiCliente, ArticulosRelacionadosApiCliente>();
ClienteApi<ICartaExoneracionApiCliente, CartaExoneracionApiCliente>();
ClienteApi<IOrdenCompraApiCliente, OrdenCompraApiCliente>();
ClienteApi<ICotizacionApiCliente, CotizacionApiCliente>();
ClienteApi<IAbonoPagarApiCliente, AbonoPagarApiCliente>();
ClienteApi<IClienteApiCliente, ClienteApiCliente>();
ClienteApi<IGeografiaApiCliente, GeografiaApiCliente>();
ClienteApi<IProveedorApiCliente, ProveedorApiCliente>();
ClienteApi<IAbonoCobrarApiCliente, AbonoCobrarApiCliente>();
ClienteApi<IReportesApiCliente, ReportesApiCliente>();
ClienteApi<IVentaApiCliente, VentaApiCliente>();
ClienteApi<ITipoFacturaApiCliente, TipoFacturaApiCliente>();
ClienteApi<IComprasApiCliente, ComprasApiCliente>();
ClienteApi<IMonedaApiCliente, MonedaApiCliente>();
ClienteApi<IQvetApiCliente, QvetApiCliente>();
ClienteApi<ICajaApiCliente, CajaApiCliente>();
ClienteApi<IArqueoApiCliente, ArqueoApiCliente>();
ClienteApi<ICierreCajaApiCliente, CierreCajaApiCliente>();
ClienteApi<IFamiliasApiCliente, FamiliasApiCliente>();
ClienteApi<ICategoriasApiCliente, CategoriasApiCliente>();
ClienteApi<IPresentacionApiCliente, PresentacionApiCliente>();
ClienteApi<IHaciendaApiCliente, HaciendaApiCliente>();
ClienteApi<IStockLoteApiCliente, StockLoteApiCliente>();
ClienteApi<IStocksApiCliente, StocksApiCliente>();
ClienteApi<IIdentificacionApiCliente, IdentificacionApiCliente>();
ClienteApi<IConfiguracionCostaPetsApiCliente, ConfiguracionCostaPetsApiCliente>();
ClienteApi<IDevolucionVentasApiCliente, DevolucionVentasApiCliente>();
ClienteApi<IDevolucionCompraApiCliente, DevolucionCompraApiCliente>();
ClienteApi<ICobrosApiCliente, CobrosApiCliente>();
ClienteApi<IFormasPagosApiCliente, FormasPagosApiCliente>();
ClienteApi<IConfiguracionBonificacionApiCliente, ConfiguracionBonificacionApiCliente>();
ClienteApi<IClienteBonificacionApiCliente, ClienteBonificacionApiCliente>();
ClienteApi<IArticuloBonificacionApiCliente, ArticuloBonificacionApiCliente>();
ClienteApi<IAgenteventaApiCliente, AgenteventaApiCliente>();
ClienteApi<IContabilidadApiCliente, ContabilidadApiCliente>();

// ---------------------------------------------------------------------------
// Convivencia: YARP sirve la SPA React bajo el mismo origen mientras queden
// pantallas sin migrar. Se retira entero al cerrar la Ola 6.
// ---------------------------------------------------------------------------
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// ProxyClass: lo unico que ven las Views.
builder.Services.AddScoped<ISeguridad, Seguridad>();
builder.Services.AddScoped<IBancos, Bancos>();
builder.Services.AddScoped<IInventarioConsulta, InventarioConsulta>();
builder.Services.AddScoped<ICatalogosInventario, CatalogosInventario>();
builder.Services.AddScoped<IImagenesArticulo, ImagenesArticulo>();
builder.Services.AddScoped<IArticulosRelacionados, ArticulosRelacionados>();
builder.Services.AddScoped<ICartasExoneracion, CartasExoneracion>();
builder.Services.AddScoped<IOrdenesCompraConsulta, OrdenesCompraConsulta>();
builder.Services.AddScoped<ICotizaciones, Cotizaciones>();
builder.Services.AddScoped<ICuentasPorPagar, CuentasPorPagar>();
builder.Services.AddScoped<IClientesConsulta, ClientesConsulta>();
builder.Services.AddScoped<IGeografia, Geografia>();
builder.Services.AddScoped<IProveedoresConsulta, ProveedoresConsulta>();
builder.Services.AddScoped<ICuentasPorCobrar, CuentasPorCobrar>();
builder.Services.AddScoped<IContabilidad, Contabilidad>();
builder.Services.AddScoped<IContextoContabilidad, ContextoContabilidad>();
builder.Services.AddScoped<IFacturacion, Facturacion>();
builder.Services.AddScoped<IRutasComerciales, RutasComerciales>();
builder.Services.AddScoped<ITarifasPrecio, TarifasPrecio>();
builder.Services.AddScoped<IParametrosComerciales, ParametrosComerciales>();
builder.Services.AddScoped<ICalendarioHabil, CalendarioHabil>();
builder.Services.AddScoped<ICatalogosComerciales, CatalogosComerciales>();
builder.Services.AddScoped<IClasificacionComercial, ClasificacionComercial>();
builder.Services.AddScoped<ICoberturasRuta, CoberturasRuta>();
builder.Services.AddScoped<IMetasVenta, MetasVenta>();
builder.Services.AddScoped<IPanelMetas, PanelMetas>();
builder.Services.AddScoped<IFaltantes, Faltantes>();
builder.Services.AddScoped<IVentaCruzada, VentaCruzada>();
builder.Services.AddScoped<IAlertasComerciales, AlertasComerciales>();
builder.Services.AddScoped<IComisiones, Comisiones>();
builder.Services.AddScoped<ICompras, Compras>();
builder.Services.AddScoped<IBandejaDocumentos, BandejaDocumentos>();
builder.Services.AddScoped<IAlbaranes, Albaranes>();
builder.Services.AddScoped<IDepositosConsulta, DepositosConsulta>();
builder.Services.AddScoped<IInstrumentosConfirmacion, InstrumentosConfirmacion>();
builder.Services.AddScoped<IFamilias, Familias>();
builder.Services.AddScoped<ICategorias, Categorias>();
builder.Services.AddScoped<IPresentaciones, Presentaciones>();
builder.Services.AddScoped<IUsuarios, Usuarios>();
builder.Services.AddScoped<IRolesPermisos, RolesPermisos>();
builder.Services.AddScoped<IPerfiles, Perfiles>();
builder.Services.AddScoped<IAprobaciones, Aprobaciones>();
builder.Services.AddScoped<ISucursales, Sucursales>();
builder.Services.AddScoped<IEmpresas, Empresas>();
builder.Services.AddScoped<IConfiguracion, Configuracion>();
builder.Services.AddScoped<IDevolucionesVenta, DevolucionesVentaServicio>();
builder.Services.AddScoped<IDevolucionesCompra, DevolucionesCompra>();
builder.Services.AddScoped<IOrdenesCompra, OrdenesCompra>();
builder.Services.AddScoped<IOrdenesCompraFlujo, OrdenesCompraFlujo>();
builder.Services.AddScoped<IImportaciones, Importaciones>();
builder.Services.AddScoped<ITramitesCobro, TramitesCobro>();
builder.Services.AddScoped<IEntregasCuenta, EntregasCuenta>();
builder.Services.AddScoped<ICobros, Cobros>();
builder.Services.AddScoped<ICajaOperaciones, CajaOperaciones>();
builder.Services.AddScoped<ITiposFactura, TiposFacturaFiscal>();
builder.Services.AddScoped<ITiposIdentificacionFiscales, TiposIdentificacionFiscales>();
builder.Services.AddScoped<IImpuestosFiscales, ImpuestosFiscales>();
builder.Services.AddScoped<ITiposCobroFiscales, TiposCobroFiscales>();
builder.Services.AddScoped<IFormasPagoFiscales, FormasPagoFiscales>();
builder.Services.AddScoped<ITiposExoneracionFiscales, TiposExoneracionFiscales>();
builder.Services.AddScoped<IMonedasFiscales, MonedasFiscales>();
builder.Services.AddScoped<IDenominacionesMonedaFiscales, DenominacionesMonedaFiscales>();
builder.Services.AddScoped<IConfiguracionPlazosFiscales, ConfiguracionPlazosFiscales>();
builder.Services.AddScoped<IEmisoresFiscales, EmisoresFiscales>();
builder.Services.AddScoped<ISeriesFacturacionFiscales, SeriesFacturacionFiscales>();
builder.Services.AddScoped<IComandosFacturacion, ComandosFacturacion>();
builder.Services.AddScoped<IBandejaFiscal, BandejaFiscal>();
builder.Services.AddScoped<IGeografiaFiscal, GeografiaFiscal>();
builder.Services.AddScoped<ICatalogoBonificacion, CatalogoBonificacion>();
builder.Services.AddScoped<IClienteBonificacion, ClienteBonificacion>();
builder.Services.AddScoped<IArticuloBonificacion, ArticuloBonificacion>();

// Motor de correo de comprobantes (MOTOR_CORREO_COMPROBANTES_WEB.md).
builder.Services.AddScoped<IConfiguracionCorreo, ConfiguracionCorreo>();
builder.Services.AddScoped<IEnviosCorreo, EnviosCorreo>();
builder.Services.AddScoped<IAlertasAdministrador, AlertasAdministrador>();
builder.Services.AddScoped<ICertificadosRegistro, CertificadosRegistro>();
builder.Services.AddScoped<ICobranza, Cobranza>();
builder.Services.AddScoped<INotasCreditoExternas, NotasCreditoExternas>();
builder.Services.AddScoped<IAuditoriaCabys, AuditoriaCabys>();
builder.Services.AddScoped<IDesbloqueoCredito, DesbloqueoCredito>();
builder.Services.AddScoped<IClienteUnificacion, ClienteUnificacion>();
builder.Services.AddScoped<IAvisadorAlertas, AvisadorAlertas>();
builder.Services.AddScoped<ITipoCambio, TipoCambio>();

// Indicador de carga global: cada llamada al API marca "ocupado" el circuito y el
// layout muestra una barra de progreso arriba (así un botón lento no "parece muerto").
builder.Services.AddScoped<IEstadoOcupado, EstadoOcupado>();
builder.Services.AddSingleton<AccesorServiciosCircuito>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler, CircuitoServiciosHandler>();
builder.Services.AddTransient<OcupadoHandler>();
builder.Services.AddTransient<FechaEquipoHandler>();
builder.Services.ConfigureHttpClientDefaults(b =>
{
    b.AddHttpMessageHandler<FechaEquipoHandler>();
    b.AddHttpMessageHandler<OcupadoHandler>();
});

// Motor de plantillas de impresión (MOTOR_PLANTILLAS_IMPRESION_WEB.md).
builder.Services.AddScoped<IPlantillasImpresion, PlantillasImpresion>();
builder.Services.AddScoped<IImpresionDocumentos, ImpresionDocumentos>();

// Abono Cobrar — preventas pendientes + emisión síncrona (ABONO_COBRAR_PREVENTAS_WEB.md).
builder.Services.AddScoped<IAbonoCobrarPreventas, AbonoCobrarPreventas>();

// SANEAMIENTO Fase 8 — cobro de facturas de crédito (mayor de CxC).
builder.Services.AddScoped<ICobrosCredito, CobrosCredito>();

// SANEAMIENTO Fase 8.1 — catálogo de series operativas (no fiscales).
builder.Services.AddScoped<ISeriesOperativas, SeriesOperativas>();

// SANEAMIENTO Fase 8.4 — conciliación de caja desde el mayor de movimientos.
builder.Services.AddScoped<IConciliacionCaja, ConciliacionCaja>();

// SANEAMIENTO Fase 8.2/8.3 — consultas de "Cobrar" y perfiles de emisión.
builder.Services.AddScoped<IConsultaCobros, ConsultaCobros>();
builder.Services.AddScoped<IPerfilesEmision, PerfilesEmision>();
builder.Services.AddScoped<IVentaOrquestada, VentaOrquestada>();
builder.Services.AddScoped<IFormasPagoConfig, FormasPagoConfig>();
builder.Services.AddScoped<INotaCreditoCxC, NotaCreditoCxC>();

var app = builder.Build();

// Cultura del sitio: es-CR en toda petición. Sin esto, componentes de terceros que
// dependen de CultureInfo.CurrentUICulture (p. ej. los textos "Cancel"/"Yes"/"No" de
// HxMessageBox) caían al inglés por defecto del framework. El satélite es/ propio
// (ver SuvesaPosSitioAplicacion.csproj) recién surte efecto con esta cultura activa.
var culturaSitio = new System.Globalization.CultureInfo("es-CR");
app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(culturaSitio),
    SupportedCultures = new[] { culturaSitio },
    SupportedUICultures = new[] { culturaSitio },
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// AllowAnonymous es obligatorio: la FallbackPolicy de autorizacion se aplica a
// TODOS los endpoints, estaticos incluidos. Sin esto, el CSS y el JS se redirigen
// al login con 302 y el navegador intenta ejecutar el HTML del login como script.
app.MapStaticAssets().AllowAnonymous();
// El proxy va antes que los componentes para que /legado y /assets no caigan
// en la ruta comodin de Blazor.
app.MapReverseProxy();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Cierre de sesion. Endpoint y no pagina: no tiene nada que mostrar.
app.MapPost("/cuenta/salir", async (HttpContext ctx, IServicioAutenticacion auth) =>
{
    await auth.SalirAsync(ctx);
    return Results.Redirect("/cuenta/ingresar");
}).AllowAnonymous();

app.MapGet("/cuenta/salir", async (HttpContext ctx, IServicioAutenticacion auth) =>
{
    await auth.SalirAsync(ctx);
    return Results.Redirect("/cuenta/ingresar");
}).AllowAnonymous();

app.MapGet("/favicon.ico", () => Results.Redirect("/favicon.png")).AllowAnonymous();

// Miniatura del logo del emisor. El navegador nunca recibe el token del API:
// esta ruta BFF transmite el binario ya autorizado desde el servidor.
app.MapGet("/emisores/{idEmisor:int}/logo", async (int idEmisor, IEmisoresFiscales api) =>
{
    var r = await api.DescargarLogo(idEmisor);
    if (!r.EsCorrecta || r.Responses is not { Contenido.Length: > 0 } logo)
        return Results.NotFound();

    return Results.File(logo.Contenido, logo.MimeType, enableRangeProcessing: false);
});

// Imagen de un artículo para el catálogo visual. Igual patrón BFF: el sitio pide
// los bytes al API con el token (server-side) y los reenvía; el navegador solo ve
// una URL de misma-origen. Evita mandar cientos de imágenes base64 por el circuito.
//
// El sitio arma esta URL con ?v={rowversion de la imagen} (ver Facturacion.razor,
// UrlImagenCatalogo) — como la versión cambia solo cuando la imagen cambia, la URL
// completa identifica un contenido exacto e inmutable. Por eso esta ruta puede decirle
// al navegador que la cachee "para siempre" (antes no reenviaba ningún header de caché,
// así que el navegador volvía a descargar las ~40 imágenes del catálogo cada vez que se
// abría el modal, aunque el API sí intentaba habilitar 24h de caché — nunca llegaba).
app.MapGet("/catalogo/imagen/{idInventario:long}", async (
    long idInventario,
    HttpContext contexto,
    IHttpClientFactory factory,
    IContextoSesion sesion) =>
{
    // Esta ruta se invoca desde un <img>, no desde un proxy Razor. Por ello debe
    // cargar la sesión y poner el token en el contexto de la llamada antes de
    // crear el HttpClient; de otro modo el API responde 401 y el navegador solo
    // muestra una tarjeta vacía.
    await sesion.CargarAsync();
    ContextoLlamada.Token = sesion.Token;
    try
    {
        var http = factory.CreateClient("SeePosApi");
        var resp = await http.GetAsync($"ArticulosImagenes/imagen/{idInventario}");
        if (!resp.IsSuccessStatusCode) return Results.NotFound();
        var bytes = await resp.Content.ReadAsByteArrayAsync();
        if (bytes.Length == 0) return Results.NotFound();
        var mime = resp.Content.Headers.ContentType?.ToString() ?? "image/*";
        contexto.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return Results.File(bytes, mime, enableRangeProcessing: false);
    }
    finally
    {
        ContextoLlamada.Token = null;
    }
});

// PDF de representación gráfica de un documento (MOTOR_PLANTILLAS_IMPRESION_WEB.md §4).
// El render vive en el API; este endpoint solo reenvía con el token y hace stream.
app.MapGet("/documentos/{tipo}/{id:long}/pdf", async (
    string tipo, long id, IImpresionDocumentos api, string? formato, bool copia = false, bool descargar = false) =>
{
    var r = await api.Pdf(tipo, id, formato, copia);
    if (!r.EsCorrecta || r.Responses is not { Length: > 0 } bytes)
    {
        var detalle = r.Excepcion ?? "No se pudo generar el documento.";
        // El navegador abre esta ruta en una pestaña: un ProblemDetails JSON no se
        // entiende. Se deja el motivo en texto plano.
        return Results.Text(detalle, "text/plain; charset=utf-8", statusCode: 400);
    }

    var nombre = $"{tipo}-{id}.pdf";
    // Sin nombre de descarga el navegador puede abrir el PDF en línea; la acción
    // explícita de descarga conserva el nombre sugerido sin transportar el JWT.
    return Results.File(bytes, "application/pdf", descargar ? nombre : null, enableRangeProcessing: false);
});

// Exportaciones del módulo nuevo de reportes. Se vuelve a consultar con los mismos
// filtros de la pantalla para que el archivo no dependa del estado del circuito de
// Blazor. La hora llega desde el equipo del usuario, nunca desde el servidor.
app.MapGet("/reportes/operacion/{tipo}/{formato}", async (
    string tipo,
    string formato,
    DateTime? desde,
    DateTime? hasta,
    string? texto,
    int? idSucursal,
    int? idEmpresa,
    long? idCliente,
    int? idProveedor,
    long? idArticulo,
    int? idBodega,
    string? numeroLote,
    string? idAgente,
    int? idFamilia,
    string? tipoVenta,
    bool? incluirAnuladas,
    int? idCanal,
    int? idRuta,
    string? idEjecutor,
    string? rolOrigen,
    int? codMarca,
    int? idEspecie,
    DateTime? fechaReferencia,
    DateTime? generado,
    IContextoSesion sesion,
    IReportesOperacion api,
    IGeneradorReporteOperacion exportador) =>
{
    if (formato is not ("pdf" or "excel")) return Results.NotFound();
    // El mismo catálogo que dibuja la pantalla define los tipos exportables; así no
    // puede volver a desfasarse una lista manual. Comisiones tiene su exportador propio.
    var definicion = CatalogoReportes.Buscar(tipo);
    if (definicion is null || tipo == "comisiones")
        return Results.NotFound();
    if (!generado.HasValue) return Results.BadRequest("Falta la fecha y hora del equipo para generar el archivo.");

    await sesion.CargarAsync();
    var accion = formato == "pdf" ? AccionPantalla.Imprimir : AccionPantalla.Exportar;
    if (!sesion.Puede(definicion.Codigo, AccionPantalla.Ver)
        || !sesion.Puede(definicion.Codigo, accion)) return Results.Forbid();
    ContextoLlamada.Token = sesion.Token;
    try
    {
        var resultado = await api.Consultar(tipo, new FiltroReporteOperacionWebDTO
        {
            Desde = desde,
            Hasta = hasta,
            FechaReferencia = fechaReferencia ?? generado.Value,
            IdSucursal = idSucursal,
            IdEmpresa = idEmpresa,
            IdCliente = idCliente,
            IdProveedor = idProveedor,
            IdArticulo = idArticulo,
            IdBodega = idBodega,
            NumeroLote = numeroLote,
            IdAgente = idAgente,
            IdFamilia = idFamilia,
            TipoVenta = tipoVenta,
            IncluirAnuladas = incluirAnuladas ?? false,
            IdCanal = idCanal,
            IdRuta = idRuta,
            IdEjecutor = idEjecutor,
            RolOrigen = rolOrigen,
            CodMarca = codMarca,
            IdEspecie = idEspecie,
            TamanoPagina = 2000,
            Texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim()
        });
        if (!resultado.EsCorrecta || resultado.Responses is null)
            return Results.Problem(resultado.Excepcion ?? "No se pudo consultar el reporte.");

        var nombre = $"reporte-{tipo}-{generado.Value:yyyyMMdd-HHmm}";
        if (formato == "pdf")
            return Results.File(exportador.Pdf(tipo, resultado.Responses, generado.Value), "application/pdf", $"{nombre}.pdf");

        return Results.File(exportador.Excel(tipo, resultado.Responses, generado.Value),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{nombre}.xlsx");
    }
    finally
    {
        ContextoLlamada.Token = null;
    }
});

app.MapGet("/reportes/cuentas-por-pagar", async (
    ICuentasPorPagar api,
    IGeneradorPdf pdf,
    MembreteReporte membrete) =>
{
    var r = await api.ObtenerDeudas();

    if (!r.EsCorrecta)
    {
        return Results.Problem(r.Excepcion ?? "No se pudieron consultar las deudas.");
    }

    var filas = new List<IReadOnlyList<string>>();
    decimal total = 0;

    foreach (var proveedor in r.Responses ?? (ICollection<BuscarProveedorPendientesDTO>)Array.Empty<BuscarProveedorPendientesDTO>())
    {
        foreach (var f in proveedor.Facturas ?? (ICollection<FacturasPendientesPagoDTO>)Array.Empty<FacturasPendientesPagoDTO>())
        {
            var saldo = Formato.AImporte(f.SaldoActual ?? 0);
            total += saldo;

            filas.Add(new[]
            {
                proveedor.Nombre ?? "",
                f.NumeroFactura ?? "",
                f.Fecha.ToString("dd/MM/yyyy"),
                Formato.Importe(f.MontoFactura),
                Formato.Importe(saldo)
            });
        }
    }

    var empresa = await membrete.ResolverAsync();

    var bytes = pdf.Tabla(new ReporteTabular(
        Titulo: "Cuentas por pagar",
        Subtitulo: "Facturas pendientes por proveedor",
        Encabezados: new[] { "Proveedor", "Factura", "Fecha", "Monto", "Saldo" },
        Filas: filas,
        Totales: new[] { "", "", "", "Total", Formato.Importe(total) })
    {
        ColumnasNumericas = new HashSet<int> { 3, 4 },
        Empresa = empresa
    });

    return Results.File(bytes, "application/pdf", "cuentas-por-pagar.pdf");
});

// W6 — estado de cuenta del cliente en PDF, mismo corte que la pantalla.
app.MapGet("/reportes/estado-cuenta", async (
    [Microsoft.AspNetCore.Mvc.FromQuery] long idCliente,
    [Microsoft.AspNetCore.Mvc.FromQuery] DateTime? corte,
    [Microsoft.AspNetCore.Mvc.FromQuery] long? idClienteSucursal,
    SuvesaPosSitioAplicacion.ApiConexion.ProxyInterface.IComandosFacturacion api,
    IGeneradorPdf pdf,
    MembreteReporte membrete,
    HttpContext http) =>
{
    var generadoPor = http.User?.FindFirst(ClaimsSeePos.NombreUsuario)?.Value
        ?? http.User?.Identity?.Name;
    if (idCliente <= 0) return Results.BadRequest("Indique el cliente.");
    var r = await api.EstadoCuenta(idCliente, corte);
    if (!r.EsCorrecta || r.Responses is null)
        return Results.Problem(r.Excepcion ?? "No se pudo consultar el estado de cuenta.");

    var e = r.Responses;
    // Filtro opcional por sucursal del cliente: el detalle se limita a esa sucursal.
    var detalleFiltrado = idClienteSucursal is > 0
        ? e.Detalle.Where(d => d.IdClienteSucursal == idClienteSucursal).ToList()
        : e.Detalle;
    var nombreSucursal = idClienteSucursal is > 0 ? detalleFiltrado.Select(d => d.SucursalCliente).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? $"#{idClienteSucursal}" : null;
    var bytes = pdf.EstadoCuenta(new EstadoCuentaPdf(
        NombreCliente: e.Nombre ?? $"Cliente {idCliente}",
        IdentificacionCliente: idCliente.ToString(),
        FechaCorte: e.FechaCorte,
        LimiteAprobado: (decimal)e.LimiteAprobado,
        SaldoAbierto: (decimal)e.SaldoTotal,
        CreditoAFavor: (decimal)e.CreditoAFavor,
        Disponible: (decimal)e.Disponible,
        PorVencer: (decimal)e.PorVencer,
        Vencido1a30: (decimal)e.Vencido1a30,
        Vencido31a60: (decimal)e.Vencido31a60,
        Vencido61a90: (decimal)e.Vencido61a90,
        Vencido91oMas: (decimal)e.Vencido91oMas,
        Detalle: detalleFiltrado.Select(d => new LineaEstadoCuentaPdf(
            Factura: d.NumFactura.ToString("0"),
            Consecutivo: d.ConsecutivoMh,
            Fecha: d.Fecha,
            Vence: d.Vence,
            Original: (decimal)d.MontoOriginal,
            NotasCredito: (decimal)d.NotasCreditoAplicadas,
            Pagado: (decimal)d.PagosAplicados,
            Saldo: (decimal)d.SaldoActual,
            EstadoMh: d.EstadoMh,
            DiasMora: Math.Max(0, (e.FechaCorte.Date - (d.Vence ?? d.Fecha).Date).Days),
            Sucursal: d.SucursalCliente)).ToList(),
        GeneradoPor: generadoPor)
    {
        SucursalFiltro = nombreSucursal,
        Empresa = await membrete.ResolverAsync(),
        EnTransito = (decimal)e.EnTransito,
        FacturasEnTransito = e.FacturasEnTransito.Select(t => new LineaEnTransitoPdf(t.NumFactura.ToString("0"), t.NumeroRecibo, t.FechaReciboUtc.ToLocalTime(), (decimal)t.MontoEnTransito)).ToList(),
    });

    return Results.File(bytes, "application/pdf", $"estado-cuenta-{idCliente}.pdf");
});

// W5 — descarga de evidencia de cierre/reapertura/cierre anual. Mismo patrón BFF que
// /catalogo/imagen: el endpoint de descarga del API (GET .../archivo) no tiene un
// contrato OpenAPI tipado (devuelve el archivo crudo), así que el cliente NSwag lo
// genera como Task sin cuerpo — se pide con un HttpClient a mano y se reenvía.
app.MapGet("/reportes/evidencia-cierre/{idEvidencia:long}", async (
    long idEvidencia,
    IHttpClientFactory factory,
    IContextoSesion sesion) =>
{
    await sesion.CargarAsync();
    ContextoLlamada.Token = sesion.Token;
    try
    {
        var http = factory.CreateClient("SeePosApi");
        var resp = await http.GetAsync($"api/contabilidad/evidencias-cierre/{idEvidencia}/archivo");
        if (!resp.IsSuccessStatusCode) return Results.NotFound();
        var bytes = await resp.Content.ReadAsByteArrayAsync();
        if (bytes.Length == 0) return Results.NotFound();
        var mime = resp.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        var nombre = resp.Content.Headers.ContentDisposition?.FileNameStar
            ?? resp.Content.Headers.ContentDisposition?.FileName
            ?? $"evidencia-{idEvidencia}";
        return Results.File(bytes, mime, nombre.Trim('"'));
    }
    finally
    {
        ContextoLlamada.Token = null;
    }
});

// F12 — descarga del soporte de un caso de la UAT; mismo patrón BFF que la evidencia de cierre.
app.MapGet("/reportes/evidencia-uat/{idEvidencia:long}", async (
    long idEvidencia,
    IHttpClientFactory factory,
    IContextoSesion sesion) =>
{
    await sesion.CargarAsync();
    ContextoLlamada.Token = sesion.Token;
    try
    {
        var http = factory.CreateClient("SeePosApi");
        var resp = await http.GetAsync($"api/contabilidad/puesta-en-marcha/uat/evidencias/{idEvidencia}/archivo");
        if (!resp.IsSuccessStatusCode) return Results.NotFound();
        var bytes = await resp.Content.ReadAsByteArrayAsync();
        if (bytes.Length == 0) return Results.NotFound();
        var mime = resp.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        var nombre = resp.Content.Headers.ContentDisposition?.FileNameStar
            ?? resp.Content.Headers.ContentDisposition?.FileName
            ?? $"soporte-{idEvidencia}";
        return Results.File(bytes, mime, nombre.Trim('"'));
    }
    finally
    {
        ContextoLlamada.Token = null;
    }
});

// IVA repercutido en Excel (resumen por tarifa + detalle), mismo período que la pantalla.
app.MapGet("/reportes/iva-repercutido.xlsx", async (
    [Microsoft.AspNetCore.Mvc.FromQuery] int idEmpresa,
    [Microsoft.AspNetCore.Mvc.FromQuery] DateTime desde,
    [Microsoft.AspNetCore.Mvc.FromQuery] DateTime hasta,
    SuvesaPosSitioAplicacion.ApiConexion.ProxyInterface.IIvaReportes api) =>
{
    if (idEmpresa <= 0) return Results.BadRequest("Indique el emisor.");
    var r = await api.Repercutido(idEmpresa, desde, hasta);
    if (!r.EsCorrecta || r.Responses is null)
        return Results.Problem(r.Excepcion ?? "No se pudo consultar el IVA repercutido.");
    // Hoja «Líneas»: si no se pueden traer los artículos, el Excel sale igual (resumen y detalle) sin esa hoja.
    var lineas = await api.LineasRepercutido(idEmpresa, desde, hasta);
    var bytes = SuvesaPosSitioAplicacion.Services.GeneradorIvaExcel.IvaRepercutido(r.Responses, DateTime.Now, lineas.EsCorrecta ? lineas.Responses : null);
    return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"iva-repercutido-{idEmpresa}-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.xlsx");
});

// IVA soportado en Excel (resumen por origen + detalle), mismo período que la pantalla.
app.MapGet("/reportes/iva-soportado.xlsx", async (
    [Microsoft.AspNetCore.Mvc.FromQuery] int idEmpresa,
    [Microsoft.AspNetCore.Mvc.FromQuery] DateTime desde,
    [Microsoft.AspNetCore.Mvc.FromQuery] DateTime hasta,
    SuvesaPosSitioAplicacion.ApiConexion.ProxyInterface.IIvaReportes api) =>
{
    if (idEmpresa <= 0) return Results.BadRequest("Indique el emisor.");
    var r = await api.Soportado(idEmpresa, desde, hasta);
    if (!r.EsCorrecta || r.Responses is null)
        return Results.Problem(r.Excepcion ?? "No se pudo consultar el IVA soportado.");
    var lineas = await api.LineasSoportado(idEmpresa, desde, hasta);
    var bytes = SuvesaPosSitioAplicacion.Services.GeneradorIvaExcel.IvaSoportado(r.Responses, DateTime.Now, lineas.EsCorrecta ? lineas.Responses : null);
    return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"iva-soportado-{idEmpresa}-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.xlsx");
});

// Prorrata del IVA en Excel (por mes + resumen y regularización).
app.MapGet("/reportes/prorrata.xlsx", async (
    [Microsoft.AspNetCore.Mvc.FromQuery] int idEmpresa,
    [Microsoft.AspNetCore.Mvc.FromQuery] int anio,
    [Microsoft.AspNetCore.Mvc.FromQuery] int hastaMes,
    SuvesaPosSitioAplicacion.ApiConexion.ProxyInterface.IIvaReportes api) =>
{
    if (idEmpresa <= 0) return Results.BadRequest("Indique el emisor.");
    var r = await api.Prorrata(idEmpresa, anio, hastaMes <= 0 ? 12 : hastaMes);
    if (!r.EsCorrecta || r.Responses is null)
        return Results.Problem(r.Excepcion ?? "No se pudo consultar la prorrata.");
    var bytes = SuvesaPosSitioAplicacion.Services.GeneradorIvaExcel.Prorrata(r.Responses, DateTime.Now);
    return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"prorrata-{idEmpresa}-{anio}-{r.Responses.HastaMes:00}.xlsx");
});

app.MapGet("/healthz", () => Results.Ok(new { estado = "ok", ola = 0 })).AllowAnonymous();

// Diagnostico de sesion, solo en desarrollo.
if (app.Environment.IsDevelopment())
{
    // SE QUEDA a proposito, contra lo que dije al empezar. Fue lo que dio el dato
    // decisivo en el fallo del token, y cuando alguien reporta un problema es mas
    // rapido que correr la suite. Solo en desarrollo, y **nunca devuelve el token**,
    // solo su largo.
    app.MapGet("/diagnostico/sesion", (HttpContext ctx) =>
    {
        var u = ctx.User;
        var token = u.FindFirst(ClaimsSeePos.Token)?.Value;

        return Results.Ok(new
        {
            autenticado = u.Identity?.IsAuthenticated ?? false,
            usuario = u.Identity?.Name,
            claims = u.Claims.Count(),
            hayToken = !string.IsNullOrWhiteSpace(token),
            largoToken = token?.Length ?? 0,
            permisos = u.FindAll(ClaimsSeePos.Permiso).Count(),
            idSucursal = u.FindFirst(ClaimsSeePos.IdSucursal)?.Value,
            esSuperAdmin = u.FindFirst(ClaimsSeePos.EsSuperAdministrador)?.Value,
            perfilCodigo = u.FindFirst(ClaimsSeePos.PerfilCodigo)?.Value
        });
    });
}

app.Run();
