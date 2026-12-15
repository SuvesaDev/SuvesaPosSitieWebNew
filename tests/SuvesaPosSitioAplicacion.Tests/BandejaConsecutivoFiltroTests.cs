using System.Text.Json;
using SuvesaPosSitioAplicacion.DTOs.Bandeja;

namespace SuvesaPosSitioAplicacion.Tests;

public sealed class BandejaConsecutivoFiltroTests
{
    [Fact]
    public void ElFiltro_ViajaAlApiConElConsecutivoEnCamelCase()
    {
        var json = JsonSerializer.Serialize(new BandejaDocumentosFiltro { Desde = new DateTime(2026, 12, 1), Hasta = new DateTime(2026, 12, 8), Consecutivo = "1468" }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"consecutivo\":\"1468\"", json);
    }
}
