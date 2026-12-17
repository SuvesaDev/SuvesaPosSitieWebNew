using SuvesaPosSitioAplicacion.Models;

namespace SuvesaPosSitioAplicacion.Class;

/// <summary>
/// Menu lateral del sistema. Base portada de SidebarData.jsx del sistema actual y
/// despues reorganizada, y luego podada de las entradas que nunca se implementaron
/// (no tenian pantalla ni funcion): 12 raices y 77 nodos. Los titulos se conservan
/// literalmente porque, junto con el Codigo, son la llave contra la que casan los
/// permisos.
///
/// Reorganizacion respecto a React: modulo nuevo "Catálogos" con los catalogos de
/// mantenimiento que estaban sueltos en "Parametros"; "Caja" (antes bajo "Inicio") y
/// "Presupuestos" (antes bajo "Ventas") promovidos a modulo propio con sus funciones.
///
/// Los Codigo se regeneran con tools/anotar_codigos_menu.py y deben casar con la
/// semilla del API (tools/generar_semilla_seguridad.py, mismo algoritmo de slug).
/// Si se toca este arbol, correr los dos scripts.
/// </summary>
public static partial class MenuSeePos
{
    public static readonly IReadOnlyList<ItemMenu> Items = new ItemMenu[]
    {
        new ItemMenu
        {
            Titulo = "Inicio",
            Codigo = "INICIO",
            Ruta = "/initial",
            Icono = "bi-house-door-fill",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Clientes",
                    Codigo = "INICIO.CLIENTES",
                    Ruta = "/initial/customers",
                },
                new ItemMenu
                {
                    Titulo = "Inventarios",
                    Codigo = "INICIO.INVENTARIOS",
                    Ruta = "/initial/inventory",
                },
                new ItemMenu
                {
                    Titulo = "Facturación",
                    Codigo = "INICIO.FACTURACION",
                    Ruta = "/initial/billing",
                },
                new ItemMenu
                {
                    // Bandeja unificada (BANDEJA_DOCUMENTOS_WEB.md): fusiona la antigua
                    // "Documentos Emitidos" y "Bandeja Fiscal V4.4". Conserva el código
                    // y la ruta de Documentos Emitidos para no perder permisos.
                    Titulo = "Bandeja de documentos",
                    Codigo = "INICIO.BANDEJA_DE_DOCUMENTOS",
                    Ruta = "/initial/documents",
                },
                new ItemMenu
                {
                    // MOTOR_CORREO_COMPROBANTES_WEB.md §4.
                    Titulo = "Envíos de correo",
                    Codigo = "INICIO.ENVIOS_DE_CORREO",
                    Ruta = "/initial/mail-outbox",
                },
                new ItemMenu
                {
                    // MOTOR_CORREO_COMPROBANTES_WEB.md §5 — alertas del administrador.
                    Titulo = "Alertas",
                    Codigo = "INICIO.ALERTAS",
                    Ruta = "/initial/alerts",
                }
            }
        },
        new ItemMenu
        {
            // Antes colgaba de "Inicio". Promovido a modulo propio (a peticion del
            // usuario): sale del menu de Inicio pero conserva sus funciones.
            Titulo = "Caja",
            Codigo = "CAJA",
            Ruta = "/initial/cash/closecash",
            Icono = "bi-cash-stack",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Apertura Caja",
                    Codigo = "CAJA.APERTURA_CAJA",
                    Ruta = "/initial/cash/opencash",
                },
                new ItemMenu
                {
                    Titulo = "Arqueo Caja",
                    Codigo = "CAJA.ARQUEO_CAJA",
                    Ruta = "/initial/cash/arqueocash",
                },
                new ItemMenu
                {
                    // Solo lectura, para supervisores y administradores: cada cajero ve únicamente
                    // el arqueo de su propia caja en "Arqueo Caja"; este permiso muestra los de todos.
                    Titulo = "Consulta de Arqueos",
                    Codigo = "CAJA.CONSULTA_DE_ARQUEOS",
                    Ruta = "/initial/cash/arqueoconsulta",
                },
                new ItemMenu
                {
                    // El "Cierre Caja" legado (/initial/cash/closecash, lee OpcionesDePagos)
                    // fue reemplazado por "Conciliación de caja", que cierra desde el mayor
                    // de caja (MovimientoCaja) — la fuente única tras la Fase 3. La pantalla
                    // legada sigue accesible por ruta directa para consultas históricas,
                    // pero sale del menú (docs PLAN_COBRO_CONTADO_FASE3.md, paso 6).
                    Titulo = "Conciliación de caja",
                    Codigo = "CAJA.CONCILIACION_DE_CAJA",
                    Ruta = "/initial/cash/reconciliation",
                },
                new ItemMenu
                {
                    // Antes bajo "Inicio"; movidas aquí a petición del usuario.
                    Titulo = "Cobrar",
                    Codigo = "CAJA.COBRAR",
                    Ruta = "/initial/charge",
                },
                new ItemMenu
                {
                    Titulo = "Depósitos",
                    Codigo = "CAJA.DEPOSITOS",
                    Ruta = "/initial/cash/deposits",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Pre Depósito",
                            Codigo = "CAJA.DEPOSITOS.PRE_DEPOSITO",
                            Ruta = "/initial/cash/deposits/predeposits",
                        },
                        new ItemMenu
                        {
                            Titulo = "Generar Depósito",
                            Codigo = "CAJA.DEPOSITOS.GENERAR_DEPOSITO",
                            Ruta = "/initial/cash/deposits/generatedeposits",
                        },
                        new ItemMenu
                        {
                            Titulo = "Consulta Depósitos",
                            Codigo = "CAJA.DEPOSITOS.CONSULTA_DEPOSITOS",
                            Ruta = "/initial/cash/deposits/consultdeposits",
                        }
                    }
                }
            }
        },
        new ItemMenu
        {
            Titulo = "Compras",
            Codigo = "COMPRAS",
            Ruta = "/buys",
            Icono = "bi-cart-fill",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Compra",
                    Codigo = "COMPRAS.COMPRA",
                    Ruta = "/buys/buy",
                },
                new ItemMenu
                {
                    Titulo = "Proveedores",
                    Codigo = "COMPRAS.PROVEEDORES",
                    Ruta = "/buys/providers",
                },
                new ItemMenu
                {
                    Titulo = "Documentos aceptados",
                    Codigo = "COMPRAS.DOCUMENTOS_ACEPTADOS",
                    Ruta = "/buys/received-messages",
                },
                new ItemMenu
                {
                    Titulo = "Cuentas por pagar",
                    Codigo = "COMPRAS.CUENTAS_POR_PAGAR",
                    Ruta = "/buys/countswihoutpay",
                },
                new ItemMenu
                {
                    Titulo = "Pedidos",
                    Codigo = "COMPRAS.PEDIDOS",
                    Ruta = "/buys/orders/warehouseorders",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Consultar Pedidos",
                            Codigo = "COMPRAS.PEDIDOS.CONSULTAR_PEDIDOS",
                            Ruta = "/buys/orders/checkorders",
                        }
                    }
                },
                new ItemMenu
                {
                    Titulo = "Toma",
                    Codigo = "COMPRAS.TOMA",
                    Ruta = "/buys/physical-count",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Pretoma",
                            Codigo = "COMPRAS.TOMA.PRETOMA",
                            Ruta = "/buys/physical-precount",
                        },
                        new ItemMenu
                        {
                            // La pantalla (TomaFisica.razor) se gatea con COMPRAS.TOMA.TOMA_FISICA;
                            // el item vive bajo el grupo "Toma" para que se lea Toma > Toma Física.
                            Titulo = "Toma Física",
                            Codigo = "COMPRAS.TOMA.TOMA_FISICA",
                            Ruta = "/buys/physical-count",
                        }
                    }
                },
                new ItemMenu
                {
                    Titulo = "Traslado entre bodegas",
                    Codigo = "COMPRAS.TRASLADO_ENTRE_BODEGAS",
                    Ruta = "/buys/warehouse-transfer",
                },
                new ItemMenu
                {
                    Titulo = "Orden de compra manual",
                    Codigo = "COMPRAS.ORDEN_DE_COMPRA_MANUAL",
                    Ruta = "/buys/purchaseorder",
                },
                new ItemMenu
                {
                    Titulo = "Importaciones",
                    Codigo = "COMPRAS.IMPORTACIONES",
                    Ruta = "/buys/importationsbox",
                },
                new ItemMenu
                {
                    Titulo = "Devoluciones compra",
                    Codigo = "COMPRAS.DEVOLUCIONES_COMPRA",
                    Ruta = "/buys/purchasereturns",
                },
                new ItemMenu
                {
                    Titulo = "Abono Pagar",
                    Codigo = "COMPRAS.ABONO_PAGAR",
                    Ruta = "/buys/pay",
                },
                new ItemMenu
                {
                    // SANEAMIENTO Fase 8.5 — consulta e impresión de recibos de pago.
                    Titulo = "Recibos de pago",
                    Codigo = "COMPRAS.RECIBOS_DE_PAGO",
                    Ruta = "/buys/payment-receipts",
                }
            }
        },
        new ItemMenu
        {
            // Modulo propio (a peticion del usuario): la Calculadora de Produccion y
            // la Bitacora salen de "Inicio" a su propio modulo. Va debajo de Compras
            // (a peticion del usuario).
            Titulo = "Producción",
            Codigo = "PRODUCCION",
            Ruta = "/production/calculator",
            Icono = "bi-hammer",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Calculadora",
                    Codigo = "PRODUCCION.CALCULADORA",
                    Ruta = "/production/calculator",
                },
                new ItemMenu
                {
                    Titulo = "Bitácora",
                    Codigo = "PRODUCCION.BITACORA",
                    Ruta = "/production/log",
                }
            }
        },
        new ItemMenu
        {
            Titulo = "Bodega",
            Codigo = "BODEGA",
            Ruta = "/bodega/cola",
            Icono = "bi-box-seam",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Cola de alistamiento",
                    Codigo = "BODEGA.COLA_DE_ALISTAMIENTO",
                    Ruta = "/bodega/cola",
                },
                new ItemMenu
                {
                    Titulo = "Recibo de mercadería",
                    Codigo = "BODEGA.RECIBO_DE_MERCADERIA",
                    Ruta = "/bodega/recibo",
                },
                new ItemMenu
                {
                    Titulo = "Empaque",
                    Codigo = "BODEGA.EMPAQUE",
                    Ruta = "/bodega/empaque",
                },
                new ItemMenu
                {
                    Titulo = "Despacho",
                    Codigo = "BODEGA.DESPACHO",
                    Ruta = "/bodega/despacho",
                },
                new ItemMenu
                {
                    Titulo = "Rutas de entrega",
                    Codigo = "BODEGA.RUTAS_DE_ENTREGA",
                    Ruta = "/bodega/rutas",
                }
            }
        },
        new ItemMenu
        {
            // ANADIDO, no viene de SidebarData.jsx.
            //
            // Las tres rutas existen en el enrutador de React pero el menu actual no
            // tenia ninguna entrada que llevara a ellas, asi que eran inalcanzables
            // desde la barra lateral. El API si concede permiso "Consignacion".
            //
            // Va bajo Compras porque ahi viven sus rutas. El API lo declara bajo
            // "Inicio", pero eso no afecta al filtrado: los permisos casan por el
            // titulo de la PANTALLA, no por el del menu.
            Titulo = "Consignación",
            Codigo = "CONSIGNACION",
            Hijos = new ItemMenu[]
            {
                // Modelo de bodega de consignación por cliente (CONSIGNACION_WEB.md).
                // El flujo viejo (Registro/Seguimiento sobre ConsignacionController) se
                // retiró junto con sus endpoints en el API (§8).
                new ItemMenu
                {
                    // Existía como pantalla huérfana (Codigo="CONSIGNACION.TABLERO" ya
                    // escrito a mano en Tablero.razor, sin nodo de menú ni permiso
                    // gobernado) — ver docs/PLAN_MODULO_REPORTES_ERP_WEB.md, bug #6.
                    Titulo = "Tablero",
                    Codigo = "CONSIGNACION.TABLERO",
                    Ruta = "/consignment/dashboard",
                },
                new ItemMenu
                {
                    Titulo = "Bodegas de Consignación",
                    Codigo = "CONSIGNACION.BODEGAS_DE_CONSIGNACION",
                    Ruta = "/consignment/warehouses",
                },
                new ItemMenu
                {
                    Titulo = "Ajuste de Bodega de Consignación",
                    Codigo = "CONSIGNACION.AJUSTE_DE_BODEGA_DE_CONSIGNACION",
                    Ruta = "/consignment/adjust",
                },
                new ItemMenu
                {
                    Titulo = "Boletas de Consignación",
                    Codigo = "CONSIGNACION.BOLETAS_DE_CONSIGNACION",
                    Ruta = "/consignment/tickets",
                },
                new ItemMenu
                {
                    Titulo = "Inventario Físico de Consignación",
                    Codigo = "CONSIGNACION.INVENTARIO_FISICO_DE_CONSIGNACION",
                    Ruta = "/consignment/count",
                },
                new ItemMenu
                {
                    Titulo = "Kardex de Consignación",
                    Codigo = "CONSIGNACION.KARDEX_DE_CONSIGNACION",
                    Ruta = "/consignment/ledger",
                },
                new ItemMenu
                {
                    Titulo = "Facturacion de Consignaciones",
                    Codigo = "CONSIGNACION.FACTURACION_DE_CONSIGNACIONES",
                    Ruta = "/consignment/prebill",
                },
                new ItemMenu
                {
                    Titulo = "Estados de Consignación",
                    Codigo = "CONSIGNACION.ESTADOS_DE_CONSIGNACION",
                    Ruta = "/consignment/settlements",
                }
            }
        },
        new ItemMenu
        {
            Titulo = "Ventas",
            Codigo = "VENTAS",
            Ruta = "/sales",
            Icono = "bi-receipt",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Facturación",
                    Codigo = "VENTAS.FACTURACION",
                    // Misma pantalla funcional de Inicio → Facturación.
                    Ruta = "/initial/billing",
                },
                new ItemMenu
                {
                    Titulo = "Abono Cobrar",
                    Codigo = "VENTAS.ABONO_COBRAR",
                    Ruta = "/sales/collect",
                },
                new ItemMenu
                {
                    // SANEAMIENTO Fase 8.2 — consulta de recibos emitidos y comprobantes rechazados.
                    Titulo = "Recibos y fallidas",
                    Codigo = "VENTAS.RECIBOS_Y_FALLIDAS",
                    Ruta = "/sales/receipts",
                },
                new ItemMenu
                {
                    // SANEAMIENTO Fase 8.3 — series de emisión aplicables por ámbito y modalidad.
                    Titulo = "Perfiles de emisión",
                    Codigo = "VENTAS.PERFILES_DE_EMISION",
                    Ruta = "/sales/emission-profiles",
                },
                new ItemMenu
                {
                    Titulo = "Comisiones",
                    Codigo = "VENTAS.COMISIONES",
                    Ruta = "/sales/commissions",
                },
                new ItemMenu
                {
                    // Constancia de entrega de facturas al cliente para su trámite interno de pago.
                    Titulo = "Trámite de cobro",
                    Codigo = "VENTAS.TRAMITE_DE_COBRO",
                    Ruta = "/sales/collection-process",
                },
                new ItemMenu
                {
                    Titulo = "Devoluciones",
                    Codigo = "VENTAS.DEVOLUCIONES",
                    Ruta = "/sales/repayment",
                },
                new ItemMenu
                {
                    // Nota de crédito electrónica (referencia 09, sin inventario) contra un comprobante del sistema anterior o una venta interna.
                    // Solo administradores: la función se concede únicamente a roles de administración.
                    Titulo = "Nota de crédito externa",
                    Codigo = "VENTAS.NOTA_DE_CREDITO_EXTERNA",
                    Ruta = "/sales/external-credit-note",
                }
            }
        },
        new ItemMenu
        {
            // Antes colgaba de "Ventas". Promovido a modulo propio (a peticion del
            // usuario): sale del menu de Ventas pero conserva sus funciones.
            Titulo = "Presupuestos",
            Codigo = "PRESUPUESTOS",
            Ruta = "/sales/budgets/proforma",
            Icono = "bi-file-earmark-text",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Proformas o Cotización",
                    Codigo = "PRESUPUESTOS.PROFORMAS_O_COTIZACION",
                    Ruta = "/sales/budgets/proforma",
                },
                new ItemMenu
                {
                    Titulo = "Seguimiento Cotizaciones",
                    Codigo = "PRESUPUESTOS.SEGUIMIENTO_COTIZACIONES",
                    Ruta = "/sales/budgets/seguimiento",
                }
            }
        },
        new ItemMenu
        {
            Titulo = "Parametros",
            Codigo = "PARAMETROS",
            Ruta = "/parameters",
            Icono = "bi-gear-fill",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Catálogos",
                    Codigo = "CATALOGOS",
                    Ruta = "/parameters",
                    Icono = "bi-collection",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Bancos",
                            Codigo = "CATALOGOS.BANCOS",
                            Ruta = "/parameters/bank",
                        },
                        new ItemMenu
                        {
                            Titulo = "Configuración de Plazos",
                            Codigo = "CATALOGOS.CONFIGURACION_DE_PLAZOS",
                            Ruta = "/parameters/payment-terms",
                        },
                        new ItemMenu
                        {
                            Titulo = "Denominaciones de Moneda",
                            Codigo = "CATALOGOS.DENOMINACIONES_DE_MONEDA",
                            Ruta = "/parameters/currency-denominations",
                        },
                        new ItemMenu
                        {
                            Titulo = "Familias",
                            Codigo = "CATALOGOS.FAMILIAS",
                            Ruta = "/parameters/family",
                        },
                        new ItemMenu
                        {
                            Titulo = "Formas de Pago",
                            Codigo = "CATALOGOS.FORMAS_DE_PAGO",
                            Ruta = "/parameters/payment-methods",
                        },
                        new ItemMenu
                        {
                            Titulo = "Geografía Fiscal",
                            Codigo = "CATALOGOS.GEOGRAFIA_FISCAL",
                            Ruta = "/parameters/fiscal-geography",
                        },
                        new ItemMenu
                        {
                            Titulo = "Impuestos",
                            Codigo = "CATALOGOS.IMPUESTOS",
                            Ruta = "/parameters/taxes",
                        },
                        new ItemMenu
                        {
                            Titulo = "Monedas Fiscales",
                            Codigo = "CATALOGOS.MONEDAS_FISCALES",
                            Ruta = "/parameters/currencies",
                        },
                        new ItemMenu
                        {
                            Titulo = "Presentaciones",
                            Codigo = "CATALOGOS.PRESENTACIONES",
                            Ruta = "/parameters/presentations",
                        },
                        new ItemMenu
                        {
                            Titulo = "Rutas",
                            Codigo = "CATALOGOS.RUTAS",
                            Ruta = "/parameters/routes",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tarifas",
                            Codigo = "CATALOGOS.TARIFAS",
                            Ruta = "/parameters/rates",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tipos de Bonificación",
                            Codigo = "CATALOGOS.TIPOS_DE_BONIFICACION",
                            Ruta = "/parameters/bonus-types",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tipos de Cobro",
                            Codigo = "CATALOGOS.TIPOS_DE_COBRO",
                            Ruta = "/parameters/collection-types",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tipos de Exoneración",
                            Codigo = "CATALOGOS.TIPOS_DE_EXONERACION",
                            Ruta = "/parameters/exemption-types",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tipos de Factura",
                            Codigo = "CATALOGOS.TIPOS_DE_FACTURA",
                            Ruta = "/parameters/invoice-types",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tipos de Identificación",
                            Codigo = "CATALOGOS.TIPOS_DE_IDENTIFICACION",
                            Ruta = "/parameters/identification-types",
                        },
                        new ItemMenu
                        {
                            Titulo = "Ubicaciones",
                            Codigo = "CATALOGOS.UBICACIONES",
                            Ruta = "/parameters/locations",
                        }
                    }
                },
                new ItemMenu
                {
                    Titulo = "Usuarios",
                    Codigo = "PARAMETROS.USUARIOS",
                    Ruta = "/parameters/users",
                },
                new ItemMenu
                {
                    Titulo = "Roles",
                    Codigo = "PARAMETROS.ROLES",
                    Ruta = "/parameters/role",
                },
                new ItemMenu
                {
                    Titulo = "Surcursales",
                    Codigo = "PARAMETROS.SURCURSALES",
                    Ruta = "/parameters/branch",
                },
                new ItemMenu
                {
                    Titulo = "Series de Facturación",
                    Codigo = "PARAMETROS.SERIES_DE_FACTURACION",
                    Ruta = "/parameters/invoice-series",
                },
                new ItemMenu
                {
                    // SANEAMIENTO Fase 7/8.1 — series NO fiscales (recibos, preventa, traslados…).
                    Titulo = "Series operativas",
                    Codigo = "PARAMETROS.SERIES_OPERATIVAS",
                    Ruta = "/parameters/operational-series",
                },
                new ItemMenu
                {
                    // SANEAMIENTO Fase 8.1 — propiedades semánticas de las formas de pago.
                    Titulo = "Propiedades de formas de pago",
                    Codigo = "PARAMETROS.PROPIEDADES_DE_FORMAS_DE_PAGO",
                    Ruta = "/parameters/payment-methods-properties",
                },
                new ItemMenu
                {
                    // MOTOR_PLANTILLAS_IMPRESION_WEB.md §3.
                    Titulo = "Plantillas de impresión",
                    Codigo = "PARAMETROS.PLANTILLAS_DE_IMPRESION",
                    Ruta = "/parameters/print-templates",
                },
                new ItemMenu
                {
                    // MOTOR_CORREO_COMPROBANTES_WEB.md §3 — configuración SMTP por emisor.
                    Titulo = "Configuración de correo",
                    Codigo = "PARAMETROS.CONFIGURACION_DE_CORREO",
                    Ruta = "/parameters/mail-settings",
                },
                new ItemMenu
                {
                    Titulo = "Configuración",
                    Codigo = "PARAMETROS.CONFIGURACION",
                    Ruta = "/parameters/settings",
                },
                new ItemMenu
                {
                    Titulo = "Emisores",
                    Codigo = "PARAMETROS.EMISORES",
                    Ruta = "/parameters/issuers",
                },
                new ItemMenu
                {
                    Titulo = "Bodegas",
                    Codigo = "PARAMETROS.BODEGAS",
                    Ruta = "/parameters/wineries",
                },
                new ItemMenu
                {
                    Titulo = "Areas",
                    Codigo = "PARAMETROS.AREAS",
                    Ruta = "/parameters/areas",
                },
                new ItemMenu
                {
                    // Catálogo de cajas (tabla Caja_cantidad); Apertura Caja exige que existan.
                    Titulo = "Cajas",
                    Codigo = "PARAMETROS.CAJAS",
                    Ruta = "/parameters/cash-registers",
                }
            }
            .OrderBy(i => i.Titulo, StringComparer.CurrentCultureIgnoreCase)
            .ToArray()
        },
        new ItemMenu
        {
            // Gestión y seguimiento de cobranzas (docs/COBRANZA_WEB.md). Los códigos casan con
            // el módulo COBRANZA de la semilla del API.
            Titulo = "Cobranza",
            Codigo = "COBRANZA",
            Ruta = "/collections",
            Icono = "bi-telephone-outbound",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Seguimiento",
                    Codigo = "COBRANZA.SEGUIMIENTO",
                    Ruta = "/collections/follow-up",
                },
                new ItemMenu
                {
                    Titulo = "Dashboard",
                    Codigo = "COBRANZA.DASHBOARD",
                    Ruta = "/collections/dashboard",
                },
                new ItemMenu
                {
                    Titulo = "Gerencial",
                    Codigo = "COBRANZA.GERENCIAL",
                    Ruta = "/collections/management",
                },
                new ItemMenu
                {
                    // El administrador aprueba o rechaza las solicitudes de facturar a crédito a un
                    // cliente bloqueado por morosidad (una factura por autorización).
                    Titulo = "Autorizaciones de crédito",
                    Codigo = "COBRANZA.AUTORIZACIONES_DE_CREDITO",
                    Ruta = "/collections/credit-authorizations",
                },
            }
        },
        new ItemMenu
        {
            // Parámetros y calendario del módulo comercial (metas, alertas y KPIs). Los códigos casan con el
            // módulo COMERCIAL de la semilla del API; ningún rol los tiene hasta que administración los active.
            Titulo = "Gestión Comercial",
            Codigo = "COMERCIAL",
            Ruta = "/comercial",
            Icono = "bi-graph-up-arrow",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Parámetros comerciales",
                    Codigo = "COMERCIAL.PARAMETROS",
                    Ruta = "/comercial/parametros",
                },
                new ItemMenu
                {
                    Titulo = "Calendario hábil",
                    Codigo = "COMERCIAL.CALENDARIO",
                    Ruta = "/comercial/calendario",
                },
                new ItemMenu
                {
                    Titulo = "Catálogos comerciales",
                    Codigo = "COMERCIAL.CATALOGOS",
                    Ruta = "/comercial/catalogos",
                },
                new ItemMenu
                {
                    Titulo = "Clasificación de clientes",
                    Codigo = "COMERCIAL.CLASIFICACION_CLIENTES",
                    Ruta = "/comercial/clasificacion-clientes",
                },
                new ItemMenu
                {
                    Titulo = "Clasificación de artículos",
                    Codigo = "COMERCIAL.CLASIFICACION_ARTICULOS",
                    Ruta = "/comercial/clasificacion-articulos",
                },
                new ItemMenu
                {
                    Titulo = "Cobertura de vacaciones",
                    Codigo = "COMERCIAL.COBERTURAS",
                    Ruta = "/comercial/coberturas",
                },
                new ItemMenu
                {
                    Titulo = "Metas de ventas",
                    Codigo = "COMERCIAL.METAS",
                    Ruta = "/comercial/metas",
                },
                new ItemMenu
                {
                    Titulo = "Panel de metas",
                    Codigo = "COMERCIAL.PANEL_METAS",
                    Ruta = "/comercial/panel-metas",
                },
                new ItemMenu
                {
                    Titulo = "Atribución de ventas del SAC",
                    Codigo = "COMERCIAL.ATRIBUCION_SAC",
                    Ruta = "/comercial/atribucion-sac",
                },
                new ItemMenu
                {
                    Titulo = "Mis solicitudes de faltantes",
                    Codigo = "COMERCIAL.FALTANTES",
                    Ruta = "/comercial/faltantes",
                },
                new ItemMenu
                {
                    Titulo = "Abastecimiento de faltantes",
                    Codigo = "COMERCIAL.FALTANTES_COMPRAS",
                    Ruta = "/comercial/faltantes-compras",
                },
                new ItemMenu
                {
                    Titulo = "Historial de faltantes",
                    Codigo = "COMERCIAL.FALTANTES_HISTORIAL",
                    Ruta = "/comercial/faltantes-historial",
                },
                new ItemMenu
                {
                    Titulo = "Reglas de venta cruzada",
                    Codigo = "COMERCIAL.VENTA_CRUZADA",
                    Ruta = "/comercial/venta-cruzada",
                },
                new ItemMenu
                {
                    Titulo = "Oportunidades de venta cruzada",
                    Codigo = "COMERCIAL.OPORTUNIDADES_CRUZADA",
                    Ruta = "/comercial/oportunidades-cruzada",
                },
                new ItemMenu
                {
                    Titulo = "Centro de alertas",
                    Codigo = "COMERCIAL.ALERTAS",
                    Ruta = "/comercial/alertas",
                },
                new ItemMenu
                {
                    Titulo = "Supervisión de alertas",
                    Codigo = "COMERCIAL.ALERTAS_SUPERVISION",
                    Ruta = "/comercial/alertas-supervision",
                },
            }
        },
        new ItemMenu
        {
            Titulo = "Módulo Reportes",
            Codigo = "MODULO_REPORTES",
            Ruta = "/moduloReportes",
            Icono = "bi-bar-chart-fill",
            // Un hijo por cada uno de los 27 tipos genéricos que expone
            // ReportesOperacionController. Cada ruta abre una hoja independiente. La barra
            // lateral los presenta en dominios visuales construidos desde CatalogoReportes,
            // pero este árbol canónico permanece plano para no cambiar códigos ni semilla.
            // Comisiones es la hoja 28 y reutiliza el permiso VENTAS.COMISIONES.
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    // KPIs consolidados de Ventas, CxC, Compras, Gastos, Inventario y
                    // Mermas — reusa los mismos indicadores que cada pestaña de detalle
                    // (ReportesOperacionManager.PanelEjecutivoAsync), no fórmulas propias.
                    Titulo = "Panel ejecutivo",
                    Codigo = "MODULO_REPORTES.PANEL_EJECUTIVO",
                    Ruta = "/moduloReportes/panel-ejecutivo",
                },
                new ItemMenu
                {
                    Titulo = "Ventas",
                    Codigo = "MODULO_REPORTES.VENTAS",
                    Ruta = "/moduloReportes/ventas",
                },
                new ItemMenu
                {
                    Titulo = "Ventas detalle",
                    Codigo = "MODULO_REPORTES.VENTAS_DETALLE",
                    Ruta = "/moduloReportes/ventas-detalle",
                },
                new ItemMenu
                {
                    // Catálogo submenú Ventas N°10 ("Reporte de Ventas entre Horas").
                    Titulo = "Ventas entre horas",
                    Codigo = "MODULO_REPORTES.VENTAS_ENTRE_HORAS",
                    Ruta = "/moduloReportes/ventas-horas",
                },
                new ItemMenu
                {
                    Titulo = "Comportamiento de clientes",
                    Codigo = "MODULO_REPORTES.COMPORTAMIENTO_DE_CLIENTES",
                    Ruta = "/moduloReportes/clientes",
                },
                new ItemMenu
                {
                    Titulo = "Rentabilidad",
                    Codigo = "MODULO_REPORTES.RENTABILIDAD",
                    Ruta = "/moduloReportes/rentabilidad",
                },
                new ItemMenu
                {
                    Titulo = "Ventas vs compras",
                    Codigo = "MODULO_REPORTES.VENTAS_VS_COMPRAS",
                    Ruta = "/moduloReportes/ventas-compras",
                },
                new ItemMenu
                {
                    Titulo = "Recuperación de cartera",
                    Codigo = "MODULO_REPORTES.RECUPERACION_DE_CARTERA",
                    Ruta = "/moduloReportes/recuperacion-cxc",
                },
                new ItemMenu
                {
                    Titulo = "Cuentas por cobrar",
                    Codigo = "MODULO_REPORTES.CUENTAS_POR_COBRAR",
                    Ruta = "/moduloReportes/cuentas-por-cobrar",
                },
                new ItemMenu
                {
                    // Submenú Ventas N°9 del catálogo (Reportes_ERP_Distribuidora...docx).
                    Titulo = "Cumplimiento CABYS",
                    Codigo = "MODULO_REPORTES.CUMPLIMIENTO_CABYS",
                    Ruta = "/moduloReportes/cabys",
                },
                new ItemMenu
                {
                    Titulo = "Cuentas por pagar",
                    Codigo = "MODULO_REPORTES.CUENTAS_POR_PAGAR",
                    Ruta = "/moduloReportes/cuentas-por-pagar",
                },
                new ItemMenu
                {
                    // Catálogo N°7 ("Reporte de Apartados y Préstamos").
                    Titulo = "Apartados y préstamos",
                    Codigo = "MODULO_REPORTES.APARTADOS_Y_PRESTAMOS",
                    Ruta = "/moduloReportes/apartados",
                },
                new ItemMenu
                {
                    // Anexo "Comportamiento del Agente" del catálogo: ventas, clientes
                    // atendidos y comisión generada por ruta comercial.
                    Titulo = "KPI por ruta comercial",
                    Codigo = "MODULO_REPORTES.KPI_POR_RUTA_COMERCIAL",
                    Ruta = "/moduloReportes/kpi-rutas",
                },
                new ItemMenu
                {
                    Titulo = "Caja",
                    Codigo = "MODULO_REPORTES.CAJA",
                    Ruta = "/moduloReportes/caja",
                },
                new ItemMenu
                {
                    Titulo = "Arqueos y cierres",
                    Codigo = "MODULO_REPORTES.ARQUEOS_Y_CIERRES",
                    Ruta = "/moduloReportes/arqueos-cierres",
                },
                new ItemMenu
                {
                    Titulo = "Depósitos",
                    Codigo = "MODULO_REPORTES.DEPOSITOS",
                    Ruta = "/moduloReportes/depositos",
                },
                new ItemMenu
                {
                    Titulo = "Compras",
                    Codigo = "MODULO_REPORTES.COMPRAS",
                    Ruta = "/moduloReportes/compras",
                },
                new ItemMenu
                {
                    Titulo = "Importaciones",
                    Codigo = "MODULO_REPORTES.IMPORTACIONES",
                    Ruta = "/moduloReportes/importaciones",
                },
                new ItemMenu
                {
                    // Fase 1 de IVA por emisor (Ley del IVA): IVA cobrado en ventas, por tarifa. Soportado y Prorrata siguen.
                    Titulo = "IVA Repercutido",
                    Codigo = "MODULO_REPORTES.IVA_REPERCUTIDO",
                    Ruta = "/moduloReportes/iva-repercutido",
                },
                new ItemMenu
                {
                    // Fase 2 de IVA por emisor: crédito fiscal de compras, gastos e importaciones.
                    Titulo = "IVA Soportado",
                    Codigo = "MODULO_REPORTES.IVA_SOPORTADO",
                    Ruta = "/moduloReportes/iva-soportado",
                },
                new ItemMenu
                {
                    // Fase 3 de IVA por emisor: prorrata (proporcionalidad del crédito fiscal) y su regularización anual.
                    Titulo = "Prorrata",
                    Codigo = "MODULO_REPORTES.PRORRATA",
                    Ruta = "/moduloReportes/prorrata",
                },
                new ItemMenu
                {
                    // Catálogo N°3 ("Reportes de Gastos"). Complementario de "Compras":
                    // misma tabla, filtrado por Compras.Gasto = true.
                    Titulo = "Gastos",
                    Codigo = "MODULO_REPORTES.GASTOS",
                    Ruta = "/moduloReportes/gastos",
                },
                new ItemMenu
                {
                    Titulo = "Inventario",
                    Codigo = "MODULO_REPORTES.INVENTARIO",
                    Ruta = "/moduloReportes/inventario",
                },
                new ItemMenu
                {
                    Titulo = "Inventario ABC",
                    Codigo = "MODULO_REPORTES.INVENTARIO_ABC",
                    Ruta = "/moduloReportes/inventario-abc",
                },
                new ItemMenu
                {
                    Titulo = "Rotación de inventario",
                    Codigo = "MODULO_REPORTES.ROTACION_DE_INVENTARIO",
                    Ruta = "/moduloReportes/rotacion-inventario",
                },
                new ItemMenu
                {
                    Titulo = "Bonificaciones",
                    Codigo = "MODULO_REPORTES.BONIFICACIONES",
                    Ruta = "/moduloReportes/bonificaciones",
                },
                new ItemMenu
                {
                    Titulo = "Lotes y vencimientos",
                    Codigo = "MODULO_REPORTES.LOTES_Y_VENCIMIENTOS",
                    Ruta = "/moduloReportes/lotes",
                },
                new ItemMenu
                {
                    Titulo = "Trazabilidad",
                    Codigo = "MODULO_REPORTES.TRAZABILIDAD",
                    Ruta = "/moduloReportes/trazabilidad",
                },
                new ItemMenu
                {
                    // Catálogo N°13 ("Reporte de Empaquetado / Maquila").
                    Titulo = "Empaquetado y maquila",
                    Codigo = "MODULO_REPORTES.EMPAQUETADO_Y_MAQUILA",
                    Ruta = "/moduloReportes/empaquetado",
                },
                new ItemMenu
                {
                    // Catálogo N°10 propuesto ("Auditoría de Mermas..."). Fuente real hoy:
                    // diferencias negativas de toma física (ver nota en el manager).
                    Titulo = "Mermas",
                    Codigo = "MODULO_REPORTES.MERMAS",
                    Ruta = "/moduloReportes/mermas",
                },
                new ItemMenu
                {
                    // Costo, precio y margen de cada producción de un artículo terminado (historial) y resumen por artículo.
                    // Fuente: MargenProduccionController. Margen = 1 − costo/precio, solo en tarifas con precio.
                    Titulo = "Margen de artículos producidos",
                    Codigo = "MODULO_REPORTES.MARGEN_DE_ARTICULOS_PRODUCIDOS",
                    Ruta = "/moduloReportes/margen-producidos",
                },
                new ItemMenu
                {
                    Titulo = "Auditoría",
                    Codigo = "MODULO_REPORTES.AUDITORIA",
                    Ruta = "/moduloReportes/auditoria",
                },
                new ItemMenu
                {
                    Titulo = "Recibos de cobro",
                    Codigo = "MODULO_REPORTES.RECIBOS_DE_COBRO",
                    Ruta = "/moduloReportes/recibos-cobro",
                },
            }
        },
        new ItemMenu
        {
            Titulo = "Contabilidad",
            Codigo = "CONTABILIDAD",
            Ruta = "/accounting/issuer-setup",
            Icono = "bi-journal-text",
            Hijos = new ItemMenu[]
            {
                new ItemMenu
                {
                    Titulo = "Arranque",
                    Codigo = "CONTABILIDAD.ARRANQUE",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Configuración emisor",
                            Codigo = "CONTABILIDAD.CONFIGURACION_EMISOR",
                            Ruta = "/accounting/issuer-setup",
                        },
                        new ItemMenu
                        {
                            Titulo = "Puesta en marcha",
                            Codigo = "CONTABILIDAD.PUESTA_EN_MARCHA",
                            Ruta = "/accounting/go-live",
                        },
                        new ItemMenu
                        {
                            Titulo = "Saldos iniciales",
                            Codigo = "CONTABILIDAD.SALDOS_INICIALES",
                            Ruta = "/accounting/opening-balances",
                        },
                    }
                },
                new ItemMenu
                {
                    Titulo = "Catálogos y parámetros",
                    Codigo = "CONTABILIDAD.CATALOGOS_Y_PARAMETROS",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Catálogo cuentas",
                            Codigo = "CONTABILIDAD.CATALOGO_CUENTAS",
                            Ruta = "/accounting/chart-of-accounts",
                        },
                        new ItemMenu
                        {
                            Titulo = "Dimensiones",
                            Codigo = "CONTABILIDAD.DIMENSIONES",
                            Ruta = "/accounting/dimensions",
                        },
                        new ItemMenu
                        {
                            Titulo = "Plantillas",
                            Codigo = "CONTABILIDAD.PLANTILLAS",
                            Ruta = "/accounting/templates",
                        },
                        new ItemMenu
                        {
                            Titulo = "Procesadores de pago",
                            Codigo = "CONTABILIDAD.PROCESADORES_DE_PAGO",
                            Ruta = "/accounting/payment-processors",
                        },
                        new ItemMenu
                        {
                            Titulo = "Tipos de cambio",
                            Codigo = "CONTABILIDAD.TIPOS_DE_CAMBIO",
                            Ruta = "/accounting/exchange-rates",
                        },
                    }
                },
                new ItemMenu
                {
                    Titulo = "Operación diaria",
                    Codigo = "CONTABILIDAD.OPERACION_DIARIA",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Bandeja",
                            Codigo = "CONTABILIDAD.BANDEJA",
                            Ruta = "/accounting/inbox",
                        },
                        new ItemMenu
                        {
                            Titulo = "Reproceso",
                            Codigo = "CONTABILIDAD.REPROCESO",
                            Ruta = "/accounting/reprocessing",
                        },
                        new ItemMenu
                        {
                            Titulo = "Gastos",
                            Codigo = "CONTABILIDAD.GASTOS",
                            Ruta = "/accounting/expenses",
                        },
                        new ItemMenu
                        {
                            Titulo = "Diario",
                            Codigo = "CONTABILIDAD.DIARIO",
                            Ruta = "/accounting/journal",
                        },
                    }
                },
                new ItemMenu
                {
                    Titulo = "Libros y auxiliares",
                    Codigo = "CONTABILIDAD.LIBROS_Y_AUXILIARES",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Mayor",
                            Codigo = "CONTABILIDAD.MAYOR",
                            Ruta = "/accounting/ledger",
                        },
                        new ItemMenu
                        {
                            Titulo = "Auxiliar CxC",
                            Codigo = "CONTABILIDAD.AUXILIAR_CXC",
                            Ruta = "/accounting/subledger-ar",
                        },
                        new ItemMenu
                        {
                            Titulo = "Auxiliar CxP",
                            Codigo = "CONTABILIDAD.AUXILIAR_CXP",
                            Ruta = "/accounting/subledger-ap",
                        },
                        new ItemMenu
                        {
                            Titulo = "Auxiliar Inventario",
                            Codigo = "CONTABILIDAD.AUXILIAR_INVENTARIO",
                            Ruta = "/accounting/subledger-inventory",
                        },
                    }
                },
                new ItemMenu
                {
                    Titulo = "Cierre del período",
                    Codigo = "CONTABILIDAD.CIERRE_DEL_PERIODO",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Conciliación contra el mayor",
                            Codigo = "CONTABILIDAD.CONCILIACION_CONTRA_EL_MAYOR",
                            Ruta = "/accounting/ledger-reconciliation",
                        },
                        new ItemMenu
                        {
                            Titulo = "Revaluación",
                            Codigo = "CONTABILIDAD.REVALUACION",
                            Ruta = "/accounting/revaluation",
                        },
                        new ItemMenu
                        {
                            Titulo = "Reclasificación de inventario",
                            Codigo = "CONTABILIDAD.RECLASIFICACION_DE_INVENTARIO",
                            Ruta = "/accounting/inventory-reclassification",
                        },
                        new ItemMenu
                        {
                            Titulo = "Diferencias de caja",
                            Codigo = "CONTABILIDAD.DIFERENCIAS_DE_CAJA",
                            Ruta = "/accounting/cash-differences",
                        },
                        new ItemMenu
                        {
                            Titulo = "Deducibilidad",
                            Codigo = "CONTABILIDAD.DEDUCIBILIDAD",
                            Ruta = "/accounting/deductibility",
                        },
                        new ItemMenu
                        {
                            Titulo = "Cierre",
                            Codigo = "CONTABILIDAD.CIERRE",
                            Ruta = "/accounting/close",
                        },
                        new ItemMenu
                        {
                            Titulo = "Cierre anual",
                            Codigo = "CONTABILIDAD.CIERRE_ANUAL",
                            Ruta = "/accounting/annual-close",
                        },
                    }
                },
                new ItemMenu
                {
                    Titulo = "Estados financieros",
                    Codigo = "CONTABILIDAD.ESTADOS_FINANCIEROS",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Balanza",
                            Codigo = "CONTABILIDAD.BALANZA",
                            Ruta = "/accounting/trial-balance",
                        },
                        new ItemMenu
                        {
                            Titulo = "Estado de resultados",
                            Codigo = "CONTABILIDAD.ESTADO_DE_RESULTADOS",
                            Ruta = "/accounting/income-statement",
                        },
                        new ItemMenu
                        {
                            Titulo = "Balance general",
                            Codigo = "CONTABILIDAD.BALANCE_GENERAL",
                            Ruta = "/accounting/balance-sheet",
                        },
                        new ItemMenu
                        {
                            Titulo = "Flujo de efectivo",
                            Codigo = "CONTABILIDAD.FLUJO_DE_EFECTIVO",
                            Ruta = "/accounting/cash-flow",
                        },
                        new ItemMenu
                        {
                            Titulo = "Estados NIIF PYMES",
                            Codigo = "CONTABILIDAD.ESTADOS_NIIF_PYMES",
                            Ruta = "/accounting/financial-statements",
                        },
                    }
                },
                new ItemMenu
                {
                    Titulo = "Control interno",
                    Codigo = "CONTABILIDAD.CONTROL_INTERNO",
                    Hijos = new ItemMenu[]
                    {
                        new ItemMenu
                        {
                            Titulo = "Aprobaciones",
                            Codigo = "CONTABILIDAD.APROBACIONES",
                            Ruta = "/accounting/approvals",
                        },
                        new ItemMenu
                        {
                            Titulo = "Bitácora",
                            Codigo = "CONTABILIDAD.BITACORA",
                            Ruta = "/accounting/audit-log",
                        },
                    }
                },
            }
        }
    }
    .OrderBy(i => string.Equals(i.Codigo, "PARAMETROS", StringComparison.Ordinal) ? 1 : 0)
    .ToArray();
}
