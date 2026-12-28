# UAT facturación, cobros, caja y contabilidad — staging 2026-12-18

Entorno: https://staging.pos2650.com (sucursal Costa Pets, apertura de caja #7). Datos de prueba con prefijo `UAT-`.
Las credenciales y la clave interna no se registran aquí.

## Resultados por flujo

| Flujo | Resultado |
|---|---|
| Factura contado (preventa → Cobrar) | OK. Pago parcial rechazado por el API (correcto). Pago completo emite. Factura #9 rechazada por Hacienda (-38) por mi cédula ficticia: no es un bug. |
| Tiquete / factura interna #22 (pago mixto efectivo + tarjeta) | OK. Recibo 105 con EFE 2.000,00 + TAR 2.300,81. |
| Factura crédito 1537 con bonificación 12+1 | OK. **Aceptada por Hacienda** (la bonificación con IVA asumido funciona de punta a punta). |
| Autorización de crédito (cliente moroso) | Funciona, pero ver M-03. |
| Abono / recibo (recibo 106) | Saldo correcto (205.318,46 → 176.214,63). Lento (>2 min) y sin confirmación hasta "¿Imprimir el recibo?". |
| Devolución interna del tiquete 22 | OK. "Devolución interna #9 registrada", sin envío a Hacienda. Reintegra el efectivo de caja y deja la tarjeta como saldo a favor. |
| Caja / conciliación apertura #7 | Egreso de efectivo por la devolución visible (EFE egresos 1.697,72 en la conciliación). Faltan arqueo y cierre (no se cerró). |
| Consignación (tablero) | Carga con datos reales. |
| Bodega (cola de alistamiento) | Vacía pese a facturas y preventas nuevas (ver M-09). |
| Cobranza (dashboard) | Carga; sin datos asignados al usuario. Seguimiento quedó "Buscando…" al cierre de la prueba (no confirmado). |
| Comisiones | Carga; ver M-10. |
| Contabilidad | VentaEmitida #477 contabilizado. #478 descuadró (ver C-01). Cobros #105/#106: error de plantilla (ver C-02). |

## Hallazgos de contabilidad (prioridad alta)

- **C-01 VentaEmitida #478 (factura crédito con bonificación) falla con "La partida no cuadra: Débito 58.695,09 vs Crédito 58.974,11".** Diferencia 279,02. Es el patrón de las ventas con bonificación; ya hay 8+ eventos así en staging (C-27 anterior). La deducción de `ImpuestoAsumido` en `GeneralLedgerService.AplanarPayload` usa `SubTotal − Descuento + ImpVenta − Total`; el payload de `VentaEmitida` (`PayloadsVentaContable.VentaEmitida` y `VentasManager.RegistrarEventoVentaEmitida`) no lo envía y depende de esa deducción. Revisar con el desglose de #478 por qué no coincide. Se reintentó una vez (quedó "Pendiente", sin resultado final verificado).
- **C-02 CobroAplicado #105 y #106: "La plantilla 'CobroAplicado' no tiene una versión vigente".** Los cobros de contado/abono no generan póliza. Publicar la versión vigente de la plantilla.
- C-03 ProduccionCerrada #63/#64 sin plantilla vigente (conocido, F-01).

## Corrección de C-01 y C-02 (2026-12-18, staging)

