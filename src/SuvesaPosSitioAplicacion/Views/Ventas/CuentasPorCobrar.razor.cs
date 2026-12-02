using Havit.Blazor.Components.Web.Bootstrap;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SuvesaPosSitioAplicacion.Class;
using SuvesaPosSitioAplicacion.DTOs.Generated;
using SuvesaPosSitioAplicacion.DTOs.Ventas;
using SuvesaPosSitioAplicacion.Helpers;
using SuvesaPosSitioAplicacion.Services;
using SuvesaPosSitioAplicacion.Views.Shared.Componentes;

namespace SuvesaPosSitioAplicacion.Views.Ventas;

public partial class CuentasPorCobrar
{
    private DateTime HoyEquipo { get; set; } = DateTime.Today;
    protected override async Task OnInitializedAsync() => HoyEquipo = await RelojEquipo.HoyAsync();
    private const string Titulo = "Abono Cobrar";
    private const string CodigoEfectivo = "EFE";

    // --- Caja / desbloqueo (banner común AppDesbloqueoClave) ---
    private AppDesbloqueoClave? _bloqueo;
    private bool Desbloqueado => _bloqueo?.Desbloqueado == true;
    private long NumApertura => _bloqueo?.NumApertura ?? 0;
    private Usuario? UsuarioCajero => _bloqueo?.UsuarioValidado;
    private Task AlDesbloquear(bool _) => AlDesbloquearCargar();

    private List<Moneda> _monedas = new();

    // --- Cliente / preventas ---
    private string _textoCliente = string.Empty;
    private bool _buscando;
    private long _codCliente;
    private string? _cliente;
    private List<FiltranClienteDTO> _clientesEncontrados = new();
    private List<PreventaResumenWebDTO> _preventas = new();
    private readonly HashSet<long> _seleccion = new();

    // --- Pago ---
    private List<FormasPagoDTO> _formasPago = new();
    private Dictionary<string, decimal> _montos = new();
    private Dictionary<string, string?> _referencias = new();
    private Dictionary<string, string?> _numerosCheque = new();
    private Dictionary<string, int?> _idsBanco = new();
    /// <summary>Líneas adicionales de depósito/cheque (el cliente paga con más de uno).</summary>
    private List<PagoExtra> _extras = new();
    /// <summary>Fecha del depósito o cheque de la línea principal de cada forma (solo el recibo de crédito la pide).</summary>
    private Dictionary<string, DateTime?> _fechas = new();
    private decimal SumaExtras() => _extras.Where(x => x.Monto > 0).Sum(x => x.Monto);
    private bool EsCheque(string codigo) => _formasPago.Any(f => f.Codigo == codigo && f.Cheque);
    private decimal _aCobrar, _entregado, _cambio;
    private string? _claveLote;
    private bool _procesando;

    // --- Resultado ---
    private readonly List<FilaResultado> _resultados = new();

    // --- Modo "Facturas de crédito" (SANEAMIENTO Fase 8) ---
    private string _modo = "preventas";
    private CreditoClienteWebDTO? _credito;
    private List<FacturaCreditoWebDTO> _facturasCredito = new();
    /// <summary>La columna «Sucursal» solo sale si alguna factura del cliente es de una sucursal; con clientes sin sucursales no estorba.</summary>
    private bool HaySucursalesEnCredito => _facturasCredito.Any(f => !string.IsNullOrWhiteSpace(f.SucursalCliente));
    private readonly HashSet<long> _selCredito = new();
    private decimal _aCobrarCredito, _entregadoCredito;
    /// <summary>Descuento por pronto pago de cada factura de crédito (si es elegible) y las que el cajero decidió aplicar.</summary>
    private Dictionary<long, EvaluacionProntoPagoWebDTO> _prontoPago = new();
    private readonly HashSet<long> _aplicaPronto = new();

    private bool TodasSeleccionadas => _preventas.Count > 0 && _preventas.All(p => _seleccion.Contains(p.Id));

    private void CambiarModo(string modo)
    {
        _modo = modo;
        _resultados.Clear();
    }

    private void AlternarCredito(long id)
    {
        if (!_selCredito.Add(id)) { _selCredito.Remove(id); _aplicaPronto.Remove(id); }
        RecalcularCredito();
    }

