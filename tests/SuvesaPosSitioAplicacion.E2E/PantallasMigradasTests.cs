using Microsoft.Playwright;
using Xunit.Abstractions;

namespace SuvesaPosSitioAplicacion.E2E;

/// <summary>
/// Cada pantalla migrada se abre, consulta al API y se pinta sin errores.
///
/// Es la parte de la "definicion de hecho" que faltaba: hasta ahora las pantallas se
/// daban por buenas porque compilaban, y compilar no dice nada sobre si el endpoint
/// responde lo que se espera. Una prueba por pantalla seria mucho ruido; una
/// parametrizada cubre lo mismo y crece anadiendo una linea.
/// </summary>
[Collection(ColeccionE2E.Nombre)]
[Trait("Categoria", "RequiereCredenciales")]
public class PantallasMigradasTests
{
    private readonly AplicacionEnPruebas _app;
    private readonly NavegadorEnPruebas _navegador;
    private readonly ITestOutputHelper _salida;

    public PantallasMigradasTests(
        AplicacionEnPruebas app, NavegadorEnPruebas navegador, ITestOutputHelper salida)
    {
        _app = app;
        _navegador = navegador;
        _salida = salida;
    }

    public static TheoryData<string, string> Pantallas() => new()
    {
        { "/", "Inicio" },
        { "/initial/inventory", "Inventarios" },
        { "/initial/customers", "Clientes" },
        { "/buys/buy", "Compra" },
        { "/initial/billing", "Facturación" },
        { "/buys/providers", "Proveedores" },
        { "/parameters/bank", "Bancos" },
        { "/sales/budgets/proforma", "Proformas o Cotización" },
        { "/sales/collect", "Abono Cobrar" },
        { "/initial/downPayment", "Entrega a Cuenta" },
        { "/initial/charge", "Cobrar" },
        { "/buys/countswihoutpay", "Cuentas por pagar" },
        { "/buys/purchasereturns", "Devoluciones compra" },
        { "/buys/purchaseorder", "Orden de compra manual" },
        { "/sales/budgets/seguimiento", "Seguimiento Cotizaciones" },
        { "/moduloReportes", "Reportes" },
        { "/moduloReportes/panel-ejecutivo", "Panel ejecutivo" },
        { "/moduloReportes/ventas", "Ventas" },
        { "/moduloReportes/ventas-detalle", "Ventas detalladas" },
        { "/moduloReportes/ventas-horas", "Ventas entre horas" },
        { "/moduloReportes/clientes", "Clientes y comportamiento" },
        { "/moduloReportes/rentabilidad", "Rentabilidad comercial" },
        { "/moduloReportes/ventas-compras", "Ventas vs. compras" },
        { "/moduloReportes/cuentas-por-cobrar", "Cuentas por cobrar" },
        { "/moduloReportes/recuperacion-cxc", "Recuperación de cartera" },
        { "/moduloReportes/recibos-cobro", "Recibos de cobro" },
        { "/moduloReportes/cabys", "Cumplimiento CABYS" },
        { "/moduloReportes/apartados", "Apartados y préstamos" },
        { "/moduloReportes/kpi-rutas", "KPI por ruta" },
        { "/moduloReportes/comisiones", "Comisiones" },
        { "/moduloReportes/caja", "Movimientos de caja" },
        { "/moduloReportes/arqueos-cierres", "Arqueos y cierres" },
        { "/moduloReportes/depositos", "Depósitos y cheques" },
        { "/moduloReportes/compras", "Compras y devoluciones" },
        { "/moduloReportes/gastos", "Gastos" },
        { "/moduloReportes/cuentas-por-pagar", "Cuentas por pagar" },
        { "/moduloReportes/inventario", "Existencias y lotes" },
        { "/moduloReportes/inventario-abc", "ABC y Pareto" },
        { "/moduloReportes/rotacion-inventario", "Rotación y reorden" },
        { "/moduloReportes/bonificaciones", "Bonificaciones y regalías" },
        { "/moduloReportes/mermas", "Mermas" },
        { "/moduloReportes/lotes", "Vencimiento de lotes" },
        { "/moduloReportes/trazabilidad", "Trazabilidad por lotes" },
        { "/moduloReportes/empaquetado", "Empaquetado y maquila" },
        { "/moduloReportes/auditoria", "Auditoría" },
        { "/initial/documents", "Bandeja de documentos" },
        { "/initial/consultAlbaranes", "Consulta Albaranes" },
        { "/initial/repayment", "Devoluciones" },
        { "/sales/repayment", "Devoluciones" },
        { "/buys/consignment/following", "Seguimiento de Consignaciones" },
        { "/consignment/dashboard", "Tablero de Consignación" },
        { "/consignment/tickets", "Boletas de Consignación" },
        { "/initial/cash/deposits/consultdeposits", "Consulta Depósitos" },
        { "/parameters/family", "Familias" },
        { "/parameters/category", "Categorias" },
        { "/parameters/presentations", "Presentaciones" },
        { "/parameters/users", "Usuarios" },
        { "/parameters/role", "Roles" },
        { "/parameters/branch", "Surcursales" },
        { "/parameters/settings", "Configuración" },
        { "/buys/orders/checkorders", "Consultar Pedidos" },
        { "/utilities/magitemslist", "Lista articulos MAG" },
        { "/moduloInventario", "Módulo Inventario" },
        { "/bodega/cola", "Cola de alistamiento" },
        { "/bodega/empaque", "Empaque" },
        { "/bodega/despacho", "Despacho" },
        { "/bodega/rutas", "Rutas de entrega" }
    };

