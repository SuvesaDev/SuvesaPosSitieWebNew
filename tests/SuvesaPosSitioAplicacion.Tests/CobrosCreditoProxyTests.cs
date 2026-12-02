using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SuvesaPosSitioAplicacion.ApiConexion.ProxyClass;
using SuvesaPosSitioAplicacion.Class;
using SuvesaPosSitioAplicacion.Security;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>Facturas de crédito con saldo (Abono Cobrar): llega la sucursal del cliente de cada factura, que el API ya devolvía.</summary>
public sealed class CobrosCreditoProxyTests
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

    [Fact]
    public async Task Facturas_LeeLaSucursalDelClienteDeCadaFactura_YLasQueNoTienenQuedanEnNulo()
    {
        var handler = new Captura("""
            {"status":0,"responses":[
              {"idVenta":1,"numFactura":1308,"fecha":"2026-09-19T00:00:00","montoOriginal":496593.36,"saldoActual":496593.36,"idClienteSucursal":5,"sucursalCliente":"Belen — Granero Belen"},
              {"idVenta":2,"numFactura":1356,"fecha":"2026-10-07T00:00:00","montoOriginal":28341.53,"saldoActual":28341.53,"idClienteSucursal":null,"sucursalCliente":null}
            ]}
            """);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://seepos.test/") };
        var proxy = new CobrosCredito(new Fabrica(http), new SesionFalsa(), NullLogger<CobrosCredito>.Instance);

        var r = await proxy.Facturas(30);

        Assert.Equal("/api/cobros-credito/clientes/30/facturas", handler.Ruta);
        var facturas = r.Responses!.ToList();
        Assert.Equal(5, facturas[0].IdClienteSucursal);
        Assert.Equal("Belen — Granero Belen", facturas[0].SucursalCliente);
        Assert.Null(facturas[1].IdClienteSucursal);
        Assert.Null(facturas[1].SucursalCliente);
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
