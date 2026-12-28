using System.Globalization;

namespace SuvesaPosSitioAplicacion.Services;

/// <summary>Texto de un lote en el selector de la calculadora de producción: número, existencia y costo unitario (con gastos de compra ya prorrateados).</summary>
public static class EtiquetaLoteProduccion
{
    /// <summary>Costo con 4 decimales (igual que el reporte de producción); <c>null</c> o 0 = el lote no tiene costo y Producción lo bloqueará.</summary>
    public static string Costo(double? costoUnitario)
        => costoUnitario is > 0 ? costoUnitario.Value.ToString("N4", CultureInfo.CurrentCulture) : "sin costo";

    /// <summary>"costo 3,1667" o, si no lo tiene, "sin costo" (antes decía "costo sin costo").</summary>
    public static string ConCosto(double? costoUnitario)
        => costoUnitario is > 0 ? "costo " + Costo(costoUnitario) : "sin costo";

    public static string Texto(string numero, double existencia, double? costoUnitario)
        => $"Lote {numero} · existencia {existencia.ToString("N3", CultureInfo.CurrentCulture)} · {ConCosto(costoUnitario)}";
}
