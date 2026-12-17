using System.Net.Http.Json;
using System.Text.Json;
using SuvesaPosSitioAplicacion.DTOs.Generated;
using SuvesaPosSitioAplicacion.DTOs.Lotes;
using SuvesaPosSitioAplicacion.Security;

namespace SuvesaPosSitioAplicacion.ApiConexion;

/// <summary>
/// Cliente a mano para <c>CostoLoteController</c> del API: costo por lote (compras con gastos prorrateados, producción o captura manual).
/// TEMPORAL: al regenerar contratos NSwag se borra. Comparte URL base y <c>ApiAuthHeaderHandler</c> (Program.cs).
/// </summary>
public interface ICostoLoteApiCliente
{
    /// <summary>Costo de todos los lotes del artículo y si el usuario puede editarlos.</summary>
    Task<LoteEnvelope<CostosLoteArticulo>> ConsultarAsync(long idArticulo);
    /// <summary>Fija el costo de un lote. Sólo administradores; el motivo es obligatorio.</summary>
    Task<LoteEnvelope<StockLoteCosto>> CambiarAsync(CambiarCostoLote req);
    Task<LoteEnvelope<List<StockLoteCostoBitacora>>> BitacoraAsync(long idStockLote);
}

public sealed class CostoLoteApiCliente : ICostoLoteApiCliente
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly IContextoSesion _sesion;

    public CostoLoteApiCliente(HttpClient http, IContextoSesion sesion)
    {
        _http = http;
        _sesion = sesion;
    }

    private async Task<LoteEnvelope<T>> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        await _sesion.CargarAsync();
        ContextoLlamada.Token = _sesion.Token;
        try
        {
            using var req = new HttpRequestMessage(metodo, ruta);
            if (cuerpo is not null) req.Content = JsonContent.Create(cuerpo, options: Json);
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

    public Task<LoteEnvelope<CostosLoteArticulo>> ConsultarAsync(long idArticulo)
        => EnviarAsync<CostosLoteArticulo>(HttpMethod.Get, $"CostoLote/Consultar?idArticulo={idArticulo}");

    public Task<LoteEnvelope<StockLoteCosto>> CambiarAsync(CambiarCostoLote req)
        => EnviarAsync<StockLoteCosto>(HttpMethod.Put, "CostoLote/Cambiar", req);

    public Task<LoteEnvelope<List<StockLoteCostoBitacora>>> BitacoraAsync(long idStockLote)
        => EnviarAsync<List<StockLoteCostoBitacora>>(HttpMethod.Get, $"CostoLote/Bitacora?idStockLote={idStockLote}");
}
