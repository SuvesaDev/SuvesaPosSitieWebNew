using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SuvesaPosSitioAplicacion.ApiConexion.ProxyClass;
using SuvesaPosSitioAplicacion.Class;
using SuvesaPosSitioAplicacion.Security;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>Recibos y operaciones fallidas: el texto de búsqueda viaja escapado y llegan fantasía y sucursal.</summary>
public sealed class ConsultaCobrosProxyTests
{
    private sealed class Captura(string json) : HttpMessageHandler
    {
        public string? Ruta { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Ruta = request.RequestUri?.PathAndQuery;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }

    private sealed class Fabrica(HttpClient cliente) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => cliente;
    }

    private static (ConsultaCobros Proxy, Captura Handler) Nuevo(string json)
    {
        var handler = new Captura(json);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://seepos.test/") };
        return (new ConsultaCobros(new Fabrica(http), new SesionFalsa(), NullLogger<ConsultaCobros>.Instance), handler);
    }

    [Fact]
    public async Task Recibos_EnviaElTextoEscapadoYLeeFantasiaYSucursal()
    {
        var (proxy, handler) = Nuevo("""{"status":0,"responses":[{"id":1,"numeroFormateado":"R-55","nombreCliente":"ZOOCOLANDIA LTDA","nombreFantasia":"Zoocolandia","sucursalCliente":"Heredia, Cartago"}]}""");

        var r = await proxy.Recibos(texto: " Peña & Hijos ");

        Assert.Contains("texto=Pe%C3%B1a%20%26%20Hijos", handler.Ruta);
        var fila = Assert.Single(r.Responses!);
        Assert.Equal("Zoocolandia", fila.NombreFantasia);
        Assert.Equal("Heredia, Cartago", fila.SucursalCliente);
    }

    [Fact]
    public async Task Fallidas_SinTextoNoEnviaElParametro_ConTextoSi()
    {
        var (proxy, handler) = Nuevo("""{"status":0,"responses":[]}""");

        await proxy.OperacionesFallidas(200);
        Assert.Equal("/api/cobros/operaciones-fallidas?limite=200", handler.Ruta);

        await proxy.OperacionesFallidas(200, "1425");
        Assert.Equal("/api/cobros/operaciones-fallidas?limite=200&texto=1425", handler.Ruta);
    }

    private sealed class SesionFalsa : IContextoSesion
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
        public bool HabilitaImportaciones => false;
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
