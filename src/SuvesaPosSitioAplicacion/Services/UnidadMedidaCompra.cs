using SuvesaPosSitioAplicacion.Helpers;

namespace SuvesaPosSitioAplicacion.Services;

/// <summary>
/// Compara la unidad de medida que trae la línea del XML del proveedor («Unid», «Kg», «Sp»…) con la de la ficha del artículo (la
/// presentación: su nombre y su código de Hacienda). Una unidad distinta cambia el sentido de la cantidad y del costo (un saco contra
/// un kilo) y nadie lo nota al importar.
/// </summary>
public static class UnidadMedidaCompra
{
    private static string Limpiar(string? unidad) => Texto.Normalizar(unidad).Trim().Trim('.');

    /// <summary>
    /// true si coincide o si no hay nada que comparar (el XML no trae unidad, o la ficha no tiene presentación). Se compara contra el código de
    /// Hacienda de la presentación y, si no lo tiene, contra su nombre; sin distinguir mayúsculas, tildes ni puntos finales.
    /// </summary>
    public static bool Coincide(string? unidadXml, string? codigoHaciendaFicha, string? nombreFicha)
    {
        var x = Limpiar(unidadXml);
        if (x.Length == 0) return true;
        var codigo = Limpiar(codigoHaciendaFicha);
        var nombre = Limpiar(nombreFicha);
        if (codigo.Length == 0 && nombre.Length == 0) return true;
        return x == codigo || x == nombre;
    }
}
