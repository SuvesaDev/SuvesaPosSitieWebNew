using System.Text.Json;
using SuvesaPosSitioAplicacion.DTOs.Produccion;
using SuvesaPosSitioAplicacion.Services;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>Bitácora de producción: el detalle de una producción (insumos por lote) llega del API y sus líneas explican el costo de insumos.</summary>
public class DetalleProduccionTests
{
    private const string Json = """
        {"id":42,"fecha":"2026-12-01T12:29:00","idArticuloTerminado":2,"codArticuloTerminado":"002","descripcionTerminado":"Alimento BARF Perro Adulto – Taza 800g",
         "cantidadProducida":144,"numeroLoteProducido":"334","vencimientoLoteProducido":"2027-06-01","bodega":3,"usuario":"Diego Arias",
         "costoTotalInsumos":408920.82,"costoUnitarioTerminado":2618.85,"anulada":false,
         "lineas":[
           {"idArticuloInsumo":10,"codArticuloInsumo":"I-10","descripcionInsumo":"Carne molida","idStockLote":7,"numeroLote":"L-77","cantidadConsumida":120.5,"costoUnitario":2500.00,"costoLinea":301250.00},
           {"idArticuloInsumo":11,"codArticuloInsumo":"I-11","descripcionInsumo":"Hueso","idStockLote":8,"numeroLote":"L-80","cantidadConsumida":60.25,"costoUnitario":1783.62,"costoLinea":107470.82}
         ]}
        """;

    private static ProduccionReporte Leer() => JsonSerializer.Deserialize<ProduccionReporte>(Json)!;

    [Fact]
    public void ElDetalleTraeLoProducidoYLosInsumosConsumidosPorLote()
    {
        var p = Leer();

        Assert.Equal(("002", 144, "334", "Diego Arias"), (p.CodArticuloTerminado, p.CantidadProducida, p.NumeroLoteProducido, p.Usuario));
        Assert.Equal(new DateOnly(2027, 6, 1), p.VencimientoLoteProducido);
        Assert.Equal(2, p.Lineas.Count);
        Assert.Equal(("I-10", "L-77", 120.5), (p.Lineas[0].CodArticuloInsumo, p.Lineas[0].NumeroLote, p.Lineas[0].CantidadConsumida));
    }

    [Fact]
    public void LasLineasSumanElCostoDeInsumosDeLaCabecera()
    {
        var p = Leer();

        Assert.Equal(408720.82m, DetalleProduccion.TotalInsumos(p));
        Assert.False(DetalleProduccion.Cuadra(p));   // este ejemplo está descuadrado a propósito: 408.720,82 contra 408.920,82
        p.CostoTotalInsumos = 408720.82;
        Assert.True(DetalleProduccion.Cuadra(p));
    }

    [Fact]
    public void UnRedondeoDeUnCentimoNoEsDescuadre()
    {
        var p = Leer();
        p.CostoTotalInsumos = 408720.83;

        Assert.True(DetalleProduccion.Cuadra(p));
    }

    [Fact]
    public void UnaProduccionSinLineas_NoCuadraSiTieneCosto()
    {
        var p = Leer();
        p.Lineas.Clear();

        Assert.Equal(0m, DetalleProduccion.TotalInsumos(p));
        Assert.False(DetalleProduccion.Cuadra(p));
    }
}
