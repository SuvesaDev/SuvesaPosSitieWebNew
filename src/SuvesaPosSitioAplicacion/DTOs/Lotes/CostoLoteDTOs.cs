using System.Text.Json.Serialization;

namespace SuvesaPosSitioAplicacion.DTOs.Lotes;

// Espejo a mano de los DTOs de CostoLoteController (API). TEMPORAL: al regenerar contratos NSwag los trae el generado.

/// <summary>Costo vigente de un lote, con los gastos de su compra ya prorrateados. <see cref="CostoUnitario"/> nulo = lote sin costo.</summary>
public sealed class StockLoteCosto
{
    [JsonPropertyName("idStockLote")] public long IdStockLote { get; set; }
    [JsonPropertyName("numeroLote")] public string NumeroLote { get; set; } = string.Empty;
    [JsonPropertyName("costoUnitario")] public double? CostoUnitario { get; set; }
    /// <summary>Compra, Produccion o Manual.</summary>
    [JsonPropertyName("costoOrigen")] public string? CostoOrigen { get; set; }
    [JsonPropertyName("costoActualizado")] public DateTime? CostoActualizado { get; set; }
}

/// <summary>Costos de todos los lotes de un artículo y si el usuario actual puede cambiarlos (sólo Super Administración).</summary>
public sealed class CostosLoteArticulo
{
    [JsonPropertyName("puedeEditarCosto")] public bool PuedeEditarCosto { get; set; }
    [JsonPropertyName("lotes")] public List<StockLoteCosto> Lotes { get; set; } = new();
}

public sealed class CambiarCostoLote
{
    [JsonPropertyName("idStockLote")] public long IdStockLote { get; set; }
    [JsonPropertyName("costoUnitario")] public double CostoUnitario { get; set; }
    [JsonPropertyName("motivo")] public string? Motivo { get; set; }
}

public sealed class StockLoteCostoBitacora
{
    [JsonPropertyName("fecha")] public DateTime Fecha { get; set; }
    [JsonPropertyName("usuario")] public string? Usuario { get; set; }
    [JsonPropertyName("origen")] public string Origen { get; set; } = string.Empty;
    [JsonPropertyName("costoAnterior")] public double? CostoAnterior { get; set; }
    [JsonPropertyName("costoNuevo")] public double CostoNuevo { get; set; }
    [JsonPropertyName("motivo")] public string? Motivo { get; set; }
}
