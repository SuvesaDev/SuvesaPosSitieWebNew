namespace SuvesaPosSitioAplicacion.Services;

/// <summary>
/// Vista previa del reparto de gastos de una factura de compra (flete, seguro…): el mismo cálculo que hace el API al guardar, para mostrar
/// al usuario cuánto sube el costo de cada lote ANTES de registrar. El API es quien decide al guardar (también convierte de moneda y
/// resuelve empaques); esto es un estimado en la moneda de la compra.
///
/// Regla (decisión D1 del requerimiento): el neto de todas las líneas gasto se reparte en PARTES IGUALES entre las líneas de mercadería
/// que manejan lote (no en proporción al valor ni a la cantidad). Cada parte tiene 2 decimales y el sobrante cae en la última línea.
/// El total de la factura y la cuenta por pagar no cambian. Si hay gasto pero ninguna línea maneja lote, no se reparte nada.
/// </summary>
public static class RepartoGastosCompra
{
    /// <param name="EsGasto">El artículo es un gasto (no se vende, no tiene existencias ni lotes).</param>
    /// <param name="ManejaLote">La mercadería maneja lote (o lote único): sólo ésas reciben gasto.</param>
    /// <param name="Cantidad">Cantidad comprada de la línea.</param>
    /// <param name="Neto">Importe neto de la línea: cantidad × costo, menos descuento, sin impuesto.</param>
    public readonly record struct LineaReparto(bool EsGasto, bool ManejaLote, decimal Cantidad, decimal Neto);

    /// <param name="GastoPorLinea">Parte del gasto que recibe cada línea (índice de la línea → monto). Sólo líneas de mercadería con lote.</param>
    /// <param name="CostoLoteUnitario">Costo unitario resultante en esas líneas: (neto + gasto) / cantidad.</param>
    /// <param name="SinDondeRepartir">Hay gasto pero ninguna línea maneja lote: el gasto no entra al costo de nada.</param>
    public sealed record Resultado(
        decimal TotalGasto,
        IReadOnlyDictionary<int, decimal> GastoPorLinea,
        IReadOnlyDictionary<int, decimal> CostoLoteUnitario,
        bool SinDondeRepartir)
    {
        public bool HayGasto => TotalGasto > 0;
    }

    public static Resultado Calcular(IReadOnlyList<LineaReparto> lineas)
    {
        decimal gasto = 0;
        var conLote = new List<int>();
        for (var i = 0; i < lineas.Count; i++)
        {
            var l = lineas[i];
            if (l.EsGasto) gasto += l.Neto;
            else if (l.ManejaLote) conLote.Add(i);
        }

        var gastoPorLinea = new Dictionary<int, decimal>();
        var costoUnitario = new Dictionary<int, decimal>();
        if (gasto <= 0 || conLote.Count == 0)
            return new Resultado(Math.Max(0, gasto), gastoPorLinea, costoUnitario, SinDondeRepartir: gasto > 0);

        var partes = PartesIguales(gasto, conLote.Count);
        for (var k = 0; k < conLote.Count; k++)
        {
            var i = conLote[k];
            gastoPorLinea[i] = partes[k];
            var l = lineas[i];
            if (l.Cantidad > 0) costoUnitario[i] = (l.Neto + partes[k]) / l.Cantidad;
        }
        return new Resultado(gasto, gastoPorLinea, costoUnitario, SinDondeRepartir: false);
    }

    /// <summary>Reparte <paramref name="gasto"/> en <paramref name="partes"/> montos iguales de 2 decimales; el sobrante cae en el último.</summary>
    public static decimal[] PartesIguales(decimal gasto, int partes)
    {
        if (partes <= 0) return Array.Empty<decimal>();
        var resultado = new decimal[partes];
        if (gasto <= 0) return resultado;
        var parte = Math.Round(gasto / partes, 2, MidpointRounding.AwayFromZero);
        decimal acumulado = 0;
        for (var i = 0; i < partes - 1; i++) { resultado[i] = parte; acumulado += parte; }
        resultado[partes - 1] = Math.Round(gasto - acumulado, 2, MidpointRounding.AwayFromZero);
        return resultado;
    }
}