    private void AlternarProntoPago(long id)
    {
        if (!_selCredito.Contains(id) || !_prontoPago.TryGetValue(id, out var pp) || !pp.Elegible) return;
        if (!_aplicaPronto.Add(id)) _aplicaPronto.Remove(id);
        RecalcularCredito();
    }

    /// <summary>Descuento por pronto pago de las facturas seleccionadas que lo aplican.</summary>
    private decimal DescuentoProntoPagoSeleccionado => _aplicaPronto.Where(_selCredito.Contains).Sum(id => _prontoPago.TryGetValue(id, out var pp) ? pp.Descuento : 0m);

    private void RecalcularCredito()
    {
        // Con pronto pago, la factura se cancela pagando su saldo menos el descuento.
        _aCobrarCredito = _facturasCredito.Where(f => _selCredito.Contains(f.IdVenta)).Sum(f => f.SaldoActual) - DescuentoProntoPagoSeleccionado;
        _entregadoCredito = _montos.Values.Sum() + SumaExtras();
    }

    /// <summary>Aplica el crédito a favor a la única factura seleccionada: el menor entre el crédito y el saldo de esa factura.</summary>
    private async Task AplicarCreditoAFavor()
    {
        if (_procesando || _credito is null || _selCredito.Count != 1) return;
        var factura = _facturasCredito.FirstOrDefault(f => _selCredito.Contains(f.IdVenta));
        if (factura is null) return;
        var monto = Math.Min(_credito.CreditoAFavor, factura.SaldoActual);
        if (!await Dialogos.ConfirmarAsync($"Aplicar {Formato.Importe(monto)} del crédito a favor a la factura {factura.NumFactura}? Se genera un recibo.", "Aplicar crédito a favor"))
            return;

        _procesando = true;
        try
        {
            var r = await Credito.AplicarCreditoAFavor(new AplicarCreditoAFavorWebDTO
            {
                ClaveIdempotencia = Guid.NewGuid().ToString("N"),
                IdCliente = _codCliente,
                IdVenta = factura.IdVenta,
                Usuario = Sesion.Usuario ?? UsuarioCajero?.Nombre ?? "",
            });
            var res = await Respuestas.DatoAsync(r, "aplicar el crédito a favor");
            if (!r.EsCorrecta || res is null) return;
            Dialogos.Exito($"Crédito aplicado: {Formato.Importe(res.MontoAplicado)}. Recibo N.º {res.NumeroRecibo}. Saldo de la factura {Formato.Importe(res.SaldoNuevoFactura)}; crédito restante {Formato.Importe(res.CreditoRestante)}.");
            _selCredito.Clear();
            await Buscar();
        }
        finally { _procesando = false; }
    }

    /// <summary>Devuelve en efectivo todo el crédito a favor del cliente, con salida de la caja abierta.</summary>
    private async Task DevolverCreditoAFavor()
    {
        if (_procesando || _credito is null || _credito.CreditoAFavor <= 0 || !Desbloqueado) return;
        if (!await Dialogos.ConfirmarAsync($"Devolver {Formato.Importe(_credito.CreditoAFavor)} en efectivo al cliente? Sale de la caja abierta.", "Devolver crédito a favor"))
            return;

        _procesando = true;
        try
        {
            var r = await Credito.DevolverCreditoAFavor(new DevolverCreditoAFavorWebDTO
            {
                ClaveIdempotencia = Guid.NewGuid().ToString("N"),
                IdCliente = _codCliente,
                IdApertura = NumApertura,
                IdSucursal = Sesion.IdSucursal,
                CedulaCajero = UsuarioCajero?.Nombre,
                Usuario = Sesion.Usuario ?? UsuarioCajero?.Nombre ?? "",
                Motivo = "Devolución desde Abono Cobrar",
            });
            var res = await Respuestas.DatoAsync(r, "devolver el crédito a favor");
            if (!r.EsCorrecta || res is null) return;
            Dialogos.Exito($"Se devolvieron {Formato.Importe(res.MontoDevuelto)} en efectivo.");
            await Buscar();
        }
        finally { _procesando = false; }
    }

