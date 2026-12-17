using System.Globalization;
using System.Text;
using SuvesaPosSitioAplicacion.DTOs.Produccion;

namespace SuvesaPosSitioAplicacion.Services;

/// <summary>
/// Formato y exportación del reporte "Margen de artículos producidos". Margen = 1 − costo/precio (decisión D4), sólo en las tarifas que
/// tienen precio; el API ya entrega el margen como fracción (0,40 = 40 %).
/// </summary>
public static class ReporteMargenProducidos
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");

    /// <summary>"40,0 %"; "—" cuando no hay dato (tarifa sin precio o primera producción).</summary>
    public static string Porcentaje(double? fraccion) => fraccion is { } f ? (f * 100).ToString("N1", Cultura) + " %" : "—";

    /// <summary>Cambio de costo entre producciones, ya en porcentaje: "+3,5 %", "−2,0 %"; "—" en la primera.</summary>
    public static string Variacion(double? porcentaje)
        => porcentaje is not { } p ? "—" : (p > 0 ? "+" : p < 0 ? "−" : "") + Math.Abs(p).ToString("N1", Cultura) + " %";

    /// <summary>Nombres de tarifa que aparecen en el historial, en orden estable (A, B, C, D, Promo y las extra por orden de aparición).</summary>
    public static IReadOnlyList<string> Tarifas(IEnumerable<MargenProduccionFila> filas)
    {
        var fijas = new[] { "A", "B", "C", "D", "Promo" };
        var presentes = filas.SelectMany(f => f.Tarifas).Select(t => t.Tarifa).Distinct().ToList();
        return fijas.Where(presentes.Contains).Concat(presentes.Where(t => !fijas.Contains(t))).ToList();
    }

    /// <summary>CSV del historial: una fila por producción, con precio y margen de cada tarifa. Valores con punto decimal (formato de máquina).</summary>
    public static string HistorialCsv(IReadOnlyList<MargenProduccionFila> filas)
    {
        var tarifas = Tarifas(filas);
        var sb = new StringBuilder();
        sb.Append("Producción,Fecha,Código,Artículo,Lote,Cantidad,Costo unitario,Variación costo %,Estado,Usuario");
        foreach (var t in tarifas) sb.Append(",Precio ").Append(Q(t)).Append(",Margen ").Append(Q(t)).Append(" %");
        sb.Append('\n');
        foreach (var f in filas)
        {
            sb.Append(f.IdProduccion).Append(',').Append(f.Fecha.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(',')
              .Append(Q(f.CodArticulo)).Append(',').Append(Q(f.Descripcion)).Append(',').Append(Q(f.NumeroLote)).Append(',')
              .Append(N(f.Cantidad)).Append(',').Append(N(f.CostoUnitario)).Append(',').Append(f.VariacionCostoPorcentaje is { } v ? N(v) : "").Append(',')
              .Append(f.Anulada ? "Anulada" : "Vigente").Append(',').Append(Q(f.Usuario ?? ""));
            foreach (var t in tarifas)
            {
                var celda = f.Tarifas.FirstOrDefault(x => x.Tarifa == t);
                sb.Append(',').Append(celda is null ? "" : N(celda.Precio)).Append(',').Append(celda is null ? "" : N(celda.Margen * 100));
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
    private static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
}
