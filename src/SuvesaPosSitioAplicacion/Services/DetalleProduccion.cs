using SuvesaPosSitioAplicacion.DTOs.Produccion;

namespace SuvesaPosSitioAplicacion.Services;

/// <summary>Cuentas del detalle de una producción: lo consumido de cada insumo debe sumar el costo de insumos que muestra la bitácora.</summary>
public static class DetalleProduccion
{
    /// <summary>Suma del costo de las líneas de insumos consumidos.</summary>
    public static decimal TotalInsumos(ProduccionReporte produccion)
        => produccion.Lineas.Sum(l => (decimal)l.CostoLinea);

    /// <summary>Las líneas explican el costo de insumos de la cabecera (con la tolerancia de un redondeo).</summary>
    public static bool Cuadra(ProduccionReporte produccion)
        => Math.Abs(TotalInsumos(produccion) - (decimal)produccion.CostoTotalInsumos) <= 0.01m;
}