    private async Task CobrarCredito()
    {
        if (_procesando || _selCredito.Count == 0 || _entregadoCredito <= 0) return;

        var formas = _formasPago
            .Where(f => f.Codigo is not null && _montos.TryGetValue(f.Codigo, out var m) && m > 0)
            .Select(f => new CobroCreditoFormaPagoWebDTO
            {
                CodigoFormaPago = f.Codigo!,
                MontoRecibido = _montos[f.Codigo!],
                // En un cheque la referencia es su número (el panel de pago lo captura solo en NumeroCheque).
                Referencia = f.Cheque && _numerosCheque.TryGetValue(f.Codigo!, out var ncRef) && !string.IsNullOrWhiteSpace(ncRef)
                    ? ncRef
                    : (_referencias.TryGetValue(f.Codigo!, out var rf) ? rf : null),
                NumeroCheque = _numerosCheque.TryGetValue(f.Codigo!, out var nc) ? nc : null,
                IdBanco = _idsBanco.TryGetValue(f.Codigo!, out var ib) ? ib : null,
                FechaPago = _fechas.TryGetValue(f.Codigo!, out var fp) ? fp : null,
            })
            .ToList();
        // Líneas adicionales de cualquier forma de pago: cada uno es una línea más del cobro, con su referencia y su banco.
        formas.AddRange(_extras.Where(x => x.Monto > 0).Select(x => new CobroCreditoFormaPagoWebDTO
        {
            CodigoFormaPago = x.Codigo,
            MontoRecibido = x.Monto,
            Referencia = EsCheque(x.Codigo) ? (x.NumeroCheque ?? x.Referencia) : x.Referencia,
            NumeroCheque = x.NumeroCheque,
            IdBanco = x.IdBanco,
            FechaPago = x.FechaPago,
        }));
        if (formas.Count == 0) { await Dialogos.ErrorAsync("Indique el monto de al menos una forma de pago."); return; }

        var descuentoPronto = DescuentoProntoPagoSeleccionado;
        var avisoPronto = descuentoPronto > 0
            ? $" Se aplica un descuento por pronto pago de {Formato.Importe(descuentoPronto)} y se genera la nota de crédito parcial a Hacienda."
            : "";
        if (!await Dialogos.ConfirmarAsync(
                $"Cobrar {Formato.Importe(_entregadoCredito)} y aplicarlo a {_selCredito.Count} factura(s) de crédito?{avisoPronto}", "Cobrar crédito"))
            return;

        _procesando = true;
        try
        {
            var comando = new CobroCreditoComandoWebDTO
            {
                ClaveIdempotencia = Guid.NewGuid().ToString("N"),
                IdCliente = _codCliente,
                IdApertura = NumApertura,
                IdSucursal = Sesion.IdSucursal,
                CedulaCajero = UsuarioCajero?.Nombre,
                Usuario = Sesion.Usuario ?? UsuarioCajero?.Nombre ?? "",
                Facturas = _selCredito.Select(id => new CobroCreditoFacturaWebDTO { IdVenta = id, AplicarProntoPago = _aplicaPronto.Contains(id) }).ToList(),
                FormasPago = formas,
                PermitirParcial = true,
            };

            var r = await Credito.Cobrar(comando);
            var res = await Respuestas.DatoAsync(r, "registrar el cobro de crédito");
            if (!r.EsCorrecta || res is null) return;

            Dialogos.Exito(res.PendienteConfirmacion
                ? $"Recibo N.º {res.NumeroRecibo} registrado. Las facturas quedarán canceladas al confirmar el depósito o cheque."
                : $"Cobro registrado. Recibo N.º {res.NumeroRecibo}. Aplicado {Formato.Importe(res.TotalAplicado)}" +
                  (res.Vuelto > 0 ? $", vuelto {Formato.Importe(res.Vuelto)}" : "") + ".");

            if (await Dialogos.ConfirmarAsync("¿Imprimir el recibo?", "Impresión"))
                await JS.InvokeVoidAsync("open", $"/documentos/recibo-cobro/{res.IdCobro}/pdf", "_blank");

            if (res.DescuentosProntoPago.Count > 0)
                Dialogos.Exito($"Descuento por pronto pago aplicado: {Formato.Importe(res.DescuentosProntoPago.Sum(d => d.Descuento))}. Nota de crédito generada: " +
                               string.Join(", ", res.DescuentosProntoPago.Select(d => "#" + d.IdDevolucion)) + ".");
            _selCredito.Clear();
            _aplicaPronto.Clear();
            foreach (var k in _montos.Keys.ToList()) _montos[k] = 0;
            _extras.Clear(); _fechas.Clear();
            await Buscar();
        }
        finally { _procesando = false; }
    }

