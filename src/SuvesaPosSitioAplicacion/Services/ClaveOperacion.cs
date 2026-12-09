using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SuvesaPosSitioAplicacion.Services;

/// <summary>
/// Clave de idempotencia atada al contenido de la operación. Se conserva solo mientras se reintenta
/// exactamente lo mismo (timeout, recarga); si el usuario corrige la factura se genera una clave nueva,
/// porque el API rechaza una clave ya usada con otra solicitud. La fecha del intento no cuenta.
/// </summary>
public static class ClaveOperacion
{
    public static (string Clave, string Huella) Resolver(string? claveActual, string? huellaActual, object contenido)
    {
        var huella = Huella(contenido);
        return !string.IsNullOrEmpty(claveActual) && huella == huellaActual
            ? (claveActual, huella)
            : (Guid.NewGuid().ToString("N"), huella);
    }

    public static string Huella(object contenido)
    {
        var nodo = JsonSerializer.SerializeToNode(contenido);
        if (nodo is JsonObject o)
            foreach (var k in o.Select(p => p.Key).Where(k => string.Equals(k, "fecha", StringComparison.OrdinalIgnoreCase)).ToList())
                o.Remove(k);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(nodo?.ToJsonString() ?? string.Empty)));
    }
}
