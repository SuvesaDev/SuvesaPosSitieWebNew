namespace SuvesaPosSitioAplicacion.DTOs.Caja;

public sealed class InstrumentoConfirmacionWebDTO
{
    public long Id { get; set; }
    public string Tipo { get; set; } = "Deposito";
    public string Estado { get; set; } = "PendienteConfirmacion";
    public decimal Monto { get; set; }
    public string Referencia { get; set; } = "";
    public string? NumeroCheque { get; set; }
    public int? IdBanco { get; set; }
    public long? NumApertura { get; set; }
    public string Responsable { get; set; } = "";
    public DateTime FechaCaptura { get; set; }
    public DateTime FechaAlertaUtc { get; set; }
    public DateTime FechaLimiteUtc { get; set; }
    public string? Motivo { get; set; }
    public int? IdCuentaBancaria { get; set; }
    /// <summary>Número del depósito que emitió el banco; se captura al confirmar.</summary>
    public string? NumeroDepositoBanco { get; set; }
    /// <summary>Fecha de la boleta del banco; se captura al confirmar.</summary>
    public DateTime? FechaDepositoBanco { get; set; }
    /// <summary>Recibo de cobro del pago, para abrir su PDF. null si el pago no viene de un recibo.</summary>
    public long? IdCobro { get; set; }
    public List<InstrumentoAplicacionWebDTO> Aplicaciones { get; set; } = new();
    public List<InstrumentoEventoWebDTO> Eventos { get; set; } = new();
}

public sealed class InstrumentoAplicacionWebDTO
{
    public long IdVenta { get; set; }
    public decimal Monto { get; set; }
    public long? NumFactura { get; set; }
    /// <summary>factura-electronica o tiquete-electronico: el tipo de PDF que corresponde.</summary>
    public string? SlugDocumento { get; set; }
}

public sealed class InstrumentoEventoWebDTO
{
    public string EstadoAnterior { get; set; } = "";
    public string EstadoNuevo { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string? Motivo { get; set; }
    public DateTime FechaUtc { get; set; }
}

public sealed class FiltroInstrumentosConfirmacionWebDTO { public string? Estado { get; set; } public string? Tipo { get; set; } public long? NumApertura { get; set; } }
public sealed class CambioEstadoInstrumentoWebDTO
{
    public string Estado { get; set; } = "";
    public string? Motivo { get; set; }
    public string? Evidencia { get; set; }
    /// <summary>Obligatorio al confirmar un depósito.</summary>
    public string? NumeroDepositoBanco { get; set; }
    /// <summary>Obligatorio al confirmar un depósito.</summary>
    public DateTime? FechaDepositoBanco { get; set; }
}
public sealed class ResumenInstrumentosCajaWebDTO { public decimal Confirmados { get; set; } public decimal Pendientes { get; set; } public decimal NoConfirmados { get; set; } public decimal ChequesPendientes { get; set; } public bool TienePendientes { get; set; } }
