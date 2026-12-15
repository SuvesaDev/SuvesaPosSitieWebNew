using System.Text.Json;
using SuvesaPosSitioAplicacion.DTOs.Caja;

namespace SuvesaPosSitioAplicacion.Tests;

public sealed class InstrumentoDatosBancoContratoTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public void ConfirmarUnDeposito_EnviaElNumeroYLaFechaDelBanco()
    {
        var json = JsonSerializer.Serialize(new CambioEstadoInstrumentoWebDTO { Estado = "Confirmado", NumeroDepositoBanco = "BAC-778899", FechaDepositoBanco = new DateTime(2026, 12, 10) }, Web);

        Assert.Contains("\"numeroDepositoBanco\":\"BAC-778899\"", json);
        Assert.Contains("\"fechaDepositoBanco\":\"2026-12-10", json);
    }

    [Fact]
    public void LaRespuestaDelApi_TraeElReciboYLasFacturasParaAbrirSusPdf()
    {
        const string respuesta = """{"id":5,"tipo":"Deposito","estado":"PendienteConfirmacion","monto":100,"referencia":"DEL-CLIENTE","idCobro":10,"numeroDepositoBanco":null,"aplicaciones":[{"idVenta":700,"monto":60,"numFactura":1468,"slugDocumento":"factura-electronica"},{"idVenta":701,"monto":40,"numFactura":1469,"slugDocumento":"tiquete-electronico"}]}""";

        var i = JsonSerializer.Deserialize<InstrumentoConfirmacionWebDTO>(respuesta, Web)!;

        Assert.Equal(10, i.IdCobro);
        Assert.Equal(2, i.Aplicaciones.Count);
        Assert.Equal("tiquete-electronico", i.Aplicaciones[1].SlugDocumento);
        Assert.Equal(1468, i.Aplicaciones[0].NumFactura);
    }
}
