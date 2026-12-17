using System.Globalization;
using SuvesaPosSitioAplicacion.Services;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>Texto de cada lote en el selector de la calculadora de producción (muestra el costo con gastos prorrateados).</summary>
public class EtiquetaLoteProduccionTests
{
    private static string Con(Func<string> f)
    {
        var anterior = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try { return f(); } finally { CultureInfo.CurrentCulture = anterior; }
    }

    [Fact]
    public void LoteConCosto_MuestraExistenciaYCostoUnitario()
        => Assert.Equal("Lote 001 · existencia 1.680 · costo 3.1667", Con(() => EtiquetaLoteProduccion.Texto("001", 1.68, 3.16667)));

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    public void LoteSinCosto_LoAvisa(double? costo)
        => Assert.Equal("sin costo", EtiquetaLoteProduccion.Costo(costo));
}
