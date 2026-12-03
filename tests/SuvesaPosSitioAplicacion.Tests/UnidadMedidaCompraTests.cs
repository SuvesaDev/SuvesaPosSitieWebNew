using SuvesaPosSitioAplicacion.Services;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>Al importar un XML de compra, la unidad del proveedor se compara con la de la ficha (código de Hacienda o nombre de la presentación).</summary>
public class UnidadMedidaCompraTests
{
    [Theory]
    [InlineData("Unid", "Unid", "Unidad", true)]        // coincide con el código de Hacienda
    [InlineData("unid", "UNID", "Unidad", true)]        // sin distinguir mayúsculas
    [InlineData("Kg", "Kg", "Kilogramo", true)]
    [InlineData("Kg.", "Kg", "Kilogramo", true)]        // punto final
    [InlineData("Kilogramo", "", "Kilogramo", true)]    // sin código: se compara con el nombre
    [InlineData("Sp", "Unid", "Unidad", false)]         // servicio contra unidad
    [InlineData("Kg", "Unid", "Unidad", false)]         // la discrepancia que importa: kilos contra unidades
    [InlineData("", "Unid", "Unidad", true)]            // el XML no trae unidad: nada que comparar
    [InlineData(null, "Unid", "Unidad", true)]
    [InlineData("Kg", "", "", true)]                    // la ficha no tiene presentación: nada que comparar
    [InlineData("Kg", null, null, true)]
    public void Coincide(string? xml, string? codigoFicha, string? nombreFicha, bool esperado)
        => Assert.Equal(esperado, UnidadMedidaCompra.Coincide(xml, codigoFicha, nombreFicha));

    [Fact]
    public void LasTildesNoImportan()
        => Assert.True(UnidadMedidaCompra.Coincide("Presentación", "", "Presentacion"));
}