    [HechoConCredencialesTheory]
    [MemberData(nameof(Pantallas))]
    public async Task SeAbreSinErrores(string ruta, string textoEsperado)
    {
        var pagina = await EntrarAsync();

        var errores = new List<string>();
        pagina.Console += (_, m) =>
        {
            if (m.Type == "error")
            {
                errores.Add(m.Text);
            }
        };

        await pagina.GotoAsync(ruta);

        // Por rol y nombre accesible. Con texto suelto casaba con el <strong> del
        // aviso de "solo escritorio", que vive en el DOM oculto, y la prueba fallaba
        // con la pantalla perfectamente pintada.
        await Assertions.Expect(
            pagina.GetByRole(AriaRole.Heading, new() { Name = textoEsperado, Exact = true }))
            .ToBeVisibleAsync(new() { Timeout = 30_000 });

        // Que consultar al API no reviente: el manejador convierte cualquier fallo
        // en un alert-danger, asi que su ausencia es la senal de que fue bien.
        await pagina.WaitForTimeoutAsync(1500);

        var fallos = pagina.Locator(".alert-danger");

        if (await fallos.CountAsync() > 0)
        {
            _salida.WriteLine($"{ruta}: {await fallos.First.InnerTextAsync()}");
        }

        Assert.Equal(0, await fallos.CountAsync());
        Assert.True(errores.Count == 0, string.Join("\n", errores));
    }

    private async Task<IPage> EntrarAsync()
    {
        var ctx = await _navegador.ContextoNuevoAsync(_app.Url);
        var p = await ctx.NewPageAsync();

        await p.GotoAsync("/cuenta/ingresar");
        await p.GetByLabel("Usuario").FillAsync(CredencialesPrueba.Usuario!);
        await p.GetByLabel("Contraseña").FillAsync(CredencialesPrueba.Password!);
        // El rediseño del login (commit "Mejoras en diseño Web") cambio el texto del
        // boton de "Ingresar" a "Iniciar sesión"; esta prueba se habia quedado con el
        // texto viejo y por eso fallaba el 100% de las pantallas (nunca pasaba del login).
        await p.GetByRole(AriaRole.Button, new() { Name = "Iniciar sesión" }).ClickAsync();
        await p.WaitForURLAsync("**/cuenta/sucursal", new() { Timeout = 60_000 });

        var opciones = p.Locator("select option");
        await Assertions.Expect(opciones.Nth(1)).ToBeAttachedAsync(new() { Timeout = 60_000 });
        await p.Locator("select").SelectOptionAsync((await opciones.Nth(1).GetAttributeAsync("value"))!);
        // Mismo motivo que arriba: el boton de esta pantalla paso de "Ingresar" a
        // "Continuar" en otro rediseño y la prueba se quedo con el texto viejo.
        await p.GetByRole(AriaRole.Button, new() { Name = "Continuar" }).ClickAsync();

        await p.WaitForURLAsync(u => !u.Contains("/cuenta/"), new() { Timeout = 60_000 });
        await Assertions.Expect(p.GetByRole(AriaRole.Button, new() { Name = "Salir" }))
            .ToBeVisibleAsync(new() { Timeout = 60_000 });

        return p;
    }
}
