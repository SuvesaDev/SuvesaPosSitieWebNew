using System.Text.Json.Serialization;

namespace SuvesaPosSitioAplicacion.DTOs.Produccion;

// Espejo a mano de MargenProduccionDTOs.cs del API. TEMPORAL: se borra al regenerar contratos NSwag.

public sealed class MargenProduccionFiltro
{
    [JsonPropertyName("idArticulo")] public long? IdArticulo { get; set; }
    [JsonPropertyName("desde")] public DateTime? Desde { get; set; }
    [JsonPropertyName("hasta")] public DateTime? Hasta { get; set; }
    /// <summary>Sólo el historial: incluye las producciones anuladas (marcadas). El resumen nunca las cuenta.</summary>
    [JsonPropertyName("incluirAnuladas")] public bool IncluirAnuladas { get; set; }
}

public sealed class MargenTarifa
{
    [JsonPropertyName("tarifa")] public string Tarifa { get; set; } = string.Empty;
    [JsonPropertyName("precio")] public double Precio { get; set; }
    /// <summary>Fracción sobre el precio (0,40 = 40 %); negativa si el costo supera el precio.</summary>
    [JsonPropertyName("margen")] public double Margen { get; set; }
}

public sealed class MargenProduccionFila
{
    [JsonPropertyName("idProduccion")] public long IdProduccion { get; set; }
    [JsonPropertyName("idArticulo")] public long IdArticulo { get; set; }
    [JsonPropertyName("codArticulo")] public string CodArticulo { get; set; } = string.Empty;
    [JsonPropertyName("descripcion")] public string Descripcion { get; set; } = string.Empty;
    [JsonPropertyName("fecha")] public DateTime Fecha { get; set; }
    [JsonPropertyName("numeroLote")] public string NumeroLote { get; set; } = string.Empty;
    [JsonPropertyName("cantidad")] public double Cantidad { get; set; }
    [JsonPropertyName("costoUnitario")] public double CostoUnitario { get; set; }
    [JsonPropertyName("variacionCostoPorcentaje")] public double? VariacionCostoPorcentaje { get; set; }
    [JsonPropertyName("anulada")] public bool Anulada { get; set; }
    [JsonPropertyName("usuario")] public string? Usuario { get; set; }
    [JsonPropertyName("tarifas")] public List<MargenTarifa> Tarifas { get; set; } = new();
}

public sealed class MargenTarifaResumen
{
    [JsonPropertyName("tarifa")] public string Tarifa { get; set; } = string.Empty;
    [JsonPropertyName("precioActual")] public double PrecioActual { get; set; }
    [JsonPropertyName("margenActual")] public double MargenActual { get; set; }
    [JsonPropertyName("margenAnterior")] public double? MargenAnterior { get; set; }
}

public sealed class MargenArticuloResumen
{
    [JsonPropertyName("idArticulo")] public long IdArticulo { get; set; }
    [JsonPropertyName("codArticulo")] public string CodArticulo { get; set; } = string.Empty;
    [JsonPropertyName("descripcion")] public string Descripcion { get; set; } = string.Empty;
    [JsonPropertyName("producciones")] public int Producciones { get; set; }
    [JsonPropertyName("ultimaProduccion")] public DateTime UltimaProduccion { get; set; }
    [JsonPropertyName("ultimoCosto")] public double UltimoCosto { get; set; }
    [JsonPropertyName("variacionUltimoCostoPorcentaje")] public double? VariacionUltimoCostoPorcentaje { get; set; }
    [JsonPropertyName("costoMinimo")] public double CostoMinimo { get; set; }
    [JsonPropertyName("costoMaximo")] public double CostoMaximo { get; set; }
    [JsonPropertyName("costoPromedio")] public double CostoPromedio { get; set; }
    [JsonPropertyName("tarifas")] public List<MargenTarifaResumen> Tarifas { get; set; } = new();
}
