using System.Net.Http.Json;
using System.Text.Json;
using SuvesaPosSitioAplicacion.DTOs.Generated;
using SuvesaPosSitioAplicacion.DTOs.Produccion;
using SuvesaPosSitioAplicacion.Security;

namespace SuvesaPosSitioAplicacion.ApiConexion;

/// <summary>
/// Cliente a mano para <c>MargenProduccionController</c> (reporte "Margen de artículos producidos").
/// TEMPORAL: al regenerar contratos NSwag se borra. Comparte URL base y <c>ApiAuthHeaderHandler</c> (Program.cs).
/// </summary>
public interface IMargenProduccionApiCliente
{
    /// <summary>Una fila por producción: costo por unidad y precio y margen de cada tarifa en ese momento.</summary>
    Task<LoteEnvelope<List<MargenProduccionFila>>> HistorialAsync(MargenProduccionFiltro filtro);
    /// <summary>Una fila por artículo: costo mínimo, máximo y promedio, variación del último costo y margen vigente por tarifa.</summary>
    Task<LoteEnvelope<List<MargenArticuloResumen>>> ResumenAsync(MargenProduccionFiltro filtro);
}

public sealed class MargenProduccionApiCliente : IMargenProduccionApiCliente
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly IContextoSesion _sesion;

    public MargenProduccionApiCliente(HttpClient http, IContextoSesion sesion)
    {
        _http = http;
        _sesion = sesion;
    }

    private async Task<LoteEnvelope<T>> PostAsync<T>(string ruta, object cuerpo)
    {
        await _sesion.CargarAsync();
        ContextoLlamada.Token = _sesion.Token;
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, ruta) { Content = JsonContent.Create(cuerpo, options: Json) };
            using var resp = await _http.SendAsync(req);
            var texto = await resp.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(texto))
                return new() { Status = ResponseStatus._1, CurrentException = $"El API respondió {(int)resp.StatusCode} sin cuerpo." };
            return JsonSerializer.Deserialize<LoteEnvelope<T>>(texto, Json) ?? new() { Status = ResponseStatus._1, CurrentException = "Respuesta vacía." };
        }
        catch (JsonException)
        {
            return new() { Status = ResponseStatus._1, CurrentException = "Respuesta no reconocida del API." };
        }
        finally
        {
            ContextoLlamada.Token = null;
        }
    }

    public Task<LoteEnvelope<List<MargenProduccionFila>>> HistorialAsync(MargenProduccionFiltro filtro)
        => PostAsync<List<MargenProduccionFila>>("MargenProduccion/Historial", filtro);

    public Task<LoteEnvelope<List<MargenArticuloResumen>>> ResumenAsync(MargenProduccionFiltro filtro)
        => PostAsync<List<MargenArticuloResumen>>("MargenProduccion/Resumen", filtro);
}