Causa real: configuración de staging anterior al código, no un error de cálculo.
- **C-01:** el catálogo de staging no tenía la cuenta 6.2.3.5 (IVA asumido en bonificaciones) y la versión activa de VentaEmitida no tenía su línea 10. Se corrió «Actualizar con el catálogo inicial» (creó la cuenta), se creó la v3 con las 10 líneas, se simuló (cuadra) y se activó. Venta #478: **Contabilizado**.
- **C-02:** CobroAplicado solo tenía el borrador v1 sin activar. Se simuló con el cobro mixto del tiquete 22 (cuadra) y se activó. Cobros #105 y #106: **Contabilizado**.
- Efecto lateral: quedó un borrador v2 de VentaEmitida (copia sin la línea 10) que bloquea nuevas sincronizaciones de esa plantilla; conviene descartarlo o activarlo.
- Pendiente en staging: los eventos VentaEmitida antiguos con error (#470, #465…) no se reintentaron; ProduccionCerrada #63/#64 sigue sin plantilla vigente.
- En producción hay que hacer lo mismo antes de usar bonificaciones: sincronizar catálogo, activar VentaEmitida y NotaCreditoEmitida con la línea de IVA asumido y activar CobroAplicado.
- Código (API): `GeneralLedgerService` ahora avisa con la causa y el remedio cuando una venta con IVA asumido encuentra una plantilla sin esa línea (antes: "La partida no cuadra"). SmokeTests: 2518 verdes.

## Mejoras y defectos de interfaz / negocio

- M-01 Después del cobro de contado el estatus contable dice "Hacienda no aceptó este documento (estado: RecibidoPorHacienda)" cuando aún está en proceso. Texto engañoso.
- M-02 "Ver respuesta Hacienda" muestra el título "No se pudo obtener la respuesta" aunque sí la devuelve.
- M-03 Quien solicita una autorización de crédito puede aprobar la suya (sin segregación de funciones). La confirmación "Facturar a crédito" no muestra montos ni plazo; tras emitir no hay confirmación ni se limpia el formulario (riesgo de doble emisión).
- M-04 Tiquete: la serie se llama "Tiquete Electronico" pero el PDF dice "TIQUETE INTERNO … sin valor tributario"; el aviso muestra "Documento # —"; los totales quedan desactualizados tras emitir.
- M-05 Formatos numéricos y fechas inconsistentes: mensajes y Recibos con `1,000.00`; tablero de consignación `101,000`; conciliación y preventas con fecha `12/18/2026 10:08 AM` (el resto dd/MM/yyyy).
- M-06 Desfase de 2 horas entre pantallas (Recibos, Operaciones fallidas y Cobranza 08:xx; Bandeja y PDF 10:xx).
- M-07 Abono Cobrar: "Vencido (N d)" muestra la edad desde la emisión, no los días de mora; pronto pago (3 %) se muestra pero no se ofrece al pagar total; el proceso tarda >2 min sin avance.
- M-08 Devoluciones: el enlace desde la Bandeja (`?ventaId=`) no precarga la factura; "Búsqueda por número" depende de la lupa. Mensaje "la devolución está activado" (concordancia: "activadas").
- M-09 Cola de alistamiento de bodega vacía aunque el texto dice que toda venta/preventa entra sola.
- M-10 Comisiones: la factura 1537 (aceptada y pagada) no aparece en el período; 57 de 198 movimientos tienen la columna DOCUMENTO vacía.
- M-11 Cajas abiertas sin cerrar desde 21/10, 2/11 y 4/11; la conciliación de la #7 pide arqueo.
- M-12 Rendimiento: búsqueda de artículos 30–60 s la primera vez; lista de Facturas ~60 s; los artículos con lote de la compra UAT no aparecen en el buscador de Facturación.
- M-13 Errores de consola: SVG `<rect width="3,97">` (decimal con coma) y 401 en la negociación de SignalR al cargar.
- M-14 El filtro Consecutivo de la Bandeja de documentos no filtra. "Cobrar" confirma sin advertir que el pago parcial será rechazado.
- M-15 Varios clientes de staging comparten el mismo correo (bandeja de pruebas del equipo): cuidado con envíos reales.

## Datos de prueba creados (para limpieza)

Cliente "UAT CLIENTE FACTURACION SA" (cédula ficticia 3101990001); factura/preventa #9 (rechazada); tiquete #22 con recibo 105 y su devolución interna #9; factura crédito 1537 (Chamelo Grooming, aceptada) con recibo 106 y autorización de crédito consumida; stock descontado de los artículos 002 (lote 343, −13) y 003 (lote 308, −2 y devuelto 1).

## Pendiente de verificar

- Estatus final de VentaEmitida #478 tras el reintento.
- Cobranza › Seguimiento, Consignación (boletas/facturación), Bodega (empaque/despacho) con datos propios.
- Factura electrónica de contado aceptada (necesita cliente con cédula válida).
