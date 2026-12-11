using SuvesaPosSitioAplicacion.DTOs.Generated;
using SuvesaPosSitioAplicacion.Services;

namespace SuvesaPosSitioAplicacion.Tests;

public sealed class ClaveOperacionTests
{
    private static FacturaDTO Factura(float total = 100, string fecha = "2026-12-09 10:00:00") => new() { CodCliente = "7", Total = total, Fecha = fecha };

    [Fact]
    public void MismoContenido_ConservaLaClave_AunqueCambieLaFechaDelIntento()
    {
        var (k1, h1) = ClaveOperacion.Resolver(null, null, Factura());
        var (k2, h2) = ClaveOperacion.Resolver(k1, h1, Factura(fecha: "2026-12-09 10:05:00"));
        Assert.Equal(k1, k2);
        Assert.Equal(h1, h2);
    }

    [Fact]
    public void FacturaCorregida_GeneraClaveNueva()
    {
        var (k1, h1) = ClaveOperacion.Resolver(null, null, Factura(100));
        var (k2, _) = ClaveOperacion.Resolver(k1, h1, Factura(150));
        Assert.NotEqual(k1, k2);
    }

    [Fact]
    public void SinClavePrevia_GeneraUna()
        => Assert.False(string.IsNullOrEmpty(ClaveOperacion.Resolver(null, null, Factura()).Clave));
}
