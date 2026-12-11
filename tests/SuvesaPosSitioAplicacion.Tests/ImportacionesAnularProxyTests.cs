using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SuvesaPosSitioAplicacion.ApiConexion.ProxyClass;
using SuvesaPosSitioAplicacion.Class;
using SuvesaPosSitioAplicacion.DTOs.Compras;
using SuvesaPosSitioAplicacion.Security;

namespace SuvesaPosSitioAplicacion.Tests;

public sealed class ImportacionesAnularProxyTests
{
    [Fact]
    public async Task Anular_PublicaEnLaRutaDelApi_ConElMotivoEnElCuerpo()
    {
        var handler = new CapturaHandler("""{"status":0,"responses":{"idImportacion":7,"facturaExtranjera":"ERR-1","estado":8}}""");
        var proxy = Crear(handler);

        var respuesta = await proxy.Anular(7, new AnularImportacionWebDTO { Motivo = "Creada por error" });

        Assert.True(respuesta.EsCorrecta, respuesta.Excepcion);
        Assert.Equal(HttpMethod.Post, handler.Metodo);
        Assert.Equal("/api/importaciones/7/anular", handler.Ruta);
        Assert.Contains("\"motivo\":\"Creada por error\"", handler.Cuerpo, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(8, respuesta.Responses!.Estado);
    }

    [Fact]
    public async Task Anular_SiElApiRechaza_DevuelveElMensajeSinLanzarExcepcion()
    {
        var handler = new CapturaHandler("""{"status":1,"currentException":"Una importación cerrada ya registró inventario, costos y cuentas por pagar: no se puede anular."}""");
        var proxy = Crear(handler);

        var respuesta = await proxy.Anular(3, new AnularImportacionWebDTO { Motivo = "Ya no la quiero" });

        Assert.False(respuesta.EsCorrecta);
        Assert.Contains("no se puede anular", respuesta.Excepcion);
    }

    [Fact]
    public async Task ExtraerPdf_RecibeLosIndicadoresDeOcr()
    {
        var handler = new CapturaHandler("""{"status":0,"responses":{"textoExtraido":true,"leidoPorOcr":true,"ocrDisponible":true,"paginasProcesadas":1,"lineas":[{"numeroLinea":1,"codigoProveedor":"SF26","descripcionProveedor":"Test","cantidad":100,"precioUnitario":2.5,"total":250,"requiereRevision":true,"textoOriginal":"x"}]}}""");
        var respuesta = await Crear(handler).ExtraerPdf(new ExtraerLineasFacturaPdfWebDTO { NombreArchivo = "escaneada.pdf", Contenido = [1, 2, 3] });

        Assert.True(respuesta.EsCorrecta, respuesta.Excepcion);
        Assert.True(respuesta.Responses!.LeidoPorOcr);
        Assert.True(respuesta.Responses.OcrDisponible);
        Assert.Equal(100m, respuesta.Responses.Lineas.Single().Cantidad);
    }

    [Fact]
    public async Task ProponerDua_PublicaEnLaRutaDelExpediente_Y_LeeLaPropuesta()
    {
        var handler = new CapturaHandler("""{"status":0,"responses":{"extraccion":{"tipo":"DELIMP","textoExtraido":true,"numeroDeclaracion":"2026-136201","tipoCambio":444.44,"fleteMoneda":645.00,"seguroMoneda":65.14,"lineas":[]},"lineas":[{"numeroLineaDua":1,"descripcionDua":"A","idImportacionLinea":11,"asociacion":"valor y unidades","unidades":100,"tributoDuaUnitario":13.1292,"ivaAduanalUnitario":172.3864,"requiereRevision":false}],"avisos":["aviso"]}}""");
        var respuesta = await Crear(handler).ProponerDua(7, new ExtraerDeclaracionAduanalWebDTO { NombreArchivo = "delimp.pdf", Contenido = [1, 2, 3] });

        Assert.Equal(HttpMethod.Post, handler.Metodo);
        Assert.Equal("/api/importaciones/7/proponer-dua", handler.Ruta);
        Assert.True(respuesta.EsCorrecta, respuesta.Excepcion);
        Assert.Equal("DELIMP", respuesta.Responses!.Extraccion.Tipo);
        Assert.Equal(645.00m, respuesta.Responses.Extraccion.FleteMoneda);
        Assert.Equal(65.14m, respuesta.Responses.Extraccion.SeguroMoneda);
        var linea = Assert.Single(respuesta.Responses.Lineas);
        Assert.Equal(11L, linea.IdImportacionLinea);
        Assert.Equal(13.1292m, linea.TributoDuaUnitario);
        Assert.Equal("aviso", Assert.Single(respuesta.Responses.Avisos));
    }

    [Fact]
    public async Task ExtraerDua_PublicaEnLaRutaSinExpediente_Y_LeeNumeroYTipoDeCambio()
    {
        var handler = new CapturaHandler("""{"status":0,"responses":{"tipo":"COMPROBANTE","textoExtraido":true,"numeroDua":"005-2026-842572","tipoCambio":444.44,"fecha":"2026-12-04","avisos":[]}}""");
        var respuesta = await Crear(handler).ExtraerDua(new ExtraerDeclaracionAduanalWebDTO { NombreArchivo = "dua.pdf", Contenido = [1] });

        Assert.Equal("/api/importaciones/extraer-dua", handler.Ruta);
        Assert.Equal("005-2026-842572", respuesta.Responses!.NumeroDua);
        Assert.Equal(444.44m, respuesta.Responses.TipoCambio);
        Assert.Equal(new DateOnly(2026, 12, 4), respuesta.Responses.Fecha);
    }

    [Fact]
    public async Task ExtraerPdf_RecibeElMotivoPorElQueNoHayOcr()
    {
        var handler = new CapturaHandler("""{"status":0,"responses":{"textoExtraido":false,"ocrDisponible":false,"motivoOcrNoDisponible":"No se encontro Tesseract en 'C:/x/tesseract.exe'.","paginasProcesadas":1,"lineas":[]}}""");
        var respuesta = await Crear(handler).ExtraerPdf(new ExtraerLineasFacturaPdfWebDTO { NombreArchivo = "escaneada.pdf", Contenido = [1] });

        Assert.False(respuesta.Responses!.OcrDisponible);
        Assert.Contains("tesseract.exe", respuesta.Responses.MotivoOcrNoDisponible);
    }

    private static Importaciones Crear(CapturaHandler handler)
        => new(new FabricaHttp(new HttpClient(handler) { BaseAddress = new Uri("https://seepos.test/") }), new SesionPrueba(), NullLogger<Importaciones>.Instance);

    private sealed class CapturaHandler(string json) : HttpMessageHandler
    {
        public HttpMethod? Metodo { get; private set; }
        public string? Ruta { get; private set; }
        public string Cuerpo { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Metodo = request.Method;
            Ruta = request.RequestUri?.PathAndQuery;
            Cuerpo = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class FabricaHttp(HttpClient cliente) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) { Assert.Equal("SeePosApi", name); return cliente; }
    }

    private sealed class SesionPrueba : IContextoSesion
    {
        public bool Autenticado => true;
        public string? Token => "token-prueba";
        public string? Usuario => "pruebas";
        public bool EsSuperAdministrador => true;
        public bool EsAdministrador => true;
        public string? PerfilCodigo => "SUPER_ADMIN";
        public bool EsCostaPets => false;
        public bool EsAgente => false;
        public bool EsServicioAlCliente => false;
        public bool PermitirExistenciaNegativa => false;
        public bool HabilitaImportaciones => true;
        public int IdSucursal => 1;
        public string? NombreSucursal => "Central";
        public bool TieneSucursal => true;
        public IReadOnlyCollection<string> Menus => [];
        public IReadOnlyCollection<PermisoFuncion> Permisos => [];
        public bool PuedeVer(string funcionCodigo) => true;
        public bool EstaGobernada(string funcionCodigo) => true;
        public bool Puede(string funcionCodigo, AccionPantalla accion) => true;
        public Task CargarAsync() => Task.CompletedTask;
    }
}
