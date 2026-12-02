namespace SuvesaPosSitioAplicacion.DTOs.Generated;

/// <summary>
/// Campo que el API ya acepta al corregir un arqueo registrado (<c>MotivoEdicion</c>) y que el cliente generado todavía no trae.
/// TEMPORAL: al regenerar los contratos (<c>tools/actualizar-contratos.sh</c>) la clase generada lo define y este archivo se borra.
/// </summary>
public partial class ArqueoCajaDTO
{
    [System.Text.Json.Serialization.JsonPropertyName("motivoEdicion")]
    public string? MotivoEdicion { get; set; }
}
