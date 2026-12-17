using SuvesaPosSitioAplicacion.Services;
using static SuvesaPosSitioAplicacion.Services.RepartoGastosCompra;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>
/// Vista previa del reparto de gastos de una compra (D1: partes iguales entre las líneas de mercadería con lote).
/// Misma aritmética que <c>CostoLoteServicio.PartesIguales</c> del API.
/// </summary>
public class RepartoGastosCompraTests
{
    private static LineaReparto Mercaderia(decimal cantidad, decimal costo, bool lote = true) => new(false, lote, cantidad, cantidad * costo);
    private static LineaReparto Gasto(decimal monto) => new(true, false, 1, monto);

    [Fact]
    public void FleteDe50_SeReparteEnTresPartesIgualesEntreLasLineasConLote()
    {
        // Ejemplo del requerimiento: carne 100@3, pollo 20@2, cerdo 30@3 y un flete de 50.
        var r = Calcular(new[] { Mercaderia(100, 3m), Mercaderia(20, 2m), Mercaderia(30, 3m), Gasto(50m) });

        Assert.Equal(50m, r.TotalGasto);
        Assert.Equal(16.67m, r.GastoPorLinea[0]);
        Assert.Equal(16.67m, r.GastoPorLinea[1]);
        Assert.Equal(16.66m, r.GastoPorLinea[2]);          // el sobrante cae en la última
        Assert.Equal(50m, r.GastoPorLinea.Values.Sum());
        Assert.Equal(3.1667m, Math.Round(r.CostoLoteUnitario[0], 4));
        Assert.Equal(2.8335m, Math.Round(r.CostoLoteUnitario[1], 4));
        Assert.Equal(3.5553m, Math.Round(r.CostoLoteUnitario[2], 4));
        Assert.False(r.SinDondeRepartir);
    }

    [Fact]
    public void LasLineasSinLote_NoRecibenGasto()
    {
        var r = Calcular(new[] { Mercaderia(10, 5m), Mercaderia(10, 5m, lote: false), Gasto(30m) });

        Assert.Equal(new[] { 0 }, r.GastoPorLinea.Keys.ToArray());
        Assert.Equal(30m, r.GastoPorLinea[0]);
    }

    [Fact]
    public void GastoSinNingunaLineaConLote_NoSeReparteYAvisa()
    {
        var r = Calcular(new[] { Mercaderia(10, 5m, lote: false), Gasto(30m) });

        Assert.True(r.HayGasto);
        Assert.True(r.SinDondeRepartir);
        Assert.Empty(r.GastoPorLinea);
    }

    [Fact]
    public void SinGasto_NoHayNadaQueRepartir()
    {
        var r = Calcular(new[] { Mercaderia(10, 5m) });

        Assert.False(r.HayGasto);
        Assert.False(r.SinDondeRepartir);
        Assert.Empty(r.GastoPorLinea);
    }

    [Fact]
    public void VariasLineasDeGasto_SeSuman()
    {
        var r = Calcular(new[] { Mercaderia(10, 5m), Gasto(20m), Gasto(10.5m) });

        Assert.Equal(30.5m, r.TotalGasto);
        Assert.Equal(30.5m, r.GastoPorLinea[0]);
    }
}