    /// <summary>Un depósito, cheque u otro pago recibido, con lo que queda por repartir entre las preventas.</summary>
    private sealed class FuentePago(string codigo, decimal restante, string? referencia, string? numeroCheque, int? idBanco, DateTime? fechaPago = null)
    {
        public string Codigo { get; } = codigo;
        public DateTime? FechaPago { get; } = fechaPago;
        public decimal Restante { get; set; } = restante;
        public string? Referencia { get; } = referencia;
        public string? NumeroCheque { get; } = numeroCheque;
        public int? IdBanco { get; } = idBanco;
    }

    private sealed class FilaResultado
    {
        public long Id { get; init; }
        public string? NumFactura { get; init; }
        public bool Facturada { get; set; }
        public string? EstadoHacienda { get; set; }
        public string? Slug { get; init; }
        public string? Error { get; set; }
    }

    // ------------------------------------------------------------------ Desbloqueo

    private async Task AlDesbloquearCargar()
    {
        _monedas = (await Respuestas.DatoAsync(await Compras.Monedas(), "consultar las monedas"))?.ToList() ?? new();
        await InvokeAsync(StateHasChanged);
    }

    // ------------------------------------------------------------------ Buscar

    private async Task BuscarConEnter(KeyboardEventArgs e) { if (e.Key == "Enter") await Buscar(); }

    private async Task Buscar()
    {
        if (string.IsNullOrWhiteSpace(_textoCliente))
        {
            await Dialogos.ErrorAsync("Indique la cédula, el nombre o el nombre fantasía del cliente.");
            return;
        }

        _buscando = true;
        _clientesEncontrados = new();
        _preventas = new();
        _seleccion.Clear();
        _resultados.Clear();
        _cliente = null;
        _credito = null;
        _facturasCredito = new();
        _selCredito.Clear();
        _codCliente = 0;

        var texto = _textoCliente.Trim();
        if (EsCedula(texto))
        {
            var codigo = await Respuestas.DatoAsync(await Api.CodigoClientePorCedula(texto), "buscar el código del cliente");
            if (codigo == 0)
            {
                _buscando = false;
                await Dialogos.ErrorAsync($"No existe ningún cliente con la cédula {texto}.");
                return;
            }
            await CargarCliente(codigo, null);
            return;
        }

        if (texto.Length < 2)
        {
            _buscando = false;
            await Dialogos.ErrorAsync("Escriba al menos 2 letras del nombre o nombre fantasía.");
            return;
        }

        var clientes = await Respuestas.DatoAsync(await ClientesApi.Buscar(texto), "buscar clientes");
        var encontrados = (clientes ?? Array.Empty<FiltranClienteDTO>())
            .Where(c => !c.Anulado && !c.Fallecido)
            .Take(25)
            .ToList();
        if (encontrados.Count == 0)
        {
            _buscando = false;
            await Dialogos.ErrorAsync($"Ningún cliente coincide con «{texto}».");
            return;
        }
        if (encontrados.Count == 1)
        {
            await CargarCliente(encontrados[0].Identificacion, NombreVisible(encontrados[0]));
            return;
        }

        _clientesEncontrados = encontrados;
        _buscando = false;
    }

    private async Task ElegirCliente(FiltranClienteDTO cliente)
    {
        _clientesEncontrados = new();
        _buscando = true;
        await CargarCliente(cliente.Identificacion, NombreVisible(cliente));
    }

