using Havit.Blazor.Components.Web.Bootstrap;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SuvesaPosSitioAplicacion.DTOs.Bandeja;

namespace SuvesaPosSitioAplicacion.Views.Documentos;

public partial class Bandeja
{
    private const string Titulo = "Bandeja de documentos";
    // La pestaña 5 (notas de crédito contra comprobantes del sistema anterior) va al final para no mover los índices de las demás.
    private static readonly string[] _pestanas = { "Preventas", "Facturas", "Notas de Crédito", "Notas de Débito", "Consignaciones", "NC externas" };

    private int _tab;
    private DateTime _desde = DateTime.Today.AddDays(-7);
    private DateTime _hasta = DateTime.Today;
    private string _texto = string.Empty;
    private string _consecutivo = string.Empty;
    private string _estadoHacienda = string.Empty;
    private bool _incluirAnulados;
    private int _pagina = 1;
    private const int _tamano = 25;
    private int _total;
    private bool _cargando;
    // Conserva el marcado anterior para una reversión rápida durante el piloto de la rejilla.
    private bool _mostrarTablaLegada => false;

    private List<DocumentoBandeja> _comunes = new();
    private List<DocumentoFiscalBandeja> _fiscales = new();

    private HxOffcanvas _detalle = default!;
    private HxModal _modalFiscal = default!;
    private FacturaBandejaDetalle? _detFactura;
    private NotaCreditoBandejaDetalle? _detNC;
    private DocumentoBandeja? _detComun;
    private string? _claveFiscal;
    private string? _contenidoFiscal;

    private bool EsFiscal => _tab is 1 or 2 or 3 or 5;

    private IReadOnlyList<DocumentoBandeja> Filas => EsFiscal ? _fiscales : _comunes;

    protected override async Task OnInitializedAsync()
    {
        var hoy = await RelojEquipo.HoyAsync();
        _desde = hoy.AddDays(-7);
        _hasta = hoy;
        await Cargar();
    }

    private async Task CambiarTab(int t)
    {
        if (_tab == t) return;
        _tab = t;
        _pagina = 1;
        await Cargar();
    }

    private async Task Buscar()
    {
        _pagina = 1;
        await Cargar();
    }

    private async Task Anterior()
    {
        if (_pagina <= 1) return;
        _pagina--;
        await Cargar();
    }

    private async Task Siguiente()
    {
        _pagina++;
        await Cargar();
    }

    private async Task BuscarConEnter(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") await Buscar();
    }

    private async Task Cargar()
    {
        if (_desde.Date > _hasta.Date)
        {
            await Dialogos.ErrorAsync("La fecha inicial no puede ser posterior a la final.");
            return;
        }

        _cargando = true;
        var f = new BandejaDocumentosFiltro
        {
            Desde = _desde,
            Hasta = _hasta,
            Texto = Nulo(_texto),
            Consecutivo = Nulo(_consecutivo),
            EstadoHacienda = EsFiscal ? Nulo(_estadoHacienda) : null,
            IncluirAnulados = _incluirAnulados,
            Pagina = _pagina,
            TamanoPagina = _tamano
        };

        switch (_tab)
        {
            case 0:
                {
                    var r = await Respuestas.DatoAsync(await Api.Preventas(f), "consultar las preventas");
                    _comunes = r?.Registros ?? new();
                    _fiscales = new();
                    _total = r?.TotalRegistros ?? 0;
                    break;
                }
            case 1:
                {
                    var r = await Respuestas.DatoAsync(await Api.Facturas(f), "consultar las facturas");
                    _fiscales = r?.Registros ?? new();
                    _comunes = new();
                    _total = r?.TotalRegistros ?? 0;
                    break;
                }
            case 2:
                {
                    var r = await Respuestas.DatoAsync(await Api.NotasCredito(f), "consultar las notas de crédito");
                    _fiscales = r?.Registros ?? new();
                    _comunes = new();
                    _total = r?.TotalRegistros ?? 0;
                    break;
                }
            case 3:
                {
                    var r = await Respuestas.DatoAsync(await Api.NotasDebito(f), "consultar las notas de débito");
                    _fiscales = r?.Registros ?? new();
                    _comunes = new();
                    _total = r?.TotalRegistros ?? 0;
                    break;
                }
            case 4:
                {
                    var r = await Respuestas.DatoAsync(await Api.Consignaciones(f), "consultar las consignaciones");
                    _comunes = r?.Registros ?? new();
                    _fiscales = new();
                    _total = r?.TotalRegistros ?? 0;
                    break;
                }
            case 5:
                {
                    var r = await Respuestas.DatoAsync(await Api.NotasCreditoExternas(f), "consultar las notas de crédito externas");
                    _fiscales = r?.Registros ?? new();
                    _comunes = new();
                    _total = r?.TotalRegistros ?? 0;
                    break;
                }
        }

        _cargando = false;
    }

