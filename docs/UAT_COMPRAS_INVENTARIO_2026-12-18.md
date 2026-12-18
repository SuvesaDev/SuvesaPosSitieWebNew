# UAT — Compras, importaciones, inventario, producción, reportes y contabilidad (staging, 2026-12-18)

Ambiente: https://staging.pos2650.com (sucursal Costa Pets). Datos de prueba con prefijo `UAT-`. No se cerró ningún período ni se tocaron datos ajenos. Las credenciales usadas las dio el usuario para esta prueba y no se registran aquí.

## Resultado general

| Área | Resultado |
|---|---|
| Compra sin gastos (UAT-261218-A) | OK. Stock sube, costo de lote correcto, asiento cuadra. |
| Compra con gastos (UAT-261218-B) | OK. Flete prorrateado en partes iguales al costo de los lotes (cerdo 6,2500; carne 4,8333). |
| Compra solo gastos (UAT-261218-C) | Se registra (ver hallazgo P-01). |
| Importación (UAT-IMP-261218, importación #3) | OK en costos; ver P-04, P-05, P-06. |
| Producción (calculadora, bitácora, anulada previas) | OK. Costo 45,67 total, 4,57 por unidad, margen 54,3 % a tarifa A. |
| Traslado entre bodegas (#1 Zapote → Ferias) | OK, conserva costo del lote (3,00). |
| Reportes | Compras, Ventas vs compras, Importaciones, Margen producidos, Lotes y vencimientos cargan; ver P-07, P-08, P-09. |
| Contabilidad | Todos los eventos del día quedan Contabilizado tras corregir plantillas (P-02). Asientos cuadrados. |

## Asientos verificados (Diario, 2026-12-18)

- **A** compra: Dr Inventario mercadería 50,00 + Dr IVA soportado no acreditable 6,50 / Cr Cuentas por pagar 56,50.
- **B** compra con gasto: Dr Inventario 54,00 (mercadería 44 + flete 10) + Dr IVA 7,02 / Cr CxP 61,02.
- **C** solo gasto: Dr Inventario 8,00 + Dr IVA 1,04 / Cr CxP 9,04.
- **Importación #3**: Dr Inventario materia prima 10.900,50; Dr IVA aduanal 3,00 / Cr CxP exterior 10.400,00; Cr Acreedores nacionalización 503,50. Cuadra (10.903,50).
- **Producción #65**: Dr Inventario producto terminado 45,67 / Cr Inventario materia prima 45,67.

## Hallazgos

| Id | Severidad | Hallazgo | Propuesta |
|---|---|---|---|
| P-01 | Media | Compra solo de gasto: la pantalla advierte que el gasto no se suma a ningún lote, pero igual deja registrar y capitaliza 8,00 a Inventario sin lote que lo absorba (el mayor y el auxiliar divergen). | Bloquear, o contabilizar a cuenta de gasto. |
| P-02 | Alta (ya resuelta en staging) | Las plantillas `ImportacionCerrada` y `ProduccionCerrada` solo tenían borrador, sin versión activa: los eventos quedaban en error (producciones #63/#64 y la importación #3). Se simularon (cuadran) y se activaron; los 3 eventos se reintentaron y quedaron Contabilizado. | Que el catálogo inicial deje activa cada plantilla al sembrar, o avise al desplegar. Revisar producción. |
| P-03 | Media | Todo el IVA de compras manuales va a "IVA soportado no acreditable". | Confirmar con contabilidad si es el criterio deseado. |
| P-04 | Media | El IVA acreditable que se captura en un costo logístico de la importación (65) no suma al "IVA acreditable (D-104)" del expediente (queda en 3,00). | Revisar suma. |
| P-05 | Media | La importación aparece en el reporte Compras como "Compra crédito" por 20,00 (dólares) y se suma como colones al total comprado. | Convertir con el tipo de cambio o excluir. |
| P-06 | Media | El lote de la importación (UATI-K1) queda "sin costo" en la calculadora, así que bloquea producción hasta que un administrador capture el costo. Está documentado en el diseño, pero no se avisa al cerrar la importación. | Avisar en el cierre, o crear la capa de costo. |
| P-07 | Media | Reporte Compras: "IVA acreditable" 83,46 cuenta todo el IVA, mientras el asiento lo manda a "no acreditable". | Alinear criterio. |
| P-08 | Baja | Reporte Lotes y vencimientos: la columna VENCE sale vacía en todas las filas. | Revisar mapeo de la fecha. |
| P-09 | Baja | Formatos inconsistentes: fechas y montos en formato EE. UU. en búsqueda de compras y en el detalle de Ventas vs compras (29,282.61). Bitácora muestra "Bodega 10" (id) en vez del nombre. | Usar cultura es-CR. |
| P-10 | Media | Calculadora de producción: el diálogo "Convertir producción" queda detrás de la ventana de producción, por lo que no se puede pulsar con el mouse (solo por código). | Subir el z-index del diálogo de confirmación. |
| P-11 | Baja | Registrar compra no muestra mensaje de éxito; el formulario solo se limpia. | Agregar aviso. |
| P-12 | Baja | Cierre de importación pide DUA y luego factura extranjera en dos errores separados. | Validar ambos documentos a la vez. |

## Conciliación contra el mayor

Siguen tres diferencias (CxC, CxP e Inventario) por saldos iniciales no cargados (F-02, conocido) y 39 existencias sin costo. No provienen de las compras UAT.

## Datos de prueba a limpiar

Compras UAT-261218-A/B/C y UAT-261217-002, importación #3 (UAT-IMP-261218, adjuntos UAT-DUA y UAT-FACT-EXT), producción #65 (lote UATM-261218), traslado #1, plantillas activadas (ImportacionCerrada, ProduccionCerrada, CobroAplicado, VentaEmitida v3) y la versión borrador v2 de VentaEmitida que bloquea el catálogo inicial.

## No cubierto

Toma física y pretoma, bodega (recibo, alistamiento, despacho), reporte Inventario/ABC/Rotación, kardex y auxiliar de inventario, anulación de compra e importación.

## Reteste tras el despliegue de las correcciones (staging, 2026-12-18)

Datos nuevos: compra UAT-261218-E (cerdo con lote 3 × 5 + flete 10, crédito, Zapote) = compra #39; importación UAT-IMP-261218-2 (carne con lote, 4 × USD 3) = importación #4; producción #66 (lote UATM-261218B).

| Hallazgo | Resultado | Evidencia |
|---|---|---|
| P-01 gasto sin mercadería con lote | ✅ Web: aviso rojo y botón "Registrar compra" deshabilitado. El rechazo del API no se pudo forzar desde la pantalla (el botón lo impide); lo cubre la prueba automatizada. | Compra de solo flete |
| P-02 aviso de plantilla sin versión activa | ✅ "Actualizar con el catálogo inicial" lista 15 plantillas sin versión activa (AjusteInventario, AperturaCaja, CobroAplicadoUsd, ComisionLiquidada, CorteEntregaPendiente, DepositoConfirmado, DevolucionCompraRegistrada, DevolucionFondoCaja, DiferenciaCaja, FaltanteCastigado, FaltanteRebajadoPlanilla, LiquidacionProcesador, NotaCreditoEmitida, PagoProveedorAplicado, PagoProveedorAplicadoUsd). Sus eventos darán error hasta activarlas. | Contabilidad › Catálogo cuentas |
| P-04 texto de IVA acreditable | ✅ Texto visible bajo "IVA acreditable" en el expediente. | Importación #4 |
| P-05 importación en colones en reporte Compras | ✅ UAT-IMP-261218 aparece con 10.400,00 (antes 20,00). | Reporte Compras |
| P-06 cierre de importación deja costo en el lote | ✅ Lote UATI-K2 sale con costo 1.635,10 en la calculadora (el lote viejo UATI-K1 sigue "sin costo", esperado); la producción #66 usó ese costo (carne 6.540,40). | Calculadora, Bitácora |
| P-07 IVA acreditable solo con comprobante aceptado | ✅ KPI pasó de 83,46 a 0,00. | Reporte Compras |
| P-08 columna "Vence" en Lotes | ✅ | Reporte Lotes |
| P-09 fechas/columnas/bodega | ✅ Ventas vs. compras con Fecha/Ventas/Compras/Diferencia; Bitácora muestra "Bodega Zapote". Fechas dd/MM/yyyy en el reporte. | — |
| P-10 diálogo "Convertir" tapado | ✅ El diálogo queda por encima y se confirma con clic normal. | Calculadora |

Costo de lote de la compra E: (15 + 10 de flete) ÷ 3 = 8,3333, reflejado en la calculadora y en la bitácora de la producción #66.

Contabilidad: en la Bandeja, CompraRegistrada #39, ImportacionCerrada #4 y ProduccionCerrada #66 quedaron Contabilizado.

P-11: probable falso positivo; el código ya muestra el aviso "Compra registrada correctamente" (temporal) y se leyó la pantalla tras ocultarse. No reverificado en vivo.
P-12: corregido en el API (un solo mensaje con DUA y factura faltantes, con prueba); pendiente de desplegar y reprobar en staging.

## Áreas que estaban sin cubrir (staging, 2026-12-18)

| Área | Resultado |
|---|---|
| Reporte Existencias y lotes | ❌ **P-13** — valoraba cada lote con el costo de la ficha (`Inventario.Costo`) y no con el costo del lote: UATP2 salía a 3,00 y la Calculadora lo usa a 4,00. Corregido en el API (`ReportesOperacionManager.InventarioAsync`: usa `StockLote.CostoUnitario` si existe, si no el de la ficha) con prueba nueva; pendiente de desplegar y reprobar. |
| Reporte ABC y Pareto | ✅ 39 registros, clases A/B/C con % acumulado creciente. |
| Reporte Rotación y reorden | ✅ 216 artículos; los sin venta se marcan "Sin venta". |
| Trazabilidad por lotes (kardex) | ✅ Lote UATI-K2: entrada IMP-4 (+4) y salida Producción #66 (−4), existencias anterior/nueva consistentes. |
| Anulación de compra con stock consumido | ✅ Compra #39 (UAT-261218-E): se rechaza con "No hay existencia suficiente" porque parte del lote ya se usó en la producción #66. Comportamiento correcto. |
| Anulación de compra solo-gasto | ✅ Compra #37 (UAT-261218-C): "Compra anulada: se revirtieron el inventario, el costo y la póliza"; en la Bandeja aparece CompraAnulada #37 Contabilizado. |
| Aviso de éxito (P-11) | ✅ El aviso de éxito se ve ~6 s; P-11 era un falso positivo por el momento de la lectura. |
| Pretoma | ✅ Pretoma #15 (Zapote, lote UATQ-A1): guardar conteo no cambia el inventario. |
| Toma física | ✅ Suma de pretomas correcta (sistema 3,60, contado 3,00, dif. −0,60); la aprobación parcial ajusta solo lo contado: toma #8, pérdida 0,60 u costeada en 1,80. |
| Contabilidad de la toma física | ❌ **P-14** — AjusteInventario #8 queda en **Error**: la plantilla no tiene versión vigente (una de las 15 que avisa P-02). Se simuló (cuadra) y se activó la versión 1 de la plantilla en staging; al reintentar, el evento quedó Contabilizado con el asiento Débito Merma y faltante 1,80 / Crédito Inventario de materia prima 1,80. Las otras 14 plantillas sin versión activa se simularon con payloads de prueba (todas cuadran) y se activaron: las 20 plantillas de la empresa tienen ya una versión activa. |
| Reporte Mermas | ✅ Muestra la toma física #8: UATQ-A1, 0,60 u × 3,00 = 1,80; coincide con el asiento de AjusteInventario. |
| Anulación de importación | ✅ Importación #5 (UAT-IMP-261218-3), anulada antes del cierre con confirmación: "Importación #5 anulada" y regreso a la bandeja. |
| Bodega: recibo, cola de alistamiento, empaque, despacho, rutas | ◐ Las cinco pantallas cargan con datos reales (cola con 69 órdenes, recibo con 2 pendientes, despacho con bultos empacados, rutas vacías). **No se ejecutó el flujo completo** (empacar, despachar, recibir): todas las órdenes y devoluciones pendientes son datos que no se crearon en este UAT y requeriría emitir ventas fiscales nuevas. |
| Botón "Guardando..." en Compra | ✅ Corregido en el Web (`Compra.razor`: se refresca la pantalla antes de mostrar el error de Guardar/Anular); pendiente de desplegar. |

Efecto de datos: el lote UATQ-A1 de UAT Pollo bajó 0,60 u por la toma #8, y la compra UAT-261218-C quedó anulada.