    private async Task CargarCliente(long codigo, string? nombre)
    {
        _codCliente = codigo;

        if (_modo == "preventas")
        {
            var lista = await Respuestas.DatoAsync(await Preventas.PreventasPendientes(_codCliente), "consultar las preventas pendientes");
            _preventas = (lista ?? new List<PreventaResumenWebDTO>()).ToList();
            _cliente = nombre ?? _preventas.FirstOrDefault()?.Cliente ?? $"Cliente {_codCliente}";
        }
        else
        {
            _credito = await Respuestas.DatoAsync(await Credito.Credito(_codCliente), "consultar el crédito del cliente");
            var facturas = await Respuestas.DatoAsync(await Credito.Facturas(_codCliente), "consultar las facturas de crédito");
            _facturasCredito = (facturas ?? new List<FacturaCreditoWebDTO>()).ToList();
            _prontoPago = ((await Respuestas.DatoAsync(await Credito.ProntoPago(_codCliente), "consultar el descuento por pronto pago")) ?? new List<EvaluacionProntoPagoWebDTO>())
                .ToDictionary(x => x.IdVenta);
            _aplicaPronto.Clear();
            _cliente = nombre ?? _credito?.Nombre ?? $"Cliente {_codCliente}";
        }

        _formasPago = (await Respuestas.DatoAsync(await Api.FormasPago(_codCliente), "consultar las formas de pago"))?.ToList() ?? new();
        // El saldo a favor se aplica a las facturas de crédito con su propio botón; como forma de pago es solo para el contado (preventas).
        if (_modo == "credito") _formasPago.RemoveAll(f => PreparacionPagoVenta.EsSaldoAFavor(f.Codigo));
        _montos.Clear();
        _referencias.Clear();
        _numerosCheque.Clear();
        _idsBanco.Clear();
        _extras.Clear(); _fechas.Clear();
        foreach (var f in _formasPago) if (f.Codigo is not null) _montos[f.Codigo] = 0;

        _buscando = false;
        Recalcular();
        RecalcularCredito();
    }

    private static bool EsCedula(string texto)
        => texto.All(c => char.IsDigit(c) || c is '-' or ' ');

    private static string NombreVisible(FiltranClienteDTO c)
        => string.IsNullOrWhiteSpace(c.NombreFantasia) ? (c.Nombre ?? "") : $"{c.Nombre} ({c.NombreFantasia})";

    // ------------------------------------------------------------------ Selección

    private void Alternar(long id)
    {
        if (!_seleccion.Add(id)) _seleccion.Remove(id);
        Recalcular();
    }

    private void AlternarTodas()
    {
        if (TodasSeleccionadas) _seleccion.Clear();
        else foreach (var p in _preventas) _seleccion.Add(p.Id);
        Recalcular();
    }

    private void Recalcular()
    {
        _aCobrar = CalculoDocumento.Redondear(_preventas.Where(p => _seleccion.Contains(p.Id)).Sum(p => (decimal)p.Total));
        _entregado = _montos.Values.Sum() + SumaExtras();
        var efectivo = _montos.TryGetValue(CodigoEfectivo, out var e) ? e : 0m;
        _cambio = efectivo > 0 && _entregado > _aCobrar ? _entregado - _aCobrar : 0m;
    }

    // ------------------------------------------------------------------ Cobrar

