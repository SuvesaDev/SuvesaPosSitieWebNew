using SuvesaPosSitioAplicacion.DTOs.Produccion;
using SuvesaPosSitioAplicacion.Services;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>Formato y CSV del reporte "Margen de artículos producidos" (margen = 1 − costo/precio, sólo tarifas con precio).</summary>
public class ReporteMargenProducidosTests
{
    private static MargenProduccionFila Fila(long id, double costo, params (string Tarifa, double Precio, double Margen)[] tarifas) => new()
    {
        IdProduccion = id, CodArticulo = "PAN", Descripcion = "Pan \"artesanal\"", NumeroLote = "L" + id, Cantidad = 10, CostoUnitario = costo,
        Fecha = new DateTime(2026, 12, 1).AddDays(id), Usuario = "ana",
        Tarifas = tarifas.Select(t => new MargenTarifa { Tarifa = t.Tarifa, Precio = t.Precio, Margen = t.Margen }).ToList()
    };

    [Fact]
    public void Porcentaje_SinDato_EsGuion()
    {
        Assert.Equal("—", ReporteMargenProducidos.Porcentaje(null));
        Assert.Contains("40", ReporteMargenProducidos.Porcentaje(0.4));
        Assert.EndsWith("%", ReporteMargenProducidos.Porcentaje(0.4));
    }

    [Fact]
    public void Variacion_LlevaSignoYGuionEnLaPrimera()
    {
        Assert.Equal("—", ReporteMargenProducidos.Variacion(null));
        Assert.StartsWith("+", ReporteMargenProducidos.Variacion(3.5));
        Assert.StartsWith("−", ReporteMargenProducidos.Variacion(-2));
        Assert.DoesNotContain("+", ReporteMargenProducidos.Variacion(0));
    }

    [Fact]
    public void Tarifas_VanEnOrdenFijoYLasExtrasAlFinal()
    {
        var filas = new[] { Fila(1, 5, ("Mayoreo", 9, 0.4), ("B", 8, 0.3)), Fila(2, 5, ("A", 10, 0.5), ("Promo", 7, 0.2)) };

        Assert.Equal(new[] { "A", "B", "Promo", "Mayoreo" }, ReporteMargenProducidos.Tarifas(filas));
    }

    [Fact]
    public void Csv_UnaFilaPorProduccion_ConPrecioYMargenPorTarifa_YComillasEscapadas()
    {
        var filas = new[] { Fila(1, 5, ("A", 10, 0.5)), Fila(2, 6, ("A", 10, 0.4), ("B", 8, 0.25)) };

        var csv = ReporteMargenProducidos.HistorialCsv(filas).TrimEnd('\n').Split('\n');

        Assert.Equal(3, csv.Length);
        Assert.Contains("Precio \"A\",Margen \"A\" %,Precio \"B\",Margen \"B\" %", csv[0]);
        Assert.Contains("\"Pan \"\"artesanal\"\"\"", csv[1]);
        Assert.EndsWith("10,50,,", csv[1]);          // sin tarifa B: celdas vacías, margen en % con punto decimal
        Assert.EndsWith("10,40,8,25", csv[2]);
    }

    [Fact]
    public void Csv_ProduccionAnulada_SeMarca()
    {
        var anulada = Fila(1, 5, ("A", 10, 0.5));
        anulada.Anulada = true;

        Assert.Contains("Anulada", ReporteMargenProducidos.HistorialCsv(new[] { anulada }));
    }
}