    private async Task VerDetalle(DocumentoBandeja d)
    {
        _detFactura = null;
        _detNC = null;
        _detComun = null;

        if (_tab == 1)
        {
            _detFactura = await Respuestas.DatoAsync(await Api.DetalleFactura(d.Id), "consultar el detalle de la factura");
        }
        else if (_tab == 2)
        {
            _detNC = await Respuestas.DatoAsync(await Api.DetalleNotaCredito(d.Id), "consultar el detalle de la nota de crédito");
        }
        else if (_tab == 3)
        {
            // El detalle de la nota de débito reutiliza la forma del de la nota de crédito.
            _detNC = await Respuestas.DatoAsync(await Api.DetalleNotaDebito(d.Id), "consultar el detalle de la nota de débito");
        }
        else
        {
            _detComun = d;
        }

        await _detalle.ShowAsync();
    }

    private void Devolucion(DocumentoBandeja d) => DevolucionPorVentaId(d.Id);

    /// <summary>La devolución solo se ofrece en facturas sin anular y sin devolver por completo (sin devoluciones o con devolución parcial).</summary>
    private bool PuedeDevolverFila(DocumentoBandeja d)
        => _tab == 1 && !d.Anulado && !(d is DocumentoFiscalBandeja f && f.EstadoDevolucion == 2);

    private static Microsoft.AspNetCore.Components.RenderFragment InsigniaDevolucion(int estado) => builder =>
    {
        if (estado is not (1 or 2)) return;
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", estado == 2 ? "badge text-bg-secondary ms-1" : "badge text-bg-warning ms-1");
        builder.AddContent(2, estado == 2 ? "Devuelta" : "Devolución parcial");
        builder.CloseElement();
    };

    // Llevamos el Id exacto de la venta (no el consecutivo, que se repite entre
    // series/tipos) para que la pantalla de devoluciones cargue el documento correcto.
    private void DevolucionPorVentaId(long idVenta)
        => Navegacion.NavigateTo($"/sales/repayment?ventaId={idVenta}");

    private DocumentoFiscalBandeja? _docFiscal;
    private bool _reemitiendo;

    /// <summary>Solo una factura/tiquete (venta) RECHAZADA, y solo con el permiso Reemitir (Super Administración siempre).</summary>
    private bool PuedeReemitir => _docFiscal is { Clase: "Factura" } d
        && string.Equals(d.EstadoHacienda, "Rechazado", StringComparison.OrdinalIgnoreCase)
        && Sesion.Puede(Titulo, SuvesaPosSitioAplicacion.Class.AccionPantalla.Reemitir);

    private async Task ReemitirComprobante()
    {
        if (_docFiscal is null || _reemitiendo) return;
        var ok = await Dialogos.ConfirmarAsync(
            $"Se emitirá un comprobante NUEVO para la factura {_docFiscal.Consecutivo}, con clave y consecutivo nuevos y la hora de ahora. " +
            "El comprobante rechazado queda en el historial. No se rebaja inventario ni se crea deuda. ¿Reemitir?",
            "Reemitir comprobante", "Reemitir");
        if (!ok) return;

        _reemitiendo = true;
        var r = await Respuestas.DatoAsync(await Fiscal.Reemitir(_docFiscal.Id), "reemitir el comprobante");
        _reemitiendo = false;
        if (r is null) return;

        Dialogos.Exito($"Comprobante reemitido (factura N° {r.NumFactura:0}). En unos instantes se envía a Hacienda; consulte el estado desde esta bandeja.");
        await _modalFiscal.HideAsync();
        await Cargar();
    }

    private async Task AccionFiscal(string clave, DocumentoFiscalBandeja? documento = null)
    {
        _docFiscal = documento;
        _claveFiscal = clave;
        _contenidoFiscal = null;
        await _modalFiscal.ShowAsync();
    }

    private async Task VerXml()
        => _contenidoFiscal = await Respuestas.DatoAsync(await Fiscal.XmlFirmado(_claveFiscal!), "obtener el XML firmado");

    private async Task VerRespuesta()
        => _contenidoFiscal = await Respuestas.DatoAsync(await Fiscal.RespuestaHacienda(_claveFiscal!), "obtener la respuesta de Hacienda");

    private async Task ConsultarEstadoHacienda()
    {
        if (await Respuestas.CorrectaAsync(await Fiscal.ConsultarEstado(_claveFiscal!), "consultar el estado en Hacienda"))
        {
            Dialogos.Exito("Estado consultado. Cierre y vuelva a buscar para ver el cambio.");
        }
    }

    private async Task ReintentarEmision()
    {
        if (await Respuestas.CorrectaAsync(await Fiscal.Reintentar(_claveFiscal!), "reintentar la emisión fiscal"))
        {
            Dialogos.Exito("Emisión reencolada.");
            await _modalFiscal.HideAsync();
            await Cargar();
        }
    }

    private static DateTime Fecha(ChangeEventArgs e, DateTime actual)
        => DateTime.TryParse(e.Value?.ToString(), out var v) ? v : actual;

    private static string? Nulo(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string Truncar(string s) => s.Length <= 60 ? s : s[..60] + "…";

    private static string ClaseEstado(string estado)
    {
        var e = estado.ToLowerInvariant();
        if (e.Contains("acept") || e.Contains("recib")) return "text-bg-success";
        if (e.Contains("error") || e.Contains("rechaz")) return "text-bg-danger";
        return "text-bg-secondary";
    }
}
