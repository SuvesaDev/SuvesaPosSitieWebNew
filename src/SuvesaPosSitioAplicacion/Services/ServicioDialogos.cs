using Havit.Blazor.Components.Web;
using Havit.Blazor.Components.Web.Bootstrap;
using Microsoft.JSInterop;

namespace SuvesaPosSitioAplicacion.Services;

/// <inheritdoc cref="IServicioDialogos" />
public sealed class ServicioDialogos : IServicioDialogos
{
    private readonly IHxMessageBoxService _cajas;
    private readonly IHxMessengerService _avisos;
    private readonly IJSRuntime _js;
    private IJSObjectReference? _modulo;

    public ServicioDialogos(IHxMessageBoxService cajas, IHxMessengerService avisos, IJSRuntime js)
    {
        _cajas = cajas;
        _avisos = avisos;
        _js = js;
    }

    /// <summary>
    /// Muestra un mensaje sin cerrar el formulario modal que haya debajo (Havit cierra el modal previo al abrir otro;
    /// ver tema.js, UAT F-13). Si el JS no esta disponible (prerender, circuito caido) el mensaje se muestra igual.
    /// </summary>
    private async Task<MessageBoxButtons> MostrarAsync(MessageBoxRequest peticion)
    {
        var protegido = await IntentarJsAsync("modalesAntesDeMensaje");
        try
        {
            return await _cajas.ShowAsync(peticion);
        }
        finally
        {
            if (protegido) await IntentarJsAsync("modalesDespuesDeMensaje");
        }
    }

    private async Task<bool> IntentarJsAsync(string funcion)
    {
        try
        {
            _modulo ??= await _js.InvokeAsync<IJSObjectReference>("import", "./js/tema.js");
            await _modulo.InvokeVoidAsync(funcion);
            return true;
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or JSDisconnectedException or TaskCanceledException)
        {
            return false;
        }
    }

    public async Task<bool> ConfirmarAsync(string mensaje, string? titulo = null, string? textoConfirmar = null)
    {
        // Con texto propio hace falta el boton Custom; sin el, basta Si/No.
        var conTextoPropio = !string.IsNullOrWhiteSpace(textoConfirmar);

        var r = await MostrarAsync(new MessageBoxRequest
        {
            Title = titulo ?? "Confirmar",
            Text = mensaje,
            Buttons = conTextoPropio ? MessageBoxButtons.CustomCancel : MessageBoxButtons.YesNo,
            CustomButtonText = textoConfirmar,
            PrimaryButton = conTextoPropio ? MessageBoxButtons.Custom : MessageBoxButtons.Yes
        });

        return r == (conTextoPropio ? MessageBoxButtons.Custom : MessageBoxButtons.Yes);
    }

    public async Task<bool> ConfirmarPeligroAsync(string mensaje, string? titulo = null)
    {
        var r = await MostrarAsync(new MessageBoxRequest
        {
            Title = titulo ?? "Confirmar",
            Text = mensaje,
            Buttons = MessageBoxButtons.CustomCancel,
            CustomButtonText = "Si, continuar",
            // Cancelar es lo primario: destruir datos no debe ser el camino facil.
            PrimaryButton = MessageBoxButtons.Cancel
        });

        return r == MessageBoxButtons.Custom;
    }

    public Task InformarAsync(string mensaje, string? titulo = null)
        => MostrarAsync(new MessageBoxRequest
        {
            Title = titulo ?? "Aviso",
            Text = mensaje,
            Buttons = MessageBoxButtons.Ok
        });

    public Task ErrorAsync(string mensaje, string? titulo = null)
        => MostrarAsync(new MessageBoxRequest
        {
            Title = titulo ?? "Error",
            Text = mensaje,
            Buttons = MessageBoxButtons.Ok
        });

    public void Exito(string mensaje, string? titulo = null)
        => _avisos.AddInformation(titulo ?? "Listo", mensaje);

    public void Advertencia(string mensaje, string? titulo = null)
        => _avisos.AddWarning(titulo ?? "Atencion", mensaje);

    public void ErrorBreve(string mensaje, string? titulo = null)
        => _avisos.AddError(titulo ?? "Error", mensaje);
}