    private async Task CobrarYFacturar()
    {
        if (_procesando || _aCobrar <= 0 || _entregado < _aCobrar) return;

        var seleccionadas = _preventas.Where(p => _seleccion.Contains(p.Id)).OrderBy(p => p.Fecha).ToList();
        if (seleccionadas.Count == 0) return;

        if (!await Dialogos.ConfirmarAsync(
                $"Se cobrarán {seleccionadas.Count} preventa(s) por {Formato.Importe(_aCobrar)} y se facturarán. ¿Continuar?",
                "Cobrar y facturar"))
            return;

        _procesando = true;
        _resultados.Clear();
        // Clave de idempotencia por lote: reintentar el lote reutiliza la clave por
        // preventa, así una preventa ya cobrada no se vuelve a cobrar.
        _claveLote ??= Guid.NewGuid().ToString("N");

        // Reparto en cascada: cada forma de pago cubre las preventas por orden
        // de fecha hasta agotarse; la última preventa se lleva el remanente (y su vuelto).
        // Fuentes de pago en orden: por cada forma, su línea principal y luego sus líneas adicionales
        // (varios depósitos o cheques). Cada fuente conserva su propia referencia, número de cheque y banco.
        var fuentes = new List<FuentePago>();
        foreach (var f in _formasPago.Where(x => x.Codigo is not null))
        {
            var cod = f.Codigo!;
            if (_montos.TryGetValue(cod, out var principal) && principal > 0)
            {
                _numerosCheque.TryGetValue(cod, out var numPrincipal);
                _referencias.TryGetValue(cod, out var refPrincipal);
                _idsBanco.TryGetValue(cod, out var bancoPrincipal);
                fuentes.Add(new FuentePago(cod, principal,
                    f.Cheque && !string.IsNullOrWhiteSpace(numPrincipal) ? numPrincipal : refPrincipal, numPrincipal, bancoPrincipal,
                    _fechas.TryGetValue(cod, out var fechaPrincipal) ? fechaPrincipal : null));
            }
            foreach (var x in _extras.Where(e => e.Codigo == cod && e.Monto > 0))
                fuentes.Add(new FuentePago(cod, x.Monto, f.Cheque ? (x.NumeroCheque ?? x.Referencia) : x.Referencia, x.NumeroCheque, x.IdBanco, x.FechaPago));
        }

        for (var i = 0; i < seleccionadas.Count; i++)
        {
            var p = seleccionadas[i];
            var esUltima = i == seleccionadas.Count - 1;
            var totalDoc = CalculoDocumento.Redondear((decimal)p.Total);
            var fila = new FilaResultado { Id = p.Id, NumFactura = p.NumFactura, Slug = p.SlugImpresion };
            _resultados.Add(fila);

            // Reparto de lo recibido para ESTA preventa; la última se lleva todo lo que quede.
            var pagos = new List<SuvesaPosSitioAplicacion.DTOs.Fiscal.PagoPreventaContadoDTO>();
            var cubierto = 0m;
            foreach (var s in fuentes)
            {
                var disponible = s.Restante;
                if (disponible <= 0) continue;

                var falta = totalDoc - cubierto;
                var aplica = esUltima ? disponible : Math.Min(disponible, falta);
                if (aplica <= 0) continue;

                s.Restante -= aplica;
                cubierto += aplica;
                pagos.Add(new()
                {
                    FormaPago = s.Codigo,
                    Monto = aplica,
                    Referencia = s.Referencia,
                    NumeroCheque = s.NumeroCheque,
                    IdBanco = s.IdBanco,
                    FechaPago = s.FechaPago,
                });

                if (!esUltima && cubierto >= totalDoc) break;
            }

            if (pagos.Count == 0)
            {
                fila.Error = "Sin monto asignado.";
                continue;
            }

            // W5: una sola llamada idempotente — cobra, marca cobrada y factura la preventa.
            // La emisión a Hacienda la toma el worker (la señal se pulsa en el API).
            var comando = new SuvesaPosSitioAplicacion.DTOs.Fiscal.FacturarPreventaContadoComandoDTO
            {
                ClaveIdempotencia = $"{_claveLote}:{p.Id}",
                IdPreventa = p.Id,
                Usuario = Sesion.Usuario ?? UsuarioCajero?.Nombre ?? "",
                IdApertura = NumApertura,
                IdSucursal = Sesion.IdSucursal,
                CedulaCajero = UsuarioCajero?.Nombre,
                IdRutaComercial = p.IdRutaComercial,
                Pagos = pagos,
            };
            var res = await Respuestas.DatoAsync(await Comandos.FacturarPreventaContado(comando), "cobrar y facturar la preventa");
            if (res is null)
            {
                fila.Error = "No se pudo cobrar/facturar.";
                continue;
            }
            fila.Facturada = true;
            fila.EstadoHacienda = res.PagoPendienteConfirmacion
                ? "Pendiente de confirmar depósito/cheque"
                : res.EstadoFiscal == "NoAplica" ? "Interno (sin Hacienda)" : "En proceso (worker)";
        }

        _procesando = false;

        var ok = _resultados.Count(r => r.Facturada);
        if (ok == seleccionadas.Count) _claveLote = null; // lote completo: el próximo usa clave nueva
        if (ok > 0)
        {
            Dialogos.Exito($"{ok} preventa(s) cobrada(s) y facturada(s).");

            var imprimibles = _resultados.Where(r => r.Facturada && r.Slug is not null).ToList();
            if (imprimibles.Count > 0 && await Dialogos.ConfirmarAsync("¿Desea imprimir los documentos ahora?", "Impresión"))
            {
                foreach (var r in imprimibles)
                    await JS.InvokeVoidAsync("open", $"/documentos/{r.Slug}/{r.Id}/pdf", "_blank");
            }
        }

        await Buscar(); // refresca la lista (las cobradas ya no son preventa)
    }

    private void Limpiar()
    {
        _textoCliente = string.Empty;
        _codCliente = 0;
        _cliente = null;
        _clientesEncontrados = new();
        _preventas = new();
        _seleccion.Clear();
        _formasPago = new();
        _montos.Clear();
        _referencias.Clear();
        _numerosCheque.Clear();
        _idsBanco.Clear();
        _extras.Clear(); _fechas.Clear();
        _resultados.Clear();
        _aCobrar = _entregado = _cambio = 0;
        _claveLote = null;
    }
}
