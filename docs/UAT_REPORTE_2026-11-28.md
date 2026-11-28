# Reporte de Certificación UAT — SeePOS (.NET 10 / Blazor + Contabilidad)

**Estado:** EJECUCIÓN COMPLETADA (Fases 0–11) con bloqueos de entorno documentados en la sección 10. Hallazgos nuevos `#27`–`#96` (el `#70` quedó descartado como error de lectura del tester).  
**Última actualización:** 2026-11-28 (16:30 hora local)  

---

## 1. RESUMEN EJECUTIVO

- **Veredicto: NO CERTIFICABLE.** Hay bloqueos de entorno que impiden ver el ciclo fiscal completo (ninguna factura de venta llegó a ser **aceptada por Hacienda** en este sandbox) y defectos contables/funcionales de Severidad 1 sin resolver.
- **Decisión del usuario (28/11, 16:28):** el **Módulo Inventario** (`/moduloInventario`) no es funcional y **debe salir del producto**. Se documenta sin cambios de código (sección 10, punto 8). Los defectos de inventario que siguen vigentes en las pantallas de inventario (`#41`, `#43`, `#55`, `#56`, `#59`, `#95`) quedan registrados en la sección 5.
- **Qué se probó:** las Fases 0 a 11 del plan con el usuario `darias` (cajero Diego Arias, sucursal CostaPets, emisor Ticofoodster MD S.R.L): login/seguridad, catálogos y maestros (CRUD), compras/inventario, facturación y cobro, caja completa (aperturas #15–#21, arqueos, 5 escenarios de cierre, pre-depósitos y depósitos, castigo de faltante), consignación, bodega, producción, cobranza, gestión comercial, 31 reportes y todo el módulo de contabilidad (Bandeja, Diario, Mayor, Balanza, conciliación, pre-cierre, revaluación, reproceso, estados financieros).
- **Bloqueos de entorno (no son defectos del sitio, pero impiden certificar):**
  1. **Hacienda sandbox:** las facturas terminan `Rechazado` (código −60, "el contribuyente que firma no es el emisor", #74) o `ErrorTecnico` (`NumTelefono = 00000000`, #73). Sin comprobante aceptado no se generan `VentaEmitida`/`CobroAplicado`, comisiones, liquidaciones de consignación ni IVA repercutido: el Estado de resultados sale **sin ingresos** (#96).
  2. **Cierre mensual:** el pre-cierre queda bloqueado (#83) y la revaluación falla con error SQL (#85). **El cierre de mes y el cierre anual no se ejecutaron** (requieren confirmación humana explícita).
  3. **Datos:** sin lotes de insumos para `Producción`; sin peticiones Qvet; sin `Saldos iniciales` (brecha de ₡2,9 M entre inventario físico y libro).
  4. **No ejecutado por política:** póliza contra cuenta de control (exige la contraseña de la cuenta, distinta de la clave interna autorizada), `Importar XML` (carga de archivo no automatizable) y modo sombra de `Puesta en marcha`.
- **Hallazgos nuevos: `#27`–`#96` (69 vigentes; `#70` descartado).** Por severidad (según cada ficha de la sección 5): **Severidad 1 — 14** (`#47`, `#48`, `#50`, `#53`, `#54`, `#55`, `#67`, `#69`, `#73`, `#74`, `#78`, `#79`, `#85`, `#88`); **Severidad 2 — 32** (`#32`–`#35`, `#38`–`#43`, `#45`, `#49`, `#51`, `#52`, `#57`, `#59`, `#60`, `#62`, `#64`, `#66`, `#68`, `#72`, `#75`, `#81`, `#82`, `#86`, `#87`, `#89`, `#90`, `#94`–`#96`); **Severidad 3 — 21**; **Severidad 4 — 1** (`#28`); `#83` (pre-cierre bloqueado) se registra sin severidad numérica y se trata como bloqueo de entorno/Sev 2.
- **Re-pruebas de los hallazgos previos #1–#26:** resueltos **#1, #8, #9, #16–#21, #24, #26** (13); parciales **#3, #14, #15, #22**; se mantiene por diseño **#5**; persisten **#6, #25**; no verificables por entorno **#2, #7, #10–#13**; **#4** no reproducido; **#23** con plantilla vigente pero evento no ejercido (bloqueo Hacienda). Detalle en la sección 6.
- **Top 5 riesgos:**
  1. **Cifras que no concilian entre pantallas y con el libro (#88, #84, #96, #55):** ventas netas 82.131,53 vs "facturación neta" 92.808,63; inventario 2,98 M / 3,01 M / 3,02 M contra libro 98.892,72; cartera vencida +90 días = 0 en el Panel contra 132 facturas vencidas (₡9,17 M) en Cobranza; IVA acreditable 7.910,50 vs 1.302,50.
  2. **Descuadres contables en Compras, Devoluciones e Importaciones (#47, #48, #50, #53, #54):** contado acredita CxP, devoluciones sin asiento, compras con Mensaje Receptor rechazado que se contabilizan solas.
  3. **Documentos de venta sin trazabilidad fiscal (#73–#76, #81):** cajero puede cobrar y cerrar con documentos rechazados sin alerta; el reporte de Ventas suma facturas rechazadas.
  4. **Cierre de período bloqueado (#83, #85, #86):** no se puede cerrar noviembre ni validar la revaluación; el reproceso simulado descuadraría el mayor.
  5. **Integridad y errores técnicos al usuario (#32–#35, #45, #60, #77, #85, #94):** errores SQL/.NET crudos, caídas del circuito Blazor y pantallas sin carga de selectores.

---

## 2. ENTORNO

- **Fecha de ejecución:** 2026-11-28
- **URL Sitio Blazor:** `http://localhost:5199/`
- **URL API:** `http://localhost:5000/` (HTTP 200)
- **Usuario UAT:** `darias` (Diego Arias · `darias@costavets.com` · Perfil: `Super Admin Costa Pets`, `Puede modificar el precio al facturar = false`) *(contraseña omitida por seguridad)*
- **Sucursal:** `Costa Pets` (`id = 3`) · **Empresa/Emisor:** `Ticofoodster MD S.R.L` (`id = 1`)
- **Commits de trabajo:**
  - Web (`/Users/amartinez/Downloads/Git/SuvesaPosSitieWebNew`): rama `feature/modulo-contabilidad`, commit `1fcf1aa` (árbol limpio)
  - API (`/Users/amartinez/Downloads/Git/DevSuvesaPosWeb`): rama `feature/modulo-contabilidad`, commit `a5e1fba3` (con modificación preexistente en `ApiSuvesaPos/ApiSuvesaPos/appsettings.json`)
- **Navegador y viewport:** Navegador integrado de Cursor (`cursor-ide-browser`), viewport forzado **1440×900** (Nivel C escritorio).
- **Seguridad de sesión verificada:** `localStorage` no contiene JWT ni token de sesión (`seepos.tema`, `seepos.pestanas`, `seepos.reportes.preferencias.AdminCosta26`).

---

## 3. MATRIZ DE COBERTURA (164 funciones `MenuSeePos` + 2 accesos de reportes + flujos Fases 0–11)

> Nota: Cada fila cubre una hoja de `MenuSeePos.cs` (o acceso visible en sidebar) y los flujos transversales de las Fases 0–11. Los estados se actualizan al completar cada fase.

### 3.1 Funciones del Menú

| # | Código | Título en Menú | Ruta | Carga (0.2) | Estado Funcional | Referencia / Evidencia |
|---|---|---|---|---|---|---|
| 1 | `INICIO.CLIENTES` | Clientes | `/initial/customers` | Pasa (3,82 s) | **Falla (Sev 2)** | `UAT-F1-18` (#38, #39, #40) |
| 2 | `INICIO.INVENTARIOS` | Inventarios | `/initial/inventory` | Pasa | **Falla (Sev 2)** | `UAT-F1-20` (#6, #41, #42, #43, #44) |
| 3 | `INICIO.FACTURACION` | Facturación | `/initial/billing` | Pasa (clave interna) | **Parcial** (preventa y cobro OK; emisión rechazada #73/#74; atajo `Venta` #64) | `UAT-F0-02`; atajo barra superior `Venta` apunta a `/initial/billing/1` (`#64`) |
| 4 | `INICIO.BANDEJA_DE_DOCUMENTOS` | Bandeja de documentos | `/initial/documents` | Pasa | **Falla (Sev 2 `#62`)** | `UAT-F3-02` (detalle muestra `Moneda: —`, `Subtotal gravado: 0,00`, desfase +2h; PDF `#561` A4 OK) |
| 5 | `INICIO.ENVIOS_DE_CORREO` | Envíos de correo | `/initial/mail-outbox` | Pasa | **Pasa (con obs. `#65`)** | `UAT-F3-03` (cliente real en FE; reenvío a `uat-reenvio@example.com` OK tras `Tab`) |
| 6 | `INICIO.ALERTAS` | Alertas | `/initial/alerts` | Pasa | **Pasa (con obs. `#65`)** | `UAT-F3-03` (lista rechazo MR `#10`; importes con punto decimal US) |
| 7 | `CAJA.APERTURA_CAJA` | Apertura Caja | `/initial/cash/opencash` | Pasa (clave interna) | **Pasa** (aperturas #15–#21) | `4.1` requiere clave interna |
| 8 | `CAJA.ARQUEO_CAJA` | Arqueo Caja | `/initial/cash/arqueocash` | Pasa (clave interna) | **Pasa** (arqueos; #68) | `4.3` requiere clave interna |
| 9 | `CAJA.CONSULTA_DE_ARQUEOS` | Consulta de Arqueos | `/initial/cash/arqueoconsulta` | Pasa | **Pasa (con obs.)** | Lista arqueos #6–#11; pulsar `Ver` no desplegó detalle visible |
| 10 | `CAJA.CONCILIACION_DE_CAJA` | Conciliación de caja | `/initial/cash/reconciliation` | Pasa (clave interna) | **Pasa** (re-test #17) | `4.3/4.5` requiere clave interna |
| 11 | `CAJA.COBRAR` | Cobrar | `/initial/charge` | Pasa (clave interna) | **Pasa** (cobros; #75) | `3.6` requiere clave interna |
| 12 | `CAJA.DEPOSITOS.PRE_DEPOSITO` | Pre Depósito | `/initial/cash/deposits/predeposits` | Pasa (clave interna) | **Pasa** (pre-depósitos #4, #5) | `4.4` requiere clave interna |
| 13 | `CAJA.DEPOSITOS.GENERAR_DEPOSITITO` (`GENERAR_DEPOSITO`) | Generar Depósito | `/initial/cash/deposits/generatedeposits` | Pasa (clave interna) | **Pasa** (UAT-DEP-1128A/B) | `4.4` requiere clave interna |
| 14 | `CAJA.DEPOSITOS.CONSULTA_DEPOSITOS` | Consulta Depósitos | `/initial/cash/deposits/consultdeposits` | Pasa | **Pasa (`#16` corregido)** | Explica `CobroAplicado` vs `DepositoConfirmado`; pruebas con movimientos quedan con `4.4` |
| 15 | `COMPRAS.COMPRA` | Compra | `/buys/buy` | Pasa (clave interna) | **Parcial / Falla (Sev 1)** | `UAT-F2-01`..`04` (`#47`, `#50`; falta 2.1 XML tras desbloqueo) |
| 16 | `COMPRAS.PROVEEDORES` | Proveedores | `/buys/providers` | Pasa | **Pasa (con obs.)** | `UAT-F1-19` (#37, #44) |
| 17 | `COMPRAS.DOCUMENTOS_ACEPTADOS` | Documentos aceptados | `/buys/received-messages` | Pasa | **Falla (Sev 1/3)** | `UAT-F2-03` (`#50` hora UTC, `#10` contabilizada pese a rechazo) |
| 18 | `COMPRAS.CUENTAS_POR_PAGAR` | Cuentas por pagar | `/buys/countswihoutpay` | Pasa | **Falla (Sev 2)** | `UAT-F2-07` (`#51` mezcla CRC/USD, incluye Contado; PDF HTTP 200) |
| 19 | `COMPRAS.PEDIDOS.CONSULTAR_PEDIDOS` | Consultar Pedidos | `/buys/orders/checkorders` | Pasa | **Pasa (con `#52`)** | `UAT-F2-08` (`Orden #2` recibida, correo OK, PDF `#52`) |
| 20 | `COMPRAS.TOMA.PRETOMA` | Pretoma | `/buys/physical-precount` | Pasa | **Pasa** | `UAT-F2-10` (`Pretomas #10–#15`, anulación OK) |
| 21 | `COMPRAS.TOMA.TOMA_FISICA` | Toma Física | `/buys/physical-count` | Pasa | **Pasa (con `#55`)** | `UAT-F2-10` (6 escenarios, `#1` corregido; imprimir sin descarga) |
| 22 | `COMPRAS.TRASLADO_ENTRE_BODEGAS` | Traslado entre bodegas | `/buys/warehouse-transfer` | Pasa | **Parcial (con `#56`)** | `UAT-F2-11` (`TRA-2` OK; entre sucursales bloqueado `#45`) |
| 23 | `COMPRAS.ORDEN_DE_COMPRA_MANUAL` | Orden de compra manual | `/buys/purchaseorder` | Pasa | **Falla (Sev 2)** | `UAT-F2-08` (`#52` PK `366` en `CÓDIGO` y PDF) |
| 24 | `COMPRAS.IMPORTACIONES` | Importaciones | `/buys/importationsbox` | Pasa | **Falla (Sev 1)** | `UAT-F2-09` (`#53` `2.1.1.1` inflada `₡6.100`, `Agregar costo` activo) |
| 25 | `COMPRAS.DEVOLUCIONES_COMPRA` | Devoluciones compra | `/buys/purchasereturns` | Pasa | **Falla (Sev 1)** | `UAT-F2-05`..`06` (`#48` sin evento contable, `#49` PDF PK `368`) |
| 26 | `COMPRAS.ABONO_PAGAR` | Abono Pagar | `/buys/pay` | Pasa (clave interna) | **Falla (Sev 1 `#78`–`#80`)** | `2.3` pendiente tras caída `#45` |
| 27 | `COMPRAS.RECIBOS_DE_PAGO` | Recibos de pago | `/buys/payment-receipts` | Pasa | **Parcial** (depende de #78–#80) | `UAT-F0-02`; se completará con 2.3 |
| 28 | `PRODUCCION.CALCULADORA` | Calculadora | `/production/calculator` | Pasa | **Parcial** (carga; producir bloqueado por datos: sin lotes de insumos, #93) | `UAT-F0-02` |
| 29 | `PRODUCCION.BITACORA` | Bitácora | `/production/log` | Pasa | **Pasa** (carga) | `UAT-F0-02` |
| 30 | `BODEGA.COLA_DE_ALISTAMIENTO` | Cola de alistamiento | `/bodega/cola` | Pasa | **Pasa** (carga; empacar/despachar esperan a Hacienda) | `UAT-F0-02` |
| 31 | `BODEGA.RECIBO_DE_MERCADERIA` | Recibo de mercadería | `/bodega/recibo` | Pasa | **Pasa** (carga; empacar/despachar esperan a Hacienda) | `UAT-F0-02` |
| 32 | `BODEGA.EMPAQUE` | Empaque | `/bodega/empaque` | Pasa | **Pasa** (carga; empacar/despachar esperan a Hacienda) | `UAT-F0-02` |
| 33 | `BODEGA.DESPACHO` | Despacho | `/bodega/despacho` | Pasa | **Pasa** (carga; empacar/despachar esperan a Hacienda) | `UAT-F0-02` |
| 34 | `BODEGA.RUTAS_DE_ENTREGA` | Rutas de entrega | `/bodega/rutas` | Pasa | **Pasa** (carga; empacar/despachar esperan a Hacienda) | `UAT-F0-02` |
| 35 | `CONSIGNACION.TABLERO` | Tablero | `/consignment/dashboard` | Pasa | **Pasa** (F6) | `UAT-F0-02` |
| 36 | `CONSIGNACION.BODEGAS_DE_CONSIGNACION` | Bodegas de Consignación | `/consignment/warehouses` | Pasa | **Pasa** (F6) | `UAT-F0-02` |
| 37 | `CONSIGNACION.AJUSTE_DE_BODEGA_DE_CONSIGNACION` | Ajuste de Bodega de Consignación | `/consignment/adjust` | Pasa | **Pasa** (reposición, ingreso #6, salida #7; #87) | `UAT-F0-02` |
| 38 | `CONSIGNACION.BOLETAS_DE_CONSIGNACION` | Boletas de Consignación | `/consignment/tickets` | Pasa | **Pasa** (F6) | `UAT-F0-02` |
| 39 | `CONSIGNACION.INVENTARIO_FISICO_DE_CONSIGNACION` | Inventario Físico de Consignación | `/consignment/count` | Pasa | **Pasa** (conteo #4 → prefactura; #87) | `UAT-F0-02` |
| 40 | `CONSIGNACION.KARDEX_DE_CONSIGNACION` | Kardex de Consignación | `/consignment/ledger` | Pasa | **Pasa** (kardex coherente con boletas y venta #566) | `UAT-F0-02` |
| 41 | `CONSIGNACION.FACTURACION_DE_CONSIGNACIONES` | Facturacion de Consignaciones | `/consignment/prebill` | Pasa (clave interna) | **Pasa** (prefactura desde conteo OK; facturación bloqueada por Hacienda; #87) | `UAT-F0-02` (compuerta clave) |
| 42 | `CONSIGNACION.ESTADOS_DE_CONSIGNACION` | Estados de Consignación | `/consignment/settlements` | Pasa | **Pasa** (vacío: sin liquidaciones facturadas, bloqueo #73/#74) | `UAT-F0-02` |
| 43 | `VENTAS.FACTURACION` | Facturación (en Ventas) | `/initial/billing` | Pasa (clave interna) | **Parcial** (preventa y cobro OK; emisión rechazada #73/#74; atajo `Venta` #64) | `UAT-F0-02` (alias #3; atajo barra superior `Venta` roto `#64`) |
| 44 | `VENTAS.ABONO_COBRAR` | Abono Cobrar | `/sales/collect` | Pasa (clave interna) | **Solo lectura (diseño)**; el cobro se hace en Cobrar | `3.6` requiere clave interna |
| 45 | `VENTAS.RECIBOS_Y_FALLIDAS` | Recibos y fallidas | `/sales/receipts` | Pasa | **Falla (Sev 3 `#63`)** | `UAT-F3-04` (`Recibo #13` modal OK; filtro omite `PendienteConfirmacion`; Fallidas muestra `Cliente 27/210/92`) |
| 46 | `VENTAS.PERFILES_DE_EMISION` | Perfiles de emisión | `/sales/emission-profiles` | Pasa | **Pasa (con obs.)** | `UAT-F3-05` (D1 y D2 cumplen; obs. menor texto técnico `A0.2` y espacio `D1:`) |
| 47 | `VENTAS.COMISIONES` | Comisiones | `/sales/commissions` | Pasa | **Bloqueado por entorno** (sin facturas aceptadas) | `UAT-F0-02` (catálogo incluye `UAT-RUTA-1128A`) |
| 48 | `VENTAS.TRAMITE_DE_COBRO` | Trámite de cobro | `/sales/collection-process` | Pasa | Parcial / Pendiente F3.6 | `UAT-F0-02` (autocompletado `SUPER VETERINARIA` OK; boleta propia pendiente tras crédito F3.4) |
| 49 | `VENTAS.DEVOLUCIONES` | Devoluciones | `/sales/repayment` | Pasa (clave interna) | **Bloqueado por entorno** (requiere factura aceptada) | `3.7` requiere clave interna |
| 50 | `VENTAS.NOTA_DE_CREDITO_EXTERNA` | Nota de crédito externa | `/sales/external-credit-note` | Pasa | **Parcial (validación Pasa, `#65`)** | `UAT-F3-06` (rechaza FE/AHC no v4.4/sin firma/CABYS); caso financiero queda tras venta interna F3.3 |
| 51 | `PRESUPUESTOS.PROFORMAS_O_COTIZACION` | Proformas o Cotización | `/sales/budgets/proforma` | Pasa | **Pasa (con obs. `#61`)** | `UAT-F3-01` (`Proforma #6` `₡22.600`, sin póliza, PDF OK) |
| 52 | `PRESUPUESTOS.SEGUIMIENTO_COTIZACIONES` | Seguimiento Cotizaciones | `/sales/budgets/seguimiento` | Pasa | **Falla (Sev 2 `#60`, `#61`)** | `UAT-F3-01` (estado `Aceptada` OK tras shift `<select>`; `Recargar` tira circuito Blazor `#60`) |
| 53 | `CATALOGOS.BANCOS` | Bancos | `/parameters/bank` | Pasa | **Pasa (con obs.)** | `UAT-F1-01` (#37, propagado a Contabilidad) |
| 54 | `CATALOGOS.CONFIGURACION_DE_PLAZOS` | Configuración de Plazos | `/parameters/payment-terms` | Pasa | **Pasa (con obs.)** | `UAT-F1-02` (#31) |
| 55 | `CATALOGOS.DENOMINACIONES_DE_MONEDA` | Denominaciones de Moneda | `/parameters/currency-denominations` | Pasa | **Pasa (con obs.)** | `UAT-F1-03` (#30, #31) |
| 56 | `CATALOGOS.FAMILIAS` | Familias | `/parameters/family` | Pasa | **Falla (Sev 2)** | `UAT-F1-04` (#32 SQL NULL Familia; Sub-familia OK) |
| 57 | `CATALOGOS.FORMAS_DE_PAGO` | Formas de Pago | `/parameters/payment-methods` | Pasa | **Pasa (con obs.)** | `UAT-F1-05` (sin baja) |
| 58 | `CATALOGOS.GEOGRAFIA_FISCAL` | Geografía Fiscal | `/parameters/fiscal-geography` | Pasa | **Pasa** | `UAT-F1-06` (solo lectura Hacienda) |
| 59 | `CATALOGOS.IMPUESTOS` | Impuestos | `/parameters/taxes` | Pasa | **Pasa** | `UAT-F1-07` |
| 60 | `CATALOGOS.MONEDAS_FISCALES` | Monedas Fiscales | `/parameters/currencies` | Pasa | **Falla (Sev 2)** | `UAT-F1-08` (#33 IDENTITY_INSERT / no-op) |
| 61 | `CATALOGOS.PRESENTACIONES` | Presentaciones | `/parameters/presentations` | Pasa | **Falla (Sev 2)** | `UAT-F1-09` (#34 Editar duplica) |
| 62 | `CATALOGOS.RUTAS` | Rutas | `/parameters/routes` | Pasa | **Pasa (con obs.)** | `UAT-F1-10` (propagada a Clientes) |
| 63 | `CATALOGOS.TARIFAS` | Tarifas | `/parameters/rates` | Pasa | **Pasa** | `UAT-F1-11` (oculta inactiva en Clientes/Artículos) |
| 64 | `CATALOGOS.TIPOS_DE_BONIFICACION` | Tipos de Bonificación | `/parameters/bonus-types` | Pasa | **Pasa** | `UAT-F1-12` (CRUD completo + eliminar) |
| 65 | `CATALOGOS.TIPOS_DE_COBRO` | Tipos de Cobro | `/parameters/collection-types` | Pasa | **Pasa (con obs.)** | `UAT-F1-13` (sin botón reactivar) |
| 66 | `CATALOGOS.TIPOS_DE_EXONERACION` | Tipos de Exoneración | `/parameters/exemption-types` | Pasa | **Falla (Sev 2)** | `UAT-F1-14` (#35 Editar falla) |
| 67 | `CATALOGOS.TIPOS_DE_FACTURA` | Tipos de Factura | `/parameters/invoice-types` | Pasa | **Pasa** | `UAT-F1-15` (oculta inactivo en Series) |
| 68 | `CATALOGOS.TIPOS_DE_IDENTIFICACION` | Tipos de Identificación | `/parameters/identification-types` | Pasa | **Falla (Sev 3)** | `UAT-F1-16` (#31, #36 inactivo sigue en combos) |
| 69 | `CATALOGOS.UBICACIONES` | Ubicaciones | `/parameters/locations` | No migrada (mockup) | **Bloqueado (mockup)** | `UAT-F0-02` (#29) |
| 70 | `PARAMETROS.USUARIOS` | Usuarios | `/parameters/users` | Pasa | **Pasa (con obs.)** | `UAT-F1-17` (#27) |
| 71 | `PARAMETROS.ROLES` | Roles | `/parameters/role` | Pasa (clave interna) | **Parcial** (compuerta clave interna; matriz no modificada) | `UAT-F0-05` |
| 72 | `PARAMETROS.SURCURSALES` | Surcursales | `/parameters/branch` | Pasa (typo) | **Pasa (con obs.)** | `UAT-F1-17` (#28, #36) |
| 73 | `PARAMETROS.SERIES_DE_FACTURACION` | Series de Facturación | `/parameters/invoice-series` | Pasa | **Pasa** | `UAT-F1-17` |
| 74 | `PARAMETROS.SERIES_OPERATIVAS` | Series operativas | `/parameters/operational-series` | Pasa | **Pasa (con obs.)** | `UAT-F1-17` (#28 toast `Atencion`) |
| 75 | `PARAMETROS.PROPIEDADES_DE_FORMAS_DE_PAGO` | Propiedades de formas de pago | `/parameters/payment-methods-properties` | Pasa | **Pasa** | `UAT-F1-17` |
| 76 | `PARAMETROS.PLANTILLAS_DE_IMPRESION` | Plantillas de impresión | `/parameters/print-templates` | Pasa | **Pasa (con obs.)** | `UAT-F1-17` (#30, #44) |
| 77 | `PARAMETROS.CONFIGURACION_DE_CORREO` | Configuración de correo | `/parameters/mail-settings` | Pasa | **Pasa (revisado)** | `UAT-F1-17` (`smtp.gmail.com:587`) |
| 78 | `PARAMETROS.CONFIGURACION` | Configuración | `/parameters/settings` | Pasa | **Pasa (revisado)** | `UAT-F1-17` (pronto pago `15%`) |
| 79 | `PARAMETROS.EMISORES` | Emisores | `/parameters/issuers` | Pasa | **Pasa (revisado)** | `UAT-F1-17` (`Ticofoodster MD S.R.L`) |
| 80 | `PARAMETROS.BODEGAS` | Bodegas | `/parameters/wineries` | Pasa | **Pasa (con obs.)** | `UAT-F1-17` (#31, #37) |
| 81 | `PARAMETROS.AREAS` | Areas | `/parameters/areas` | No migrada (mockup) | **Bloqueado (mockup)** | `UAT-F0-02` (#29) |
| 82 | `PARAMETROS.CAJAS` | Cajas | `/parameters/cash-registers` | Pasa | **Pasa** | `UAT-F1-17` (cajas libres `#5` y `#6`) |
| 83 | `MODULO_INVENTARIO.MODULO_INVENTARIO` | Módulo Inventario | `/moduloInventario` | Pasa (clave interna) | **No funcional: debe salir del producto** (decisión del usuario, 28/11 16:28; la clave interna abre el panel, pero Qvet tarda ~10 s y no hay datos que probar; #93) | `UAT-F0-02` (compuerta clave) |
| 84 | `COBRANZA.SEGUIMIENTO` | Seguimiento | `/collections/follow-up` | Pasa | **Pasa** (seguimiento #6, interacción, promesa; #92) | `UAT-F0-02` |
| 85 | `COBRANZA.DASHBOARD` | Dashboard | `/collections/dashboard` | Pasa | **Pasa** (F7.3) | `UAT-F0-02` |
| 86 | `COBRANZA.GERENCIAL` | Gerencial | `/collections/management` | Pasa | **Pasa** (F7.3) | `UAT-F0-02` |
| 87 | `COBRANZA.AUTORIZACIONES_DE_CREDITO` | Autorizaciones de crédito | `/collections/credit-authorizations` | Pasa | **Pasa** (F7.3) | `UAT-F0-02` |
| 88 | `COMERCIAL.PARAMETROS` | Parámetros comerciales | `/comercial/parametros` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 89 | `COMERCIAL.CALENDARIO` | Calendario hábil | `/comercial/calendario` | Pasa (4,46 s) | **Pasa** (F7.4) | `UAT-F0-02` |
| 90 | `COMERCIAL.CATALOGOS` | Catálogos comerciales | `/comercial/catalogos` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 91 | `COMERCIAL.CLASIFICACION_CLIENTES` | Clasificación de clientes | `/comercial/clasificacion-clientes` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 92 | `COMERCIAL.CLASIFICACION_ARTICULOS` | Clasificación de artículos | `/comercial/clasificacion-articulos` | Pasa (2,28 s) | **Pasa** (F7.4) | `UAT-F0-02` |
| 93 | `COMERCIAL.COBERTURAS` | Cobertura de vacaciones | `/comercial/coberturas` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 94 | `COMERCIAL.METAS` | Metas de ventas | `/comercial/metas` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 95 | `COMERCIAL.PANEL_METAS` | Panel de metas | `/comercial/panel-metas` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 96 | `COMERCIAL.ATRIBUCION_SAC` | Atribución de ventas del SAC | `/comercial/atribucion-sac` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 97 | `COMERCIAL.FALTANTES` | Mis solicitudes de faltantes | `/comercial/faltantes` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 98 | `COMERCIAL.FALTANTES_COMPRAS` | Abastecimiento de faltantes | `/comercial/faltantes-compras` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 99 | `COMERCIAL.FALTANTES_HISTORIAL` | Historial de faltantes | `/comercial/faltantes-historial` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 100 | `COMERCIAL.VENTA_CRUZADA` | Reglas de venta cruzada | `/comercial/venta-cruzada` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 101 | `COMERCIAL.OPORTUNIDADES_CRUZADA` | Oportunidades de venta cruzada | `/comercial/oportunidades-cruzada` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 102 | `COMERCIAL.ALERTAS` | Centro de alertas | `/comercial/alertas` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 103 | `COMERCIAL.ALERTAS_SUPERVISION` | Supervisión de alertas | `/comercial/alertas-supervision` | Pasa | **Pasa** (F7.4) | `UAT-F0-02` |
| 104 | `MODULO_REPORTES.PANEL_EJECUTIVO` | Panel ejecutivo | `/moduloReportes/panel-ejecutivo` | Pasa | **Falla (Sev 1 `#88`)** cifras contradictorias | `UAT-F0-02` |
| 105 | `MODULO_REPORTES.VENTAS` | Ventas | `/moduloReportes/ventas` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 106 | `MODULO_REPORTES.VENTAS_DETALLE` | Ventas detalle | `/moduloReportes/ventas-detalle` | Pasa | **Ejecutado** (ver #88) | `UAT-F0-02` |
| 107 | `MODULO_REPORTES.VENTAS_ENTRE_HORAS` | Ventas entre horas | `/moduloReportes/ventas-horas` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 108 | `MODULO_REPORTES.COMPORTAMIENTO_DE_CLIENTES` | Comportamiento de clientes | `/moduloReportes/clientes` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 109 | `MODULO_REPORTES.RENTABILIDAD` | Rentabilidad | `/moduloReportes/rentabilidad` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 110 | `MODULO_REPORTES.VENTAS_VS_COMPRAS` | Ventas vs compras | `/moduloReportes/ventas-compras` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 111 | `MODULO_REPORTES.RECUPERACION_DE_CARTERA` | Recuperación de cartera | `/moduloReportes/recuperacion-cxc` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 112 | `MODULO_REPORTES.CUENTAS_POR_COBRAR` | Cuentas por cobrar | `/moduloReportes/cuentas-por-cobrar` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 113 | `MODULO_REPORTES.CUMPLIMIENTO_CABYS` | Cumplimiento CABYS | `/moduloReportes/cabys` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 114 | `MODULO_REPORTES.CUENTAS_POR_PAGAR` | Cuentas por pagar | `/moduloReportes/cuentas-por-pagar` | Pasa | **Falla (Sev 2)** | `UAT-F2-07` (`#51` mezcla CRC/USD, suma bruto en gráficos) |
| 115 | `MODULO_REPORTES.APARTADOS_Y_PRESTAMOS` | Apartados y préstamos | `/moduloReportes/apartados` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 116 | `MODULO_REPORTES.KPI_POR_RUTA_COMERCIAL` | KPI por ruta comercial | `/moduloReportes/kpi-rutas` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 117 | `MODULO_REPORTES.CAJA` | Caja | `/moduloReportes/caja` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 118 | `MODULO_REPORTES.ARQUEOS_Y_CIERRES` | Arqueos y cierres | `/moduloReportes/arqueos-cierres` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 119 | `MODULO_REPORTES.DEPOSITOS` | Depósitos | `/moduloReportes/depositos` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 120 | `MODULO_REPORTES.COMPRAS` | Compras | `/moduloReportes/compras` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 121 | `MODULO_REPORTES.IMPORTACIONES` | Importaciones | `/moduloReportes/importaciones` | Pasa | **Falla (Sev 2/3)** | `UAT-F2-09` (`#53` margen `0,00%`, CSV roto; `#58` filtro ID) |
| 122 | `MODULO_REPORTES.IVA_REPERCUTIDO` | IVA Repercutido | `/moduloReportes/iva-repercutido` | Pasa | **Ejecutado** (0 aceptados; #91) | `UAT-F0-02` |
| 123 | `MODULO_REPORTES.IVA_SOPORTADO` | IVA Soportado | `/moduloReportes/iva-soportado` | Pasa | **Ejecutado** (#88, #91) | `UAT-F0-02` |
| 124 | `MODULO_REPORTES.PRORRATA` | Prorrata | `/moduloReportes/prorrata` | Pasa | **Falla (Sev 2 `#90`)** 30–50 s | `UAT-F0-02` |
| 125 | `MODULO_REPORTES.GASTOS` | Gastos | `/moduloReportes/gastos` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 126 | `MODULO_REPORTES.INVENTARIO` | Inventario | `/moduloReportes/inventario` | Pasa | **Pasa (con `#58`)** | `UAT-F2-12` (`₡3.027.895,27`; 80 con lote; enteros `,00`) |
| 127 | `MODULO_REPORTES.INVENTARIO_ABC` | Inventario ABC | `/moduloReportes/inventario-abc` | Pasa | **Pasa (con `#58`)** | `UAT-F2-12` (enteros `,00`) |
| 128 | `MODULO_REPORTES.ROTACION_DE_INVENTARIO` | Rotación de inventario | `/moduloReportes/rotacion-inventario` | Pasa | **Pasa (con `#58`)** | `UAT-F2-12` (enteros `,00`) |
| 129 | `MODULO_REPORTES.BONIFICACIONES` | Bonificaciones | `/moduloReportes/bonificaciones` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 130 | `MODULO_REPORTES.LOTES_Y_VENCIMIENTOS` | Lotes y vencimientos | `/moduloReportes/lotes` | Pasa | **Falla (Sev 2)** | `UAT-F2-12` (`#57` devuelve `0 registros` en rango 2026–2028) |
| 131 | `MODULO_REPORTES.TRAZABILIDAD` | Trazabilidad | `/moduloReportes/trazabilidad` | Pasa | **Pasa (con `#58`)** | `UAT-F2-12` (32 movs.; `Compras #9` duplicada) |
| 132 | `MODULO_REPORTES.EMPAQUETADO_Y_MAQUILA` | Empaquetado y maquila | `/moduloReportes/empaquetado` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 133 | `MODULO_REPORTES.MERMAS` | Mermas | `/moduloReportes/mermas` | Pasa | **Pasa (con `#58`)** | `UAT-F2-12` (`₡7.500,00` == Mayor `6.1.6.8`; muestra ID `Bodega 14`) |
| 134 | `MODULO_REPORTES.AUDITORIA` | Auditoría | `/moduloReportes/auditoria` | Pasa | **Falla (Sev 2 `#89`)** | `UAT-F0-02` |
| 135 | `CONTABILIDAD.CONFIGURACION_EMISOR` | Configuración emisor | `/accounting/issuer-setup` | Pasa | **Falla (Sev 2)** | `UAT-F0-03` (`#45` NullReferenceException al cambiar sucursal) |
| 136 | `CONTABILIDAD.CATALOGO_CUENTAS` | Catálogo cuentas | `/accounting/chart-of-accounts` | Pasa | **Pasa** (re-tests #8/#9 resueltos) | `UAT-F0-03` (`1.1.2.4` creada, bancos mapeados) |
| 137 | `CONTABILIDAD.DIMENSIONES` | Dimensiones | `/accounting/dimensions` | Pasa | **Pasa** (sin dimensiones) | `UAT-F0-02` |
| 138 | `CONTABILIDAD.PLANTILLAS` | Plantillas | `/accounting/templates` | Pasa | **Pasa** (F8) | `UAT-F0-03` |
| 139 | `CONTABILIDAD.BANDEJA` | Bandeja | `/accounting/inbox` | Pasa | **Pasa** (F8) | `UAT-F0-04` |
| 140 | `CONTABILIDAD.REPROCESO` | Reproceso | `/accounting/reprocessing` | Pasa | **Simulado (#86)** | `UAT-F0-02` |
| 141 | `CONTABILIDAD.DIARIO` | Diario | `/accounting/journal` | Pasa | **Pasa** (F8) | `UAT-F0-02` |
| 142 | `CONTABILIDAD.MAYOR` | Mayor | `/accounting/ledger` | Pasa | **Pasa** (F8) | `UAT-F0-02` |
| 143 | `CONTABILIDAD.AUXILIAR_CXC` | Auxiliar CxC | `/accounting/subledger-ar` | Pasa | **Pasa** (F8) | `UAT-F0-02` |
| 144 | `CONTABILIDAD.AUXILIAR_CXP` | Auxiliar CxP | `/accounting/subledger-ap` | Pasa | **Falla (Sev 1/2)** | `UAT-F2-13` (`#54` compara USD vs CRC; grilla mezcla módulos con `D=C`) |
| 145 | `CONTABILIDAD.AUXILIAR_INVENTARIO` | Auxiliar Inventario | `/accounting/subledger-inventory` | Pasa | **Falla (Sev 1/2)** | `UAT-F2-13` (`#55` omite sobrantes/anulaciones en `LEGADO`; `D=C`) |
| 146 | `CONTABILIDAD.BITACORA` | Bitácora | `/accounting/audit-log` | Pasa | **Ejecutado** (usuario `sistema`; #96) | `UAT-F0-02` |
| 147 | `CONTABILIDAD.CIERRE` | Cierre | `/accounting/close` | Pasa | **Pre-cierre bloqueado (#83); cierre NO ejecutado** | `UAT-F0-03` |
| 148 | `CONTABILIDAD.CIERRE_ANUAL` | Cierre anual | `/accounting/annual-close` | Pasa | **Solo consulta; NO ejecutado** | `UAT-F0-02` |
| 149 | `CONTABILIDAD.APROBACIONES` | Aprobaciones | `/accounting/approvals` | Pasa | **Pasa** (sin solicitudes) | `UAT-F0-02` |
| 150 | `CONTABILIDAD.TIPOS_DE_CAMBIO` | Tipos de cambio | `/accounting/exchange-rates` | Pasa | **Pasa** (tasas Hacienda al 28/11) | `UAT-F0-02` |
| 151 | `CONTABILIDAD.REVALUACION` | Revaluación | `/accounting/revaluation` | Pasa | **Falla (Sev 1 `#85`)** | `UAT-F0-02` |
| 152 | `CONTABILIDAD.PROCESADORES_DE_PAGO` | Procesadores de pago | `/accounting/payment-processors` | Pasa | **Pasa** (sin liquidaciones) | `UAT-F0-02` |
| 153 | `CONTABILIDAD.GASTOS` | Gastos | `/accounting/expenses` | Pasa | **Pasa** (sin gastos) | `UAT-F0-02` |
| 154 | `CONTABILIDAD.DIFERENCIAS_DE_CAJA` | Diferencias de caja | `/accounting/cash-differences` | Pasa | **Pasa** (castigo ejecutado) | `UAT-F0-02` |
| 155 | `CONTABILIDAD.DEDUCIBILIDAD` | Deducibilidad | `/accounting/deductibility` | Pasa | **Pasa** (pólizas con deducible "No") | `UAT-F0-02` |
| 156 | `CONTABILIDAD.RECLASIFICACION_DE_INVENTARIO` | Reclasificación de inventario | `/accounting/inventory-reclassification` | Pasa | **Simulado, no ejecutado** (#95) | `UAT-F0-02` |
| 157 | `CONTABILIDAD.CONCILIACION_CONTRA_EL_MAYOR` | Conciliación contra el mayor | `/accounting/ledger-reconciliation` | Pasa | **Pasa** (F8) | `UAT-F0-02` |
| 158 | `CONTABILIDAD.SALDOS_INICIALES` | Saldos iniciales | `/accounting/opening-balances` | Pasa | **Pasa** (sin cargas; brecha inventario #95) | `UAT-F0-04` |
| 159 | `CONTABILIDAD.PUESTA_EN_MARCHA` | Puesta en marcha | `/accounting/go-live` | Pasa | **Falla (Sev 2 `#94`)** selectores vacíos al navegar | `UAT-F0-03` |
| 160 | `CONTABILIDAD.BALANZA` | Balanza | `/accounting/trial-balance` | Pasa | **Pasa** (F8) | `UAT-F0-02` |
| 161 | `CONTABILIDAD.ESTADO_DE_RESULTADOS` | Estado de resultados | `/accounting/income-statement` | Pasa | **Ejecutado** (#96) | `UAT-F0-02` |
| 162 | `CONTABILIDAD.BALANCE_GENERAL` | Balance general | `/accounting/balance-sheet` | Pasa | **Ejecutado** (#96) | `UAT-F0-02` |
| 163 | `CONTABILIDAD.FLUJO_DE_EFECTIVO` | Flujo de efectivo | `/accounting/cash-flow` | Pasa | **Ejecutado** (cuadra con balance) | `UAT-F0-02` |
| 164 | `CONTABILIDAD.ESTADOS_NIIF_PYMES` | Estados NIIF PYMES | `/accounting/financial-statements` | Pasa | **Ejecutado** (6 pestañas; #96) | `UAT-F0-02` |
| 165 | *(UI extra)* | Catálogo de reportes | `/moduloReportes` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |
| 166 | *(UI extra)* | Comisiones (en Reportes) | `/moduloReportes/comisiones` | Pasa | **Ejecutado** (F9; ver #88) | `UAT-F0-02` |

### 3.2 Flujos y Fases del Plan (0–11)

| Fase / Flujo | Descripción | Estado | Evidencia |
|---|---|---|---|
| **0.1** | Login `darias`, selección sucursal, token ausente en `localStorage`, menú completo | **Pasa** | `UAT-F0-01` |
| **0.2** | Recorrido completo menú (166 accesos), consola y red 4xx/5xx | **Pasa (con 2 mockups)** | `UAT-F0-02` |
| **0.3** | Configuración contable (emisor, catálogo, plantillas, bancos, puesta en marcha, períodos) | **Pasa (configurado con hallazgos `#45`, `#46`)** | `UAT-F0-03` |
| **0.4** | Bandeja línea base (eventos, pólizas, sin contabilizar, diagnóstico) | **Pasa (línea base registrada)** | `UAT-F0-04` |
| **0.5** | Seguridad: usuarios, perfiles, sesiones, roles (compuerta clave interna) | **Parcial (bloqueado Roles por clave)** | `UAT-F0-05` |
| **Fase 1 (1.1–1.3)** | Catálogos (17), Parámetros (13) y Maestros (Clientes, Proveedores, Inventarios) | **Completada (con hallazgos #30–#44)** | `UAT-F1-01` .. `UAT-F1-20` |
| **Fase 2 (2.1–2.8)** | Compras e Inventario (`2.2`–`2.8` completados, incluido `Abono Pagar` con abono en colones y en dólares, #78–#80; `2.1` Importar XML **no ejecutado**: carga de archivo no automatizable; traslado entre sucursales bloqueado por #56) | **Completada salvo `2.1` (hallazgos Sev 1 `#47–#59`, `#78–#80`)** | `UAT-F2-01` .. `UAT-F2-13` |
| **Fase 3 (3.1–3.10)** | Ventas, Facturación y Cobro: proformas, preventas, contado en efectivo/tarjeta, cobro en Cobrar, bandeja de documentos, recibos/fallidas, NC externa, perfiles de emisión, consulta de documentos (#73–#77). **Emisión aceptada por Hacienda: bloqueada por entorno**, por lo que crédito, pronto pago, devolución de venta y nota de crédito/anulación no se pudieron completar (dependen de un comprobante aceptado) | **Parcial (bloqueado por entorno; hallazgos #60–#65, #73–#77)** | `UAT-F3-01` .. `UAT-F3-06` |
| **Fase 4 (4.1–4.7)** | Caja: aperturas #15–#21, arqueos, cierres (cuadre, sobrante, faltante, faltante > tope, castigo), pre-depósitos, depósitos (confirmar / no confirmar), conciliación de caja, reportes de caja (#66–#72, #82) | **Completada con hallazgos** | `UAT-F4-*` |
| **Fase 5 (5.1–5.3)** | Comisiones: pantalla carga y filtra (28/10–28/11, 0 movimientos). La pantalla solo lista facturas **aceptadas y totalmente canceladas**; ninguna factura del día pasó Hacienda (#73/#74), por lo que no se pudo generar ni cortar comisiones (`Cerrar período` deshabilitado). Nota: `KPI de rutas` muestra "Comisión generada 247,92" mientras esta pantalla muestra 0 (criterio distinto: generada vs liquidable) | **Bloqueado por entorno** | `UAT-F5-01` |
| **Fase 6 (6.1–6.4)** | Consignación: reposición de central (Zapote → central, 3 u.), ingreso boleta #6 (2 u. UAT-ART-200), salida/retiro boleta #7 (1 u.), conteo #4 → prefactura (venta #566), Estados, Kardex. Facturación real de la liquidación **bloqueada por entorno** (#73/#74) | **Parcial (hallazgo #87)** | `UAT-F6-01` .. `UAT-F6-05` |
| **Fase 7 (7.1–7.5)** | Bodega (cola, recibo, empaque, despacho, rutas: carga correcta; empacar/despachar esperan a Hacienda); Producción (calculadora y bitácora cargan; **producir bloqueado por datos**: ninguna bodega tiene lotes de los 7 insumos de la fórmula); Cobranza (seguimiento #6 creado sobre factura 817, interacción, promesa de pago ₡50.000, dashboard y gerencial cuadran: cartera darias 136.103,13); Gestión Comercial (16 pantallas cargan; solicitud de faltante registrada); Módulo Inventario (clave OK; Qvet sin peticiones pendientes) | **Pasa con hallazgos (#92, #93)** | `UAT-F7-01` .. `UAT-F7-06` |
| **Fase 8 (8.1–8.8)** | Contabilidad a fondo: Bandeja, Diario, Mayor, Balanza, Conciliación contra el mayor, Pre-cierre (bloqueado #83), Revaluación (#85), Reproceso (#86), Diferencias de caja (castigo), Aprobaciones, Tipos de cambio, Dimensiones (vacío), Procesadores (sin liquidaciones), Gastos (sin gastos), Deducibilidad, Reclasificación (simulada, **no ejecutada**), Saldos iniciales (sin cargas; no se cargó archivo), Puesta en marcha, Catálogo (re-tests #8/#9), Plantillas, Bitácora, Cierre anual (solo consulta), Estado de resultados, Balance, Flujo, NIIF PYMES (6 pestañas) | **Completada con hallazgos #94–#96** | `UAT-F8-01` .. `UAT-F8-25` |
| **Fase 9** | Reportes del módulo (31 pantallas): ejecutados con rango Noviembre 2026 — Panel ejecutivo, Ventas, Ventas detalle, Ventas por hora, Clientes, Rentabilidad, Ventas vs compras, Recuperación cartera, CxC, CxP, Cabys, Apartados, KPI rutas, Caja, Arqueos y cierres, Depósitos, Compras, Importaciones (solo pantalla), IVA repercutido, IVA soportado, Prorrata, Gastos, Inventario, ABC, Rotación, Bonificaciones, Lotes, Trazabilidad, Empaquetado, Mermas, Auditoría. Reportes contables (Balanza, Mayor, Diario, Conciliación) en Fase 8 | **Completada con hallazgos #88–#91** | `UAT-F9-01` .. `UAT-F9-31` |
| **Fase 10 (10.1–10.3)** | Pre-cierre ejecutado (bloqueado, #83) y revaluación/reproceso simulados (#85, #86). **Cierre mensual y cierre anual NO ejecutados**: requieren confirmación humana explícita y el pre-cierre no está en verde | **Parcial (no ejecutado por política)** | — |
| **Fase 11** | Transversales: responsive 768 px (menú lateral como cajón, Clientes en tarjetas) y 375 px (Inventarios y Clientes sin desbordamiento horizontal; Facturación muestra el aviso "Pantalla de escritorio" por diseño Nivel C); rendimiento > 5 s: `Prorrata` (30–50 s, #90), `Consulta Estados Albaranes` (~10 s, #93), selectores de libro (#27); tokens fuera de `localStorage` (sección 2). **No ejecutado:** prueba de denegación con un rol restringido y sucursal sin contabilidad (no se cambió de sesión para no perder las cajas abiertas); revisión sistemática de consola/red HTTP 4xx/5xx solo por observación puntual | **Parcial** | `UAT-F11-*` |

---

## 4. TABLA DE EVIDENCIA POR CASO

| ID Caso | Descripción | Datos usados | Documento / Núm. | Evento (Módulo / Id / Estado) | Póliza (Id / Cuentas / Montos) | Resultado | Notas |
|---|---|---|---|---|---|---|---|
| `UAT-F0-01` | Login `darias`, selección sucursal Costa Pets (`id=3`), revisión `localStorage` y árbol de menú (14 módulos, 181 nodos / 164 hojas + 2 accesos extra) | `darias`, sucursal `Costa Pets (3)` | Sesión `/parameters/sessions` (`28/11/2026 07:45`) | N/A | N/A | **Pasa** | Sin JWT en `localStorage`; menú coincide 100 % con `MenuSeePos`. |
| `UAT-F0-02` | Apertura de los 166 accesos de menú, monitoreo de errores JS/Blazor y peticiones HTTP 4xx/5xx | Navegación completa a `1440×900` | N/A | N/A | N/A | **Pasa** *(con obs.)* | 164 pantallas Blazor reales cargan; 0 errores consola/página/fetch 4xx-5xx; 14 con compuerta `clave interna`; 2 no migradas (`Areas`, `Ubicaciones`). Lentitud inicial `Calendario hábil` (4,46 s), `Clientes` (3,82 s), `Clasificación artículos` (2,28 s). |
| `UAT-F0-03` | Verificación y preparación contable (`Configuración emisor`, `Catálogo cuentas`, `Plantillas`, `Bandeja -> Integridad`, `Cierre`) | Emisor `Ticofoodster MD S.R.L (1)`, Sucursal `CostaPets (3)`, nueva cuenta `1.1.2.4 — BCR UAT colones` | Libro emisor `1` Vigente/Activa; `BAC SJ -> 1.1.2.1`, `BCR UAT -> 1.1.2.4`; **20/20** plantillas `Activa` (vigencia `2026-11-01`); Puesta en marcha `2026-09-30`; Períodos `11/2026` y `12/2026` `Abierto` | N/A | N/A | **Pasa** *(con `#45`, `#46`)* | Línea base original tenía 20/20 plantillas en `Borrador`, `BCR UAT` sin mapear y puesta en marcha vacía. Tras autorización: creada `1.1.2.4`, mapeados ambos bancos, simuladas y activadas 20/20 plantillas (`Diagnóstico: Plantillas completas`), y guardada puesta en marcha `2026-09-30`. En `Configuración emisor`, al cambiar a `UAT-SUC-1128A Edición`, `#45` lanzó `NullReferenceException` y tumbó el circuito SignalR. |
| `UAT-F0-04` | Línea base en `Bandeja`, `Aprobaciones` y `Saldos iniciales` | Libro `Ticofoodster MD S.R.L` | Eventos: `0`; Pólizas: `0`; Sin contabilizar: `Cobro #13` (`2026-11-05`, ₡2.425,32) | 0 eventos en 2026 | 0 pólizas | **Pasa** | `Diagnóstico de plantillas`: 20/20 en error por estar en `Borrador`. `Compras MR rechazado`: `0`. `Aprobaciones`: `Modo Mitigante`, `0` solicitudes, `0` roles asignados. `Saldos iniciales`: `0` cargas. |
| `UAT-F0-05` | Seguridad: `Usuarios` (8 cuentas), `Perfiles` (8), `Roles` (5), `Sesiones`, validación compuerta `Roles` | `darias` (`Super Admin Costa Pets`, `Puede modificar el precio al facturar = false`) | Sesión activa `darias` (`127.0.0.1`) | N/A | N/A | **Parcial (Bloqueado)** | `Roles` bloqueado por `clave interna` (botón `Activar` correctamente deshabilitado si el campo está vacío). Perfiles y roles de los 8 usuarios documentados; prueba de denegación por rol restringido pasa a Fase 1.2 / Fase 11. |
| `UAT-F1-01` | `Catálogos -> Bancos`: validar vacío, crear, editar, inactivar/activar, agregar cuenta bancaria, propagación a Contabilidad | `BCR UAT-CAT-1128A Crédito`, cuenta `CR-UAT-CRC-1128A` (CRC) | Registro banco + cuenta | N/A | N/A | **Pasa (con obs.)** | Apareció inmediatamente en `Contabilidad -> Catálogo cuentas -> Cuentas por banco`. Obs: error vacío cierra modal `Nuevo banco` (#37). |
| `UAT-F1-02` | `Catálogos -> Configuración de Plazos`: validar vacío, crear, editar, deshabilitar | `UAT-PLAZO-1128A` (45 d) → `UAT-PLAZO-1128A Días` (46 d) | Deshabilitado | N/A | N/A | **Pasa (con obs.)** | Envío vacío/0 ignorado en silencio; `Deshabilitar` oculta sin confirmar ni permitir reactivar (#31). |
| `UAT-F1-03` | `Catálogos -> Denominaciones de Moneda`: listar, crear, editar, deshabilitar | `(1, 5, MONEDA)` → `6` | Deshabilitado | N/A | N/A | **Pasa (con obs.)** | Solo colones (`1`) sembrados; UI expone `MONEDA=1` y `ESTADO=True` y pide código numérico (#30, #31). |
| `UAT-F1-04` | `Catálogos -> Familias`: crear/editar/borrar Sub-familia y crear Familia | `UAT-SUBFAM-1128A` (OK y borrada); `UAT-FAM-1128A` (falló) | Error SQL en Familia | N/A | N/A | **Falla (Sev 2)** | `Nueva familia` falla con SQL NULL en `IdUsuarioCreacion` (#32). Sub-familias funcionan; encabezado dice `"Sub-Familiasde"` (#30). |
| `UAT-F1-05` | `Catálogos -> Formas de Pago`: validar, crear, editar | `UAT-FP-1128A` (`UATFP1128A`) → `UAT-FP-1128A Crédito` | Activa | N/A | N/A | **Pasa (con obs.)** | Sin opción de deshabilitar/eliminar; propagada a `Propiedades de formas de pago`. |
| `UAT-F1-06` | `Catálogos -> Geografía Fiscal`: consulta y cascada Provincia → Cantón → Distrito | `SAN JOSE -> SAN JOSE -> CARMEN..SAN SEBASTIAN` | Solo lectura | N/A | N/A | **Pasa** | Cascada Hacienda completa sin errores. |
| `UAT-F1-07` | `Catálogos -> Impuestos`: validar, crear, editar, deshabilitar | `UAT-IMP-1128A` (`99/99`, 1 %) → `UAT-IMP-1128A Tasa` (2 %) | Inactivo | N/A | N/A | **Pasa** | Validación, edición y baja limpias. |
| `UAT-F1-08` | `Catálogos -> Monedas Fiscales`: listar y probar alta con código 0 y código 99 | `UAT-MON-1128A` (99) | Error SQL | N/A | N/A | **Falla (Sev 2)** | Alta inutilizable: `0` no hace nada; `99` expone `IDENTITY_INSERT` en tabla `Monedas`; existentes muestran `SÍMBOLO=0` (#33). |
| `UAT-F1-09` | `Catálogos -> Presentaciones`: crear y editar | `110 \| UAT-PRES-1128A \| Unid` → editar `Kg` | `110` y duplicado `111` | N/A | N/A | **Falla (Sev 2)** | `Editar` duplica creando código `111` en lugar de actualizar `110`; sin opción de baja; faltan tildes (#34). |
| `UAT-F1-10` | `Catálogos -> Rutas`: validar, crear, desactivar/reactivar, editar, propagar a Clientes | `UAT-RUTA-1128A` → `UAT-RUTA-1128A Región` (5 % ag / 4 % SAC) | Activa | N/A | N/A | **Pasa (con obs.)** | Propagada al selector de `Clientes`. Inactivas solo tienen `Editar ruta`. |
| `UAT-F1-11` | `Catálogos -> Tarifas`: validar, crear, editar, inactivar y verificar ocultamiento | `UAT-TAR-1128A` (orden 6) → `UAT-TAR-1128A Catálogo` | Inactiva | N/A | N/A | **Pasa** | Confirmado que `Inactiva` NO aparece en `Clientes` ni `Inventarios`. |
| `UAT-F1-12` | `Catálogos -> Tipos de Bonificación`: CRUD completo | `UAT-BON-1128A` → `Promoción` → inhabilitado → eliminado | Eliminado | N/A | N/A | **Pasa** | Ciclo completo crear, editar, inactivar, activar y eliminar limpio. |
| `UAT-F1-13` | `Catálogos -> Tipos de Cobro`: validar, crear, editar, deshabilitar | `UAT-TCOB-1128A` → `UAT-TCOB-1128A Créditos` | Inactivo | N/A | N/A | **Pasa (con obs.)** | No ofrece botón para reactivar desde fila. |
| `UAT-F1-14` | `Catálogos -> Tipos de Exoneración`: crear y editar | `98 \| UAT-EXO-1128A` | Activa | N/A | N/A | **Falla (Sev 2)** | `Editar` falla siempre: `"IdTipoExoneracion es obligatorio."` (#35). Semilla trae `01` duplicado. |
| `UAT-F1-15` | `Catálogos -> Tipos de Factura`: filtrar, validar, crear, editar e inactivar | `7 \| UAT-TFAC-1128A` → `UAT-TFAC-1128A Crédito` | Inactivo | N/A | N/A | **Pasa** | Inactivo queda correctamente oculto en `Series de Facturación`. |
| `UAT-F1-16` | `Catálogos -> Tipos de Identificación`: crear, editar, desactivar y verificar combos | `UAT-TID-1128A` (`98`) → `UAT-TID-1128A Jurídica` | Inactivo | N/A | N/A | **Falla (Sev 3)** | Envío vacío en silencio (#31); aun `Inactivo`, sigue apareciendo en combos de `Surcursales` y `Clientes` (#36). |
| `UAT-F1-17` | `Parámetros` (10 pantallas operativas sin clave): `Usuarios`, `Surcursales`, `Series Facturación`, `Series Operativas`, `Propiedades FP`, `Plantillas impresión`, `Correo`, `Configuración`, `Emisores`, `Bodegas`, `Cajas` | `UAT-USR-1128A`, `UAT-SUC-1128A Edición` (`FE 002`), `UAT-SER-1128A Suc2 Edit` (`00103`), `UAT-SO2`, `UAT-PLT-1128A`, `UAT-BOD-1128B`, `UAT-BOD-SUC2`, Caja `99` (quitada) | Todos creados/editados | N/A | N/A | **Pasa (con obs.)** | `Roles` bloqueado por clave; `Areas` mockup (#29); `Bodegas` dio `DotNetObjectReference` al cerrar rápido (#37) y oculta bajas (#31); `Plantillas` no cierra/avisa al guardar (#44). |
| `UAT-F1-18` | `Maestros -> Clientes`: filtro con tildes, validar, crear Contado/Crédito/Exonerado/DIMEX, editar, sucursales, carta exoneración, `Desactivar`/`Activar`, `Exportar CSV` | `900011128` (`UAT-CLI-1128A Contado`), `900011129` (`UAT-CLI-1128B`), `900011130` (`UAT-CLI-1128C`), `900011131` (`UAT-CLI-1128D` x2) | 5 registros activos (incl. dup `900011131`) | N/A | N/A | **Falla (Sev 2)** | `Ver detalle` de `900011128` muestra historial ajeno (`Ventas 3...`) (#38); sucursales pierden tel/correo y faltan en detalle (#39); `Desactivar` falla en `900011128` (`Parameter 'entity'`) y no inactiva `900011129`/`900011131` (#40); acepta cédula duplicada; `Carta exoneración` pide tipo numérico y rechaza `AL-UAT-EXO-1128C`. `Exportar CSV` y búsqueda con tildes OK. |
| `UAT-F1-19` | `Maestros -> Proveedores`: filtro con tildes, validar, crear CRC/USD con cuentas bancarias, editar, `Ver`, `Deshabilitar`/`Activar`, `Exportar CSV` | `3102991128` (`UAT-PROV-1128A CRC` c/ `CR-PROV-CRC-1128A`), `3102991129` (`UAT-PROV-1128B` c/ `CR-PROV-USD-1128B`) | Activos | N/A | N/A | **Pasa (con obs.)** | Alta/edición/cuentas bancarias/baja-alta/CSV funcionan; el alta no devuelve código (#44); modal cierra tras error de validación (#37); faltan tildes en `Ver` (#28). |
| `UAT-F1-20` | `Maestros -> Inventarios`: revisar `002` (#6), `Revisar CABYS` (10 alertas), filtros `Tipo`/`Estado`/`Tipo artículo`, validar, crear alfanuméricos y numéricos, `Bonificación`, `Lotes`, editar, `Desactivar` | `UAT-REG-1128`, `UAT-ART-1128A..D`, `UAT-SRV-1128`, `200`..`204`, lote `UAT-LOT-1128C` | 11 artículos UAT creados | N/A | N/A | **Falla (Sev 2)** | `#6` persiste (`002` sigue Tipo 3 y su tab `Existencias` falla #44); códigos alfanuméricos fallan al editar (`Cod Articulo requerido o incorrecto` #41); `Bonificado`/`Servicio` no se guardan al crear (#42); `Desactivar` falla en nuevos (`Error, no se encontro el inventario` #43). En `200`..`204` numéricos: edición, `Bonificación`, `Lotes` y `Servicio` funcionan tras re-editar. Además `Ver detalle` sin imagen arroja `NullReferenceException` (#59). |
| `UAT-F2-01` | `Compras -> Compra`: compra con fecha futura `2026-12-15` y compra Contado `UAT-CMP-1128G` | `UAT-PROV-1128A CRC`, `UAT-CMP-1128A` (Contado `2026-12-15`), `UAT-CMP-1128G` (Contado) | `Compras #3` (`₡30.510`), `Compras #12` (`₡6.780`) | `CompraRegistrada` `Compras #3` (`Error — requiere acción`: fecha posterior); `Compras #12` (`Contabilizado`) | `#12`: D `1.1.6.1.4` `6.000`, D `6.1.6.12` `780`, **C `2.1.1.1` `6.780`** | **Falla (Sev 1)** | Compras Contado (`#3` y `#12`) acreditan `2.1.1.1 CxP` y aparecen en `Cuentas por pagar` (#47). `#3` rechazado por fecha futura en contabilidad deja registro operativo abierto en CxP. |
| `UAT-F2-02` | `Compras -> Compra`: crédito sin XML (`#7`), crédito (`#8`), USD anulada (`#9`) y USD tipo cambio `447,41` (`#11`) | `UAT-CMP-1128B` (`₡17.797,50`), `#8` (`₡13.560`), `UAT-CMP-1128C` (`$56,50`), `UAT-CMP-1128F` (`$56,50`) | `Compras #7`, `#8`, `#9` (anulada), `#11` | `CompraRegistrada` `#7/#8/#9/#11` + `CompraAnulada` `#9` (`Contabilizado`) | `#7` `17.797,50`; `#8` `13.560,00`; **`#9` `15.167.199,00` D/C neto `0`**; `#11` D `22.370,50`+`2.908,16` vs C `25.278,67` | **Falla (Sev 1)** | `#9` multiplicó USD erróneamente (`₡15,17 M`) antes de anularse y duplicó líneas en Kardex (`Trazabilidad`); `#11` muestra descuadre visual de `₡0,01` en `Diario` vs `Balanza` (`#47`). PDF `/documentos/compra/7/pdf` OK en importes pero rotula `"Cliente:"` (#49). |
| `UAT-F2-03` | `Compras -> Compra` + `Documentos aceptados`: factura con clave Hacienda `00100001010000011281` y MR `Rechazado` | `UAT-PROV-1128A CRC`, clave `50628...9991` | `Compras #10` (`₡13.560,00`), `MR = Rechazado` en Hacienda | `CompraRegistrada` `Compras #10` (`Contabilizado`) | D `1.1.6.1.4` `12.000`, D `6.1.6.12` `1.560`, C `2.1.1.1` `13.560` | **Falla (Sev 1)** | Pese a tener `MR = Rechazado` en Hacienda, se contabilizó automáticamente y `Bandeja -> Integridad -> Compras con Mensaje Receptor rechazado` muestra `"Ninguna pendiente"` (#50). `Historial` muestra hora UTC `15:22`. Falta 2.1 importar XML puro tras clave interna. |
| `UAT-F2-04` | `Compras -> Devoluciones compra`: devolución parcial de `#7` y devolución total de `#8` | `UAT-DEV-1128A` (2,5 u de `202`), `UAT-DEV-1128B` (total `#8`) | `DEV-1` (`-₡4.237,50`), `DEV-2` (`-₡13.560,00`) | **SIN EVENTO** (aparecen en `Documentos sin contabilizar` como `"Pago a proveedor"`) | **Sin póliza** (`2.1.1.1` y `1.1.6.1.4` sin reverso: `-₡17.797,50`) | **Falla (Sev 1)** | No genera evento contable e introduce registros falsos `Pago a proveedor` sin evento que bloquean el cierre (#48). PDF `DEV-1` (`/documentos/devolucion-compra/1/pdf`) imprime PK `368` en `CÓDIGO` en lugar de `202` y `"Cliente:"` (#49). |
| `UAT-F2-05` | `Compras -> Cuentas por pagar` y `Reportes -> Cuentas por pagar` + PDF | Deudas CRC y USD (`#3,#7,#8,#10,#11,#12`, `IMP-1`, `DEV-1`, `DEV-2`) | 6 pendientes (`Saldo 64.516,50`, PDF HTTP 200) | N/A | N/A | **Falla (Sev 2)** | Sin columna de moneda, suma CRC + USD (`64.516,50`), incluye compras Contado (`#3`, `#12`) y en gráficos suma `MONTO ORIGINAL` (`68.754,00`) ignorando `DEV-1` (#51). |
| `UAT-F2-06` | `Orden de compra manual` → `Consultar Pedidos` (`Recibir todo`, `Correo`, `Incluir cerradas`, PDF) | `UAT-PROV-1128A CRC`, `UAT-ART-200` × 5 (`₡2.256,25`) | `Orden de compra N.º 2` (`₡11.281,25`), `Entregado` | N/A (sin evento, esperado) | Sin póliza (esperado) | **Falla (Sev 2)** | Recepción y correo (`uat-prov-a@example.com`) OK, pero tabla y PDF `/documentos/orden-compra/2/pdf` imprimen PK `366` en `CÓDIGO` en vez de `200`, rotulan `"Cliente:"`, `"Elaborado por: sistema"` y parten decimales (#52). |
| `UAT-F2-07` | `Compras -> Importaciones`: alta USD + costos + documentos obligatorios + cierre + `Reportes -> Importaciones` | `UAT-IMP-1128A`, `DUA-1128A`, `UAT-PROV-1128D USD` (`$50×515=₡25.750`), `UAT-ART-200`×10 (`Zapote`), Flete `₡2.000`, PROCOMER `₡500`, Ley 6946 `₡250`, IVA aduanal `₡3.350`, PDFs DUA/Fac | `Importación #1` (`Cerrada`, `₡28.500,00`, costo prom. `200`: `₡2.586,11`) | `ImportacionCerrada` `Importaciones #1` (`Contabilizado`) | D `1.1.6.1.4` `28.500`, D `1.1.7.1` `3.350`, **C `2.1.1.1` `31.850`** | **Falla (Sev 1)** | Bloqueó cierre sin DUA/Factura y actualizó Kardex/CPP bien, pero acreditó logística e IVA aduanal (`+₡6.100`) a `2.1.1.1` causando descuadre de `-₡31.800` en `Auxiliar CxP`; deja activo `Agregar costo` tras cerrar; reporte muestra `Margen 0,00%` y CSV roto (#53). |
| `UAT-F2-08` | `Pretoma` → `Toma Física` (6 escenarios): sobrante, faltante, mixta, cuadra, anular toma aprobada, materia prima c/ lote | `UAT-BOD-1128B (14)`: `Pretomas #10–#15`, `Tomas #2–#7`, arts `202`, `200`, `UAT-ART-1128D` (`UAT-LOT-1128MP`) | `Tomas #2–#7` (`ANU-6` anulada) | `#2/#3/#4/#6/#7`: `AjusteInventario` (`Contabilizado`); `#5`: `NoAplicable`; `#6` rev.: `AjusteInventarioAnulado` | `#2` D `1.1.6.1.4`/C `4.2.1.2` `3.000`; `#3` D `6.1.6.8`/C `1.1.6.1.4` `4.500`; `#4` **1 póliza 4 líneas** `8.172,22`; `#6` `+1.500`/`-1.500`; `#7` **D `1.1.6.1.1`**/C `4.2.1.2` `1.600` | **Pasa (con `#55`)** | **`#1` corregido** (sobrantes contabilizan a `4.2.1.2`), mixta va en una póliza, cuadra es `NoAplicable`, anulación revierte saldo y reapertura pretoma, y `Materia prima` usa `1.1.6.1.1`. Obs: modal dice `"(= id de la toma)"` e `Imprimir` no descarga (#55). |
| `UAT-F2-09` | `Traslado entre bodegas`: stock negativo, misma sucursal (`Zapote -> UAT-BOD-1128B`) y entre sucursales | `UAT-ART-200` (`Zapote` 10 u → 99 bloqueado; 2 u trasladadas; `UAT-BOD-SUC2`) | `Traslado #2` (PDF HTTP 200, `141 KB`) | N/A (sin evento en misma sucursal, esperado) | Sin póliza (esperado) | **Parcial (con `#56`)** | Stock negativo bloqueado y traslado misma sucursal `TRA-2` (`₡5.172,22`) OK. Entre sucursales bloqueado por no poder asignar emisor a `UAT-SUC-1128A` (`#45`) aunque el combo lista su bodega (#56). |
| `UAT-F2-10` | Reportes Inventario (6): `Existencias y lotes`, `Mermas`, `Trazabilidad`, `ABC y Pareto`, `Rotación y reorden`, `Vencimiento de lotes` | Movimientos de Fase 2 en `CostaPets` y `UAT-BOD-1128B` | Stock `₡3.027.895,27` (`5.200` u / `80` c/lote); Mermas `₡7.500` == `Mayor 6.1.6.8` | N/A | Mayor `1.1.6.1.4 = 97.292,72`, `1.1.6.1.1 = 1.600,00`, `6.1.6.8 = 7.500,00`, `4.2.1.2 = 9.772,22` | **Falla (Sev 2)** | `Existencias`, `Mermas` (`₡7.500` exactos) y `Trazabilidad` cuadran operativamente (dif. vs Mayor por saldos iniciales sin cargar); **`Vencimiento de lotes` devuelve `0 registros`** en rango `2026–2028` pese a 80 u en 2027 (#57). Conteos enteros muestran `,00` y `Compras #9` se duplica en Kardex (#58). |
| `UAT-F2-11` | `Auxiliar CxP`, `Auxiliar Inventario` y conciliación contra `Mayor` y `Balanza` (`11/2026`) | `Ticofoodster MD S.R.L`, período `11/2026` | 14 pólizas en `Diario` / `Balanza` (`30.463.496,39`) | 15 eventos en Bandeja (13 Contabilizado, 1 Error `#3`, 1 NoAplicable `#5`) | Balanza cuadra en total; `2.1.1.1 = 108.826,16`, `6.1.6.12 = 8.855,67`, `1.1.7.1 = 3.350,00` | **Falla (Sev 1/2)** | `Auxiliar CxP` compara USD vs CRC y muestra `D=C` mezclando `Inventario` (#54); `Auxiliar Inventario` omite sobrantes y anulaciones en `LEGADO` (#55); `Diario` vs `Balanza` difieren en `₡0,01` por `#11` (#47). |
| `UAT-F3-01` | `Proformas o Cotización` → `Seguimiento Cotizaciones` (crear, PDF A4, editar estado, filtrar, recargar, validar ausencia de póliza) | `UAT-CLI-1128A Contado` (`900011128`), `Validez = 15`, `UAT-PROF-1128A`, art `200` × 2 | `Proforma #6` (`₡22.600,00`, PDF `/documentos/presupuesto/6/pdf` `138 KB`), `Aceptada` | **Sin evento** (esperado) | **Sin póliza** (esperado) | **Falla (Sev 2 `#60`, `#61`)** | PDF muestra totales/código `200` bien (rotula `"Cliente\nCliente:"` y `"Validez (dias)"`). En `Seguimiento`, primer cambio de `<select>` tras `PENDIENTE` desplaza índice a `Rechazada` (`#61`) y botón `Recargar` tira circuito Blazor `ObjectDisposed` (`#60`). |
| `UAT-F3-02` | `Bandeja de documentos` (`/initial/documents`): consulta multi-pestaña (`01/08/2026`+, `Incluir anulados`), detalle, estatus contable, opciones fiscales y PDF A4 `#561` | Facturas históricas (`#5`, `#12`, `#1`, `#4`, `#3`, `#2`, `#1414`) | `Factura #5` (`2.425,32`), PDF `/documentos/factura-electronica/561/pdf` OK | Sin evento (Hacienda rechazó firma emisor) | N/A | **Falla (Sev 2 `#62`)** | PDF A4 `#561` imprime importes y lote correctos (rotula `"Cliente\nCliente:"`). Pero modal `Detalle del documento` muestra `Moneda: —`, `Subtotal gravado: 0,00`, `Subtotal exento: 0,00`, ID de artículo `4` y desfase de `+2h` vs `Fallidas`/`Envíos` (`#62`). |
| `UAT-F3-03` | `Envíos de correo` y `Alertas`: detalle, receptor real en FE, reenvío a correo alterno y alertas de rechazo | `ORDEN-COMPRA-2` (`uat-prov-a@example.com` → `uat-reenvio@example.com`) | `OrdenCompra` reencolado (`Pendiente 0/5`) | N/A | N/A | **Pasa (con obs. `#65`)** | `FacturaElectronica` muestra cliente real; reenvío a `uat-reenvio@example.com` reencola bien tras pulsar `Tab` (`@bind` en `onchange`); `Alertas` lista rechazo `#10` con formato decimal US (`12,384.80`); `Emisor (id)` expone ID numérico (`#65`). |
| `UAT-F3-04` | `Recibos y fallidas`: listado `Recibos emitidos`, detalle `Recibo #13` y pestaña `Operaciones fallidas` (6) | Rango `2026-08-01`+, `Recibo #13`, `#14` (`PendienteConfirmacion`), `MensajeReceptor` `#10` | `Recibo #13` (`₡2.425,32`, vuelto `₡574,68`); 6 fallidas | N/A | N/A | **Falla (Sev 3 `#63`)** | Detalle `Recibo #13` correcto con botón `Imprimir PDF`. Filtro `Estado` omite `PendienteConfirmacion` (aun existiendo `Recibo #14`), y `Operaciones fallidas` muestra `Cliente 27/210/92` (IDs crudos) (`#63`). |
| `UAT-F3-05` | `Perfiles de emisión`: reglas `D1` (NC del ámbito) y `D2` (tiquete no crédito) en `CostaPets` y `UAT-SUC-1128A Edición` | `Ticofoodster MD S.R.L`, `CostaPets` (`Todas`/`Crédito`) y `UAT-SUC-1128A` | Series `#24–#32,#38` y `#39` | N/A | N/A | **Pasa (con obs.)** | `D1` valida `#30` única activa y advierte falta de NC en sucursal `4`; `D2` bloquea Tiquetes `#29/#31` en Crédito. Obs. menor: expone `"decisión A0.2"`, `"D1:"` sin espacio y `"D2"`. |
| `UAT-F3-06` | `Nota de crédito externa`: validación de XML v4.4 (`FE` + `AHC`) + atajo superior `Venta` (`/initial/billing/1`) | `FE-UAT-TEST.xml` + `AHC-UAT-RECHAZADO.xml` | Rechazo validado (0 creadas); `/initial/billing/1` caído | N/A | N/A | **Falla (Sev 2 `#64`)** | `NC externa` bloquea archivos inválidos con 6 validaciones claras (obs. menor texto vacío en emisor `#65`). Atajo superior `Venta` (`/initial/billing/1`) cae en `PantallaPendiente` (`:3000`) en vez de `/initial/billing` (`#64`). |

---

## 5. HALLAZGOS (nuevos, desde #27)

### #27 — Selectores de Libro Contable y pantalla Usuarios muestran opciones vacías ~2–3 s sin indicador de carga
- **Severidad:** 3 (Medio — UX / Rendimiento)
- **Módulo:** Contabilidad (`AppSelectorLibroContable`) / Parámetros (`Usuarios`)
- **Pasos para reproducir:**
  1. Navegar a `/accounting/go-live`, `/accounting/approvals`, `/accounting/issuer-setup` o `/accounting/chart-of-accounts` (o `/parameters/users`).
  2. Observar los selectores `Empresa` / `Emisor` (o la tabla de usuarios) durante los primeros 1,5–2,5 segundos tras montar la pantalla.
- **Resultado esperado:** Indicador visible de carga (`Cargando...` / spinner) o estado bloqueado mientras terminan las llamadas asíncronas iniciales al API.
- **Resultado real:** Los selectores permanecen en `Seleccione...` sin indicación de carga durante ~2–3 segundos hasta que hidratan `Ticofoodster MD S.R.L`; `Calendario hábil` tarda 4,46 s y `Clientes` 3,82 s.
- **Mensaje de error exacto:** Ninguno (comportamiento silencioso).
- **Documento/evento/póliza afectados:** N/A.
- **Impacto contable:** ₡0,00 (riesgo de que el usuario re-navegue o crea que no hay libro contable configurado).
- **Propuesta de corrección:** Mostrar estado `Cargando...` o spinner en `AppSelectorLibroContable` y consultas pesadas mientras `OnInitializedAsync` está en curso.

### #28 — Errores de ortografía y tildes en menú, encabezados y diálogos
- **Severidad:** 4 (Cosmético)
- **Módulo:** Parámetros / Consignación / Shell de pestañas
- **Pasos para reproducir:**
  1. Abrir el menú lateral bajo `Parametros` y observar la entrada `Surcursales` (`/parameters/branch`) y `Areas` (`/parameters/areas`).
  2. Abrir `Consignación -> Facturacion de Consignaciones` (`/consignment/prebill`).
  3. Abrir el diálogo de cerrar pestañas o revisar el banner responsivo `.seepos-solo-escritorio-aviso`.
- **Resultado esperado:** Ortografía correcta en español (`Sucursales`, `Áreas`, `Facturación de Consignaciones`, `Se cerrarán todas las pestañas abiertas.`, `Ábrala desde un equipo de escritorio.`).
- **Resultado real:** Textos sin tilde y error tipográfico `Surcursales` (en menú, miga de pan y encabezado `<h1>`).
- **Mensaje de error exacto:** Textos literales en UI: `"Surcursales"`, `"Areas"`, `"Facturacion de Consignaciones"`, `"Se cerraran todas las pestanas abiertas."`, `"Abrala desde un equipo de escritorio."`.
- **Documento/evento/póliza afectados:** N/A (nota: cambiar títulos del menú requiere actualizar códigos/semilla de seguridad según `MenuSeePos.cs`).
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Corregir textos en etiquetas visibles/diálogos; para entradas de menú coordinar con la semilla de permisos.

### #29 — Pantallas `Areas` y `Ubicaciones` sin migrar muestran aviso de legado sin respuesta
- **Severidad:** 3 (Medio — Cobertura, documentado como fuera de alcance/mockup en `CLAUDE.md`)
- **Módulo:** Parámetros (`Areas`) y Catálogos (`Ubicaciones`)
- **Pasos para reproducir:**
  1. En el menú lateral abrir `Parametros -> Areas` (`/parameters/areas`) o `Parametros -> Catálogos -> Ubicaciones` (`/parameters/locations`).
- **Resultado esperado:** Pantalla Blazor funcional (o retiro del menú si no aplica en web).
- **Resultado real:** Renderiza `PantallaPendiente` intentando sondear la SPA React heredada (`:3000`), mostrando aviso de servicio legado sin respuesta.
- **Mensaje de error exacto:** Aviso de pantalla pendiente (`PantallaPendiente`) por URL legada sin respuesta.
- **Documento/evento/póliza afectados:** N/A.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Definir si se migran como catálogos simples o se ocultan/retiran del menú si son mockups heredados obsoletos.

### #30 — Catálogos, Plantillas y Cartas de Exoneración exponen IDs internos y entradas numéricas manuales en UI
- **Severidad:** 3 (Medio — UX / Usabilidad)
- **Módulo:** Catálogos (`Denominaciones de Moneda`, `Familias`), Parámetros (`Plantillas de impresión`), Clientes (`Carta de exoneración`)
- **Pasos para reproducir:**
  1. Abrir `/parameters/currency-denominations`: observar columnas `MONEDA` y `ESTADO` y el campo `Código moneda` del modal.
  2. Abrir `/parameters/print-templates` (Emisor `Ticofoodster MD S.R.L`): observar columna `SERIE` y botones de acción de cada fila.
  3. Abrir `Clientes -> Ver detalle -> Agregar carta` y observar el campo `Tipo de exoneración`.
  4. Abrir `/parameters/family` y observar el encabezado de sub-familias.
- **Resultado esperado:** Nombres legibles en lugar de IDs internos, selectores desplegables en vez de códigos numéricos manuales, botones con `title`/`aria-label`, y espaciado correcto.
- **Resultado real:** `Denominaciones` muestra `1` / `True` y pide `Código moneda` numérico; `Plantillas` muestra IDs internos `27`, `19`, `17` y botones sin nombre accesible; `Nueva carta de exoneración` pide `Tipo de exoneración` como `<input type="number">` en vez de lista de `Tipos de Exoneración`; `Familias` muestra `"Sub-Familiasde Costa Pets"`.
- **Mensaje de error exacto:** Textos literales `"1"`, `"True"`, `"27"`, `"Sub-Familiasde Costa Pets"`.
- **Documento/evento/póliza afectados:** N/A.
- **Impacto contable:** ₡0,00 (riesgo de elegir ID incorrecto al crear denominaciones o exoneraciones).
- **Propuesta de corrección:** Mapear descripciones en tabla, sustituir inputs numéricos de llaves foráneas por `<select>`, añadir `title`/`aria-label` a botones de icono y corregir el espacio en `"Sub-Familias de"`.

### #31 — Envío vacío/en cero ignorado en silencio y bajas sin confirmación ni reactivación en Catálogos y Bodegas
- **Severidad:** 3 (Medio — Validación y control operativo)
- **Módulo:** Catálogos (`Plazos`, `Denominaciones`, `Monedas Fiscales`, `Tipos de Identificación`, `Tipos de Cobro`), Parámetros (`Bodegas`), Clientes (`Carta de exoneración`)
- **Pasos para reproducir:**
  1. Abrir `Nueva/Agregar` en `Plazos`, `Denominaciones`, `Monedas Fiscales` (`Código=0`), `Tipos de Identificación` o `Carta de exoneración` y pulsar `Guardar` con campos vacíos o en `0`.
  2. En `Plazos`, `Denominaciones` o `Bodegas`, pulsar `Deshabilitar` en una fila.
  3. En `Tipos de Cobro` o `Rutas`, inactivar un registro y buscar un botón directo de reactivación en la rejilla.
- **Resultado esperado:** Mensaje de validación explícito al enviar datos inválidos; diálogo de confirmación antes de deshabilitar y filtro/botón para consultar y reactivar inactivos.
- **Resultado real:** `Guardar` ignora en silencio sin aviso; `Deshabilitar` oculta inmediatamente sin confirmar ni vista de inactivos (`Plazos`, `Denominaciones`, `Bodegas`); `Tipos de Cobro` marca `Inactivo` sin botón para reactivar.
- **Mensaje de error exacto:** Ninguno (fallo silencioso).
- **Documento/evento/póliza afectados:** N/A.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Añadir validación visible en todos los formularios, confirmar bajas con `IServicioDialogos` y ofrecer filtro `Ver inactivos` + botón `Activar`.

### #32 — `Familias -> Nueva familia` falla con error técnico SQL (`IdUsuarioCreacion` NULL)
- **Severidad:** 2 (Alto — Funcionalidad principal falla)
- **Módulo:** Catálogos → Familias (`/parameters/family`)
- **Pasos para reproducir:**
  1. Abrir `/parameters/family`, pulsar `Nueva familia`.
  2. Llenar descripción `UAT-FAM-1128A` y pulsar `Guardar`.
- **Resultado esperado:** Creación exitosa de la familia con usuario de sesión asignado en servidor.
- **Resultado real:** Falla el guardado exponiendo una excepción SQL cruda en el diálogo modal.
- **Mensaje de error exacto:** `"Cannot insert the value NULL into column 'IdUsuarioCreacion', table 'CostaPetsPOSStaging.dbo.Familia'; column does not allow nulls. INSERT fails."`
- **Documento/evento/póliza afectados:** N/A (`Sub-familias` sí crean, editan y eliminan correctamente).
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Asignar `IdUsuarioCreacion` desde el contexto de usuario autenticado en el endpoint del API y ocultar excepciones SQL tras mensajes de negocio.

### #33 — `Monedas Fiscales -> Nueva moneda` inutilizable (error SQL `IDENTITY_INSERT` / no-op con `0`)
- **Severidad:** 2 (Alto — Funcionalidad principal falla)
- **Módulo:** Catálogos → Monedas Fiscales (`/parameters/currencies`)
- **Pasos para reproducir:**
  1. Abrir `/parameters/currencies` (observar también que `COLON` y `DOLAR` muestran `SÍMBOLO = 0`).
  2. Pulsar `Nueva moneda`, dejar `Código = 0` y pulsar `Guardar`: no ocurre nada.
  3. Escribir `Código = 99`, nombre `UAT-MON-1128A` y pulsar `Guardar`.
- **Resultado esperado:** Alta de moneda fiscal sin pedir llave `IDENTITY` manual o aceptando código sin error SQL, mostrando símbolo real (`₡`, `$`).
- **Resultado real:** Con `0` es no-op silencioso; con `!= 0` lanza excepción SQL cruda.
- **Mensaje de error exacto:** `"Cannot insert explicit value for identity column in table 'Monedas' when IDENTITY_INSERT is set to OFF."`
- **Documento/evento/póliza afectados:** N/A.
- **Impacto contable:** ₡0,00 (impide administrar monedas adicionales desde pantalla).
- **Propuesta de corrección:** Omitir o hacer autogenerado el ID en el INSERT de `Monedas` y corregir la columna `Símbolo` en el DTO/semilla.

### #34 — `Presentaciones -> Editar` duplica el registro en lugar de actualizarlo
- **Severidad:** 2 (Alto — Corrompe catálogo por duplicación)
- **Módulo:** Catálogos → Presentaciones (`/parameters/presentations`)
- **Pasos para reproducir:**
  1. Abrir `/parameters/presentations` y crear `UAT-PRES-1128A` (`Unid`) → queda con código `110`.
  2. Pulsar `Editar` sobre la fila `110`, cambiar a `Kg` y pulsar `Guardar`.
- **Resultado esperado:** Se actualiza la fila `110` a `Kg`.
- **Resultado real:** Se conserva `110 | UAT-PRES-1128A | Unid` y se inserta una fila nueva duplicada `111 | UAT-PRES-1128A | Kg` (propagándose ambas a `Inventarios`). Además no existe opción de deshabilitar/eliminar y faltan tildes (`CODIGO`, `PRESENTACION`, `Editar presentacion`).
- **Mensaje de error exacto:** Ninguno (ejecuta INSERT en vez de UPDATE).
- **Documento/evento/póliza afectados:** Registros `110` y `111` en catálogo de Presentaciones.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Enviar `IdPresentacion`/`CodPresentacion` existente al endpoint de actualización (`PUT`) y habilitar baja/inactivación.

### #35 — `Tipos de Exoneración -> Editar` siempre falla con `IdTipoExoneracion es obligatorio`
- **Severidad:** 2 (Alto — Funcionalidad principal falla)
- **Módulo:** Catálogos → Tipos de Exoneración (`/parameters/exemption-types`)
- **Pasos para reproducir:**
  1. Abrir `/parameters/exemption-types` (se observa código `01` duplicado en semilla, uno con detalle vacío).
  2. Crear `98 | UAT-EXO-1128A` (guarda bien).
  3. Pulsar `Editar` sobre `98`, modificar texto y pulsar `Guardar`.
- **Resultado esperado:** Actualización exitosa del tipo de exoneración.
- **Resultado real:** Rechaza el guardado por faltar el ID interno en el payload de edición (tampoco hay botón para deshabilitar).
- **Mensaje de error exacto:** `"No se pudo guardar el tipo de exoneración\nIdTipoExoneracion es obligatorio."`
- **Documento/evento/póliza afectados:** Registro `98 | UAT-EXO-1128A`.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Conservar y enviar `IdTipoExoneracion` del ítem editado en el formulario/DTO de edición.

### #36 — `Tipos de Identificación` desactivados siguen apareciendo en `Surcursales` y `Clientes`
- **Severidad:** 3 (Medio — Inconsistencia de filtros de catálogo)
- **Módulo:** Catálogos → Tipos de Identificación / Parámetros → Surcursales / Clientes
- **Pasos para reproducir:**
  1. En `/parameters/identification-types` desactivar `UAT-TID-1128A Jurídica` (queda `Inactivo`).
  2. Abrir `Surcursales -> Nueva/Editar` o `Clientes -> Nuevo/Editar` y desplegar `Tipo de identificación`.
- **Resultado esperado:** Solo se listan tipos de identificación activos (como sí ocurre en `Tarifas` y `Tipos de Factura`).
- **Resultado real:** `UAT-TID-1128A Jurídica` sigue visible y seleccionable en ambos selectores.
- **Mensaje de error exacto:** Ninguno.
- **Documento/evento/póliza afectados:** Registro inactivo `UAT-TID-1128A Jurídica`.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Filtrar por estado activo al cargar los tipos de identificación en `Surcursales` y `Clientes`.

### #37 — Error JSInterop `DotNetObjectReference` al cerrar modales rápido en `Bodegas` y pérdida del modal tras error de validación en `Bancos` / `Proveedores`
- **Severidad:** 3 (Medio — Estabilidad UI / UX)
- **Módulo:** Parámetros (`Bodegas`), Catálogos (`Bancos`), Compras (`Proveedores`)
- **Pasos para reproducir:**
  1. En `/parameters/wineries` abrir y cerrar modales consecutivamente (p. ej. tras crear/editar/deshabilitar una bodega).
  2. En `/parameters/bank` (`Nuevo banco`) o `/buys/providers` (`Nuevo proveedor`) pulsar `Guardar` con campos obligatorios vacíos y cerrar el diálogo de aviso.
- **Resultado esperado:** Sin excepciones JSInterop en consola/página; el formulario modal permanece abierto mostrando los errores para corregir sin reescribir.
- **Resultado real:** En `Bodegas` se capturó una excepción `System.ArgumentException` en página; en `Bancos` y `Proveedores` el diálogo de error cierra el modal de captura y obliga a abrir `Agregar` de nuevo.
- **Mensaje de error exacto:** `"Error: System.ArgumentException: There is no tracked object with id '25'. Perhaps the DotNetObjectReference instance was already disposed. (Parameter 'dotNetObjectId')"` / `"Indique el nombre del banco."` / `"Datos incompletos\nComplete los campos obligatorios: • Nombre • Cédula"`.
- **Documento/evento/póliza afectados:** N/A.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Verificar ciclo de vida de `DotNetObjectReference`/modales Havit al destruir componentes y mostrar validaciones dentro del propio modal sin cerrarlo.

### #38 — `Clientes -> Ver detalle` muestra historial ajeno en cliente nuevo, deshabilita `Eliminar` y permite cédulas duplicadas
- **Severidad:** 2 (Alto — Integridad de datos maestros)
- **Módulo:** Inicio → Clientes (`/initial/customers`)
- **Pasos para reproducir:**
  1. Crear un cliente nuevo (`900011128 | UAT-CLI-1128A`) y abrir `Ver detalle`.
  2. Crear dos veces la misma cédula (`900011131 | UAT-CLI-1128D`, teléfonos `88882222` y `88883333`).
  3. Abrir `Ver detalle` del registro nuevo sin historial `900011131` e intentar pulsar `Eliminar`.
- **Resultado esperado:** Un cliente recién creado muestra historial vacío (`0`) y permite `Eliminar` si no tiene movimientos; no debe permitirse registrar la misma cédula activa dos veces.
- **Resultado real:** `900011128` mostró historial inexistente (`Ventas y facturas (3)...`) bloqueando `Eliminar`; `900011131` se pudo crear duplicado dos veces y aun sin historial su botón `Eliminar` aparece `disabled`.
- **Mensaje de error exacto:** `"El cliente tiene historial registrado: Ventas y facturas (3), Mayor de cuentas por cobrar (2), Seguimientos de cobranza (1), Autorizaciones de crédito (1) y 2 más. No se puede eliminar; use «Unificar» para pasarlo a otro cliente o desactívelo."`
- **Documento/evento/póliza afectados:** `900011128` (`UAT-CLI-1128A Contado`) y duplicados `900011131` (`UAT-CLI-1128D`).
- **Impacto contable:** ₡0,00 (riesgo alto de facturar o cobrar al duplicado equivocado en CxC).
- **Propuesta de corrección:** Revisar llave usada para consultar historial del cliente en `Ver detalle` (posible consulta por cédula colisionada o `Id=0`), habilitar `Eliminar` cuando no haya historial y validar unicidad de cédula en alta.

### #39 — `Clientes -> Datos facturación` pierde teléfono y correo de la sucursal y `Ver detalle` no lista sucursales guardadas
- **Severidad:** 2 (Alto — Pérdida de datos en captura)
- **Módulo:** Inicio → Clientes (`/initial/customers`)
- **Pasos para reproducir:**
  1. Al crear `900011128 | UAT-CLI-1128A`, marcar `Varias sucursales`, ir a `Datos facturación`, agregar sucursal `UAT-SUC-A | UAT Sucursal A | 88881128 | uat-suc-cli@example.com` y guardar.
  2. Reabrir `Editar cliente -> Datos facturación` y también abrir `Ver detalle`.
- **Resultado esperado:** Todos los campos de la sucursal (`Teléfono`, `Correo`, `Contacto`) se conservan y la sucursal aparece listada bajo `Sucursales y datos de facturación` en `Ver detalle`.
- **Resultado real:** En `Editar cliente -> Datos facturación` la fila muestra `UAT-SUC-A | UAT Sucursal A` con `TELÉFONO` y `CORREO` vacíos; en `Ver detalle` indica que no tiene sucursales registradas.
- **Mensaje de error exacto:** `"Este cliente no tiene sucursales o nombres comerciales adicionales registrados."`
- **Documento/evento/póliza afectados:** Cliente `900011128` (`UAT-CLI-1128A Contado`).
- **Impacto contable:** ₡0,00 (afecta el envío automático de facturas al correo de la sucursal del cliente).
- **Propuesta de corrección:** Verificar mapeo de `Telefono` y `Correo` de sucursal al guardar cliente y recargar la lista de sucursales en el DTO de `Ver detalle`.

### #40 — `Clientes -> Ver detalle -> Desactivar` falla con `Value cannot be null` o no desactiva clientes nuevos
- **Severidad:** 2 (Alto — Baja de clientes inoperante)
- **Módulo:** Inicio → Clientes (`/initial/customers`)
- **Pasos para reproducir:**
  1. Abrir `Ver detalle` de `900011128` (`UAT-CLI-1128A Contado`) → pulsar `Desactivar` → `Si, continuar`.
  2. Repetir sobre `900011129` (`UAT-CLI-1128B`) y `900011131` (`UAT-CLI-1128D`, tel `88882222`).
  3. Buscar en filtro `Estado = Inactivos` + `Buscar`.
- **Resultado esperado:** El cliente pasa a `Inactivo` y aparece al filtrar `Inactivos`.
- **Resultado real:** `900011128` lanza excepción técnica `"Value cannot be null. (Parameter 'entity')"`; `900011129` y `900011131` cierran el diálogo sin mensaje pero permanecen en `Activos` (en `Inactivos` solo aparece el cliente legado `503630367`).
- **Mensaje de error exacto:** `"No se pudo desactivar el cliente\nValue cannot be null. (Parameter 'entity')"`
- **Documento/evento/póliza afectados:** Clientes `900011128`, `900011129`, `900011131`.
- **Impacto contable:** ₡0,00 (impide bloquear/inactivar duplicados o clientes nuevos).
- **Propuesta de corrección:** Corregir el identificador enviado al endpoint `Desactivar` desde `Ver detalle` (y/o recarga de ficha tras alta/edición) y capturar excepciones .NET en servidor.

### #41 — `Inventarios`: permite crear artículos con código alfanumérico, pero `Editar artículo` los rechaza con `Cod Articulo requerido o incorrecto`
- **Severidad:** 2 (Alto — Inconsistencia alta vs edición)
- **Módulo:** Inicio → Inventarios (`/initial/inventory`)
- **Pasos para reproducir:**
  1. Pulsar `Agregar` (`Nuevo artículo`), ingresar código `UAT-ART-1128A`, completar campos obligatorios y guardar (guarda exitosamente).
  2. Pulsar `Editar artículo` sobre `UAT-ART-1128A` y pulsar `Guardar` → `Sí`.
- **Resultado esperado:** O el alta exige el mismo formato que la edición, o la edición acepta códigos alfanuméricos válidos ya registrados.
- **Resultado real:** `Nuevo artículo` permite crear `UAT-ART-1128A..D`, `UAT-REG-1128` y `UAT-SRV-1128`, pero `Editar artículo` los rechaza en el servidor (solo los códigos numéricos `200`–`204` permiten editarse).
- **Mensaje de error exacto:** `"No se pudo editar el artículo\nError: Cod Articulo requerido o incorrecto"`
- **Documento/evento/póliza afectados:** `UAT-ART-1128A..D`, `UAT-REG-1128`, `UAT-SRV-1128`.
- **Impacto contable:** ₡0,00 (deja los artículos alfanuméricos ineditables).
- **Propuesta de corrección:** Unificar la validación de `Cod_Articulo` entre `Crear` y `Editar` en el API/sitio.

### #42 — `Inventarios -> Nuevo artículo` no persiste las casillas `Bonificado` ni `Servicio` durante el alta
- **Severidad:** 2 (Alto — Pérdida silenciosa de configuración fiscal/comercial)
- **Módulo:** Inicio → Inventarios (`/initial/inventory`)
- **Pasos para reproducir:**
  1. Abrir `Agregar` (`Nuevo artículo`), marcar `Bonificado` (ej. artículo `200`) o `Servicio` (ej. `UAT-SRV-1128`), llenar campos obligatorios y guardar.
  2. Reabrir `Editar artículo` sobre ese registro recién creado.
- **Resultado esperado:** `Bonificado` (y la pestaña `Bonificación`) o `Servicio` aparecen marcados tal como se guardaron.
- **Resultado real:** Ambas casillas regresan desmarcadas (`false`); es obligatorio volver a marcarlas en `Editar artículo` y guardar una segunda vez para que persistan y aparezca la pestaña `Bonificación`.
- **Mensaje de error exacto:** Ninguno (pérdida silenciosa al crear).
- **Documento/evento/póliza afectados:** Artículos `200`, `UAT-ART-1128A`, `UAT-SRV-1128`.
- **Impacto contable:** ₡0,00 (riesgo de emitir facturas rechazadas por Hacienda -110/-111 o sin bonificación si no se re-edita).
- **Propuesta de corrección:** Mapear las propiedades `Bonificado` y `Servicio` en el comando/DTO de creación de inventario.

### #43 — `Inventarios -> Ver detalle -> Desactivar` falla en artículos recién creados (`Error, no se encontro el inventario`)
- **Severidad:** 2 (Alto — Baja de artículos inoperante)
- **Módulo:** Inicio → Inventarios (`/initial/inventory`)
- **Pasos para reproducir:**
  1. Abrir `Ver detalle` de `201 UAT-ART-201 Regalo` → pulsar `Desactivar` → `Si, continuar`.
- **Resultado esperado:** El artículo pasa a estado inhabilitado y aparece al filtrar `Estado = Inhabilitados`.
- **Resultado real:** Falla el cambio de estado y el artículo sigue activo (`Inhabilitados` retorna 0 registros).
- **Mensaje de error exacto:** `"No se pudo desactivar el artículo\nError, no se encontro el inventario"`
- **Documento/evento/póliza afectados:** Artículo `201 UAT-ART-201 Regalo`.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Corregir el identificador (`Id`/código) enviado desde `Ver detalle` al endpoint de desactivación de inventario.

### #44 — `002 -> Existencias` falla en edición, `Proveedores` no devuelve código al crear y `Plantillas de impresión` no cierra ni avisa al guardar
- **Severidad:** 3 (Medio — UX / Observabilidad)
- **Módulo:** Inventarios / Proveedores / Plantillas de impresión
- **Pasos para reproducir:**
  1. Abrir `Inventarios -> 002 Alimento Barf Perro Adulto -> Editar artículo -> pestaña Existencias`.
  2. Crear un proveedor en `/buys/providers` (`UAT-PROV-1128A`) y observar el toast/lista.
  3. Crear una plantilla en `/parameters/print-templates` (`UAT-PLT-1128A`) y pulsar `Guardar`.
- **Resultado esperado:** `Existencias` muestra el detalle por bodega de `002` (rejilla reporta 71); `Proveedores` muestra el código asignado si aplica; `Plantillas de impresión` cierra el modal y muestra toast de éxito al guardar.
- **Resultado real:** `002 -> Existencias` muestra `"No se pudo consultar la existencia."`; `Proveedores` muestra solo `"Proveedor creado."` sin código visible en toast ni tabla; `Plantillas de impresión` guarda el registro pero deja abierto el modal sin toast ni retroalimentación.
- **Mensaje de error exacto:** `"No se pudo consultar la existencia."`
- **Documento/evento/póliza afectados:** Artículo `002`, proveedores `UAT-PROV-1128A`/`B`, plantilla `UAT-PLT-1128A`.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Revisar endpoint de existencias por bodega para `002`, mostrar código/ID en alta de proveedor y cerrar/notificar al guardar en `Plantillas de impresión`.

### #45 — `Contabilidad -> Configuración emisor`: seleccionar una sucursal nueva arroja `NullReferenceException` y mata el circuito SignalR
- **Severidad:** 2 (Alto — Caída total del circuito Blazor Server)
- **Módulo:** Contabilidad → Configuración emisor (`/accounting/issuer-setup`)
- **Pasos para reproducir:**
  1. Abrir `Contabilidad -> Configuración emisor`.
  2. Cambiar el selector `Sucursal` de `CostaPets (3)` a una sucursal recién creada sin configuración contable (`UAT-SUC-1128A Edición (4)`).
- **Resultado esperado:** Muestra el estado de la sucursal (ej. `Apagada` / botón `Encender sucursal`) sin lanzar excepción.
- **Resultado real:** Excepción no controlada `System.NullReferenceException` en `ConfiguracionEmisor.AlCambiarSeleccion()` (`ConfiguracionEmisor.razor:line 217`); aparece la barra roja `#blazor-error-ui` (`"Ocurrio un error inesperado. Recargar"`), todas las pantallas y pestañas del circuito dejan de responder hasta recargar y se pierde el desbloqueo previo de `clave interna`.
- **Mensaje de error exacto:**
  - En interfaz (`#blazor-error-ui`): `"Ocurrio un error inesperado. Recargar"`
  - En consola del navegador: `"Error: System.NullReferenceException: Object reference not set to an instance of an object. at SuvesaPosSitioAplicacion.Views.Contabilidad.ConfiguracionEmisor.AlCambiarSeleccion() in .../ConfiguracionEmisor.razor:line 217"`
- **Documento/evento/póliza afectados:** `Configuración emisor`, sucursal `UAT-SUC-1128A Edición (4)`, estado del circuito Blazor Server.
- **Impacto contable:** ₡0,00 directo; impide encender/apagar contabilidad en sucursales nuevas y corta la sesión operativa en curso.
- **Propuesta de corrección:** Validar contra `null` los objetos de estado/libro/relación al cambiar de sucursal en `ConfiguracionEmisor.AlCambiarSeleccion()` y envolver la carga con manejo de error seguro para no derribar el circuito.

### #46 — `Contabilidad -> Plantillas`: la lista principal conserva el texto `"Borrador: revísela y actívela."` tras activar y `Simular` falla sin payload de ejemplo
- **Severidad:** 3 (Medio — UX / Confusión operativa en configuración contable)
- **Módulo:** Contabilidad → Plantillas (`/accounting/templates`)
- **Pasos para reproducir:**
  1. En `Plantillas`, abrir `Versiones` de cualquier plantilla (ej. `AjusteInventario`), pulsar `Simular` sin modificar `{}` o con payload parcial (`{"CostoPerdidas":1000,"InvMercaderia":1000}`), luego completar campos en 0, simular `"Cuadra"` y pulsar `Activar -> Sí`.
  2. Verificar el estado en la subtabla `Versiones` (`1 | Activa | 2026-11-01`) y observar la fila superior en `Plantillas`.
- **Resultado esperado:** `Simular` ofrece un payload de ejemplo (o asume `0` para variables de fórmula ausentes en JSON) y, una vez activada la plantilla, la fila superior de `Plantillas` ya no muestra `"Borrador: revísela y actívela."`.
- **Resultado real:** `Simular` rechaza `{}` o payloads parciales (`"Línea 2: La fórmula referencia el campo 'InvMateriaPrima', que no está en el payload del evento."`), obligando al usuario a consultar `Detalle` y redactar manualmente las 8+ claves; tras activar todas las plantillas (20/20 `Activa`), las 20 filas principales siguen mostrando `"Borrador: revísela y actívela."` aunque `Integridad` reporte `"Plantillas completas"`.
- **Mensaje de error exacto:** `"No se pudo simular la versión\nLínea 2: La fórmula referencia el campo 'InvMateriaPrima', que no está en el payload del evento."`
- **Documento/evento/póliza afectados:** Todas las 20 plantillas (`AjusteInventario` .. `VentaEmitida`).
- **Impacto contable:** ₡0,00 (riesgo de que el usuario crea que siguen inactivas o no logre simularlas para activarlas).
- **Propuesta de corrección:** Generar automáticamente un JSON de ejemplo válido por plantilla en el modal `Simular` (o tratar claves omitidas como `0` en simulación) y actualizar/refrescar la descripción o chip de estado en la tabla principal al activar una versión.

### #47 — Compras a contado acreditan `2.1.1.1 CxP`, `Compras #9` USD generó asiento por `₡15,17 M` y `Compras #11` presenta descuadre visual de `₡0,01` entre `Diario` y `Balanza`
- **Severidad:** 1 (Crítico — Corrupción contable de pasivo y tipo de cambio)
- **Módulo:** Compras (`/buys/buy`) / Contabilidad (`CompraRegistrada`, `Diario`, `Balanza`)
- **Pasos para reproducir:**
  1. Registrar una compra de **Contado** (`UAT-CMP-1128G`, `Compras #12`, `₡6.780,00`; y `UAT-CMP-1128A`, `Compras #3` con fecha futura `2026-12-15`, `₡30.510,00`).
  2. Registrar compra en dólares `UAT-CMP-1128C` (`$56,50`, `Compras #9`) y posteriormente `UAT-CMP-1128F` (`$56,50` @ `447,41`, `Compras #11`).
  3. Revisar `Bandeja -> Pólizas`, `Diario` (`11/2026`), `Balanza` y `Cuentas por pagar`.
- **Resultado esperado:** Las compras de contado deben afectar caja/banco (o cuenta puente pagada), nunca quedar como deuda abierta en `2.1.1.1`; la conversión de dólares debe aplicar el tipo de cambio real (~`447–515`) y redondear de forma consistente para que `Diario` y `Balanza` muestren débitos = créditos exactos.
- **Resultado real:**
  - `Compras #12` (Contado) generó `C 2.1.1.1 — Cuentas por pagar proveedores 6.780,00` y tanto `#12` como `#3` aparecen como deuda abierta en `Cuentas por pagar`.
  - `Compras #9` (`$56,50 USD`) contabilizó `₡15.167.199,00` (`TipoCambio` anómalo `268.446` antes de ser anulada por `CompraAnulada`), contaminando las sumas brutas de `Balanza` (`15,17 M` D/C) y duplicando el Kardex.
  - En `Compras #11` (`$56,50 × 447,41 = ₡25.278,665`), `Diario` y `Bandeja -> Pólizas` imprimen `D 1.1.6.1.4 22.370,50` + `D 6.1.6.12 2.908,16` (`= 25.278,66`) contra `C 2.1.1.1 25.278,67` (`-₡0,01`), mientras `Balanza` computa `2.1.1.1 = 108.826,16` (equiv. `25.278,66`) y `6.1.6.12 = 8.855,67` (equiv. `2.908,17`).
- **Mensaje de error exacto:** Ninguno (error silencioso en asientos; `#3` sí mostró en Bandeja: `"La fecha del documento (2026-12-15) es posterior a hoy (2026…"`).
- **Documento/evento/póliza afectados:** `Compras #3`, `#9`, `#11`, `#12`.
- **Impacto contable:** `+₡6.780,00` en `2.1.1.1` por compra de contado; `+₡15.167.199,00` de ruido D/C por `#9`; discrepancia de `₡0,01` entre `Diario` y `Balanza` por `#11`.
- **Propuesta de corrección:** Enrutar compras de contado a su medio de pago real (o excluirlas de CxP), validar rango razonable de `TipoCambio` al guardar compra USD y aplicar redondeo uniforme (`MidpointRounding.AwayFromZero` a 2 decimales) antes de persistir las líneas del asiento para garantizar `Σ Débitos = Σ Créditos` al centavo.

### #48 — `Devoluciones compra` no genera evento contable y registra falsos `"Pago a proveedor"` sin contabilizar que bloquean el cierre
- **Severidad:** 1 (Crítico — Omite asientos de devolución y bloquea cierre contable)
- **Módulo:** Compras → Devoluciones compra (`/buys/purchasereturns`) / Contabilidad (`Bandeja -> Integridad`)
- **Pasos para reproducir:**
  1. Crear devolución parcial sobre `Compras #7` (`DEV-1`, `-₡4.237,50`) y devolución total sobre `Compras #8` (`DEV-2`, `-₡13.560,00`).
  2. Revisar `Bandeja -> Eventos`, `Bandeja -> Pólizas`, `Mayor 2.1.1.1`/`1.1.6.1.4`/`6.1.6.12` y `Bandeja -> Integridad -> Documentos sin contabilizar`.
- **Resultado esperado:** Cada devolución de compra emite su evento contable (`DevolucionCompra`) que debita `2.1.1.1 CxP` y acredita `1.1.6.1.4 Inventario` + IVA correspondiente, quedando conciliado con CxP y sin bloqueos en `Integridad`.
- **Resultado real:** Ninguna devolución generó evento ni póliza contable; en cambio, `Documentos sin contabilizar` las lista erróneamente como pagos pendientes de contabilizar, bloqueando el cierre del período.
- **Mensaje de error exacto:** En `Bandeja -> Integridad -> Documentos sin contabilizar`:
  - `"Pago a proveedor | DEV-1 | 2026-11-28 | 4.237,50 | Pago a proveedor registrado y sin evento contable."`
  - `"Pago a proveedor | DEV-2 | 2026-11-28 | 13.560,00 | Pago a proveedor registrado y sin evento contable."`
- **Documento/evento/póliza afectados:** `DEV-1` (`-₡4.237,50`) y `DEV-2` (`-₡13.560,00`).
- **Impacto contable:** `2.1.1.1`, `1.1.6.1.4` y `6.1.6.12` quedan sobrevaluados en `₡17.797,50` (generando además diferencia de `₡12.712,50` en `Auxiliar CxP` para proveedor `176`).
- **Propuesta de corrección:** Emitir evento `DevolucionCompra` al guardar la devolución (no registrarlo como `Pago a proveedor` en la cola de sin contabilizar) y crear su plantilla contable de reverso de inventario, IVA y `2.1.1.1`.

### #49 — PDF de `Devolución de compra` imprime ID interno (`368`) en `CÓDIGO` y tanto Compra como Devolución rotulan al proveedor como `"Cliente:"`
- **Severidad:** 2 (Alto — Documento impreso incorrecto)
- **Módulo:** Compras / Devoluciones compra (`/documentos/compra/{id}/pdf`, `/documentos/devolucion-compra/{id}/pdf`)
- **Pasos para reproducir:**
  1. Abrir `/documentos/compra/7/pdf` y `/documentos/devolucion-compra/1/pdf`.
  2. Inspeccionar el bloque de entidad (proveedor), la columna `CÓDIGO`, la hora y el encabezado de cantidad.
- **Resultado esperado:** Bloque rotulado `"Proveedor:"` con identificación, dirección, teléfono y correo; columna `CÓDIGO` con `Cod_Articulo` (`202`), no PK interno (`368`); sin truncar `CANT.`.
- **Resultado real:** Ambos PDF rotulan `"Cliente: UAT-PROV-1128A CRC"`; `DEV-1` muestra datos del proveedor en `"—"`, imprime el PK interno `368` en `CÓDIGO` en vez de `202` y parte `"CANT"` / `"."` en dos líneas; `Compra #7` imprime hora `"28/11/2026 12:00 a. m."`.
- **Mensaje de error exacto:** Textos en PDF: `"Cliente: UAT-PROV-1128A CRC"`, `"368"` (en lugar de `"202"`), `"CANT"` / `"."`.
- **Documento/evento/póliza afectados:** `/documentos/compra/7/pdf`, `/documentos/devolucion-compra/1/pdf`.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Corregir la plantilla QuestPDF compartida para parametrizar `"Proveedor:"` vs `"Cliente:"`, mapear `Cod_Articulo` en devoluciones de compra, poblar los datos fiscales del proveedor y ensanchar la columna `CANT.`.

### #50 — Compra con Mensaje Receptor `Rechazado` se contabiliza automáticamente y no aparece en `Compras con Mensaje Receptor rechazado`
- **Severidad:** 1 (Crítico — Control fiscal/contable de IVA y flujo `Forzar` inoperante)
- **Módulo:** Compras (`Compra`, `Documentos aceptados`) / Contabilidad (`Bandeja -> Integridad`)
- **Pasos para reproducir:**
  1. Registrar compra con clave electrónica (`Compras #10`, consecutivo `00100001010000011281`, `₡13.560,00`) y generar Mensaje Receptor desde `Documentos aceptados`.
  2. Verificar que Hacienda sandbox rechaza el MR (`ESTADO = Rechazado` en `Pendientes` e `Historial`).
  3. Abrir `Contabilidad -> Bandeja -> Eventos` y `Bandeja -> Integridad -> Compras con Mensaje Receptor rechazado`.
- **Resultado esperado:** Mientras el MR esté pendiente o rechazado, la compra NO se contabiliza como crédito fiscal normal y debe aparecer en `Compras con Mensaje Receptor rechazado` para exigir `Forzar` con motivo y registro en bitácora.
- **Resultado real:** `Compras #10` ya tiene evento `CompraRegistrada` en estado `Contabilizado` (póliza `13.560,00` cargando `6.1.6.12`) y la sección `Compras con Mensaje Receptor rechazado` muestra `"Ninguna pendiente"`, impidiendo probar `Forzar` y su bitácora. Adicionalmente, `Documentos aceptados -> Historial` muestra hora UTC (`15:22`) en lugar de hora local Costa Rica (`09:20`).
- **Mensaje de error exacto:** En `Integridad`: `"Ninguna pendiente"`. En `Documentos aceptados -> Historial`: `"28/11/2026 15:22 | #10 | ... | Rechazado (Este comprobante fue recibido en el ambiente de pruebas, por…)"`.
- **Documento/evento/póliza afectados:** `Compras #10` (`00100001010000011281`).
- **Impacto contable:** Contabilización anticipada sin pasar por aprobación/bitácora de `Forzar` (queda pendiente verificar qué ocurre al importar un XML completo con `clave interna` en 2.1).
- **Propuesta de corrección:** Verificar el criterio de emisión de `CompraRegistrada` para compras con clave/XML cuyo MR fue rechazado, poblar la cola de `Compras con Mensaje Receptor rechazado` para el flujo `Forzar` con bitácora y formatear la fecha de `Historial` en zona horaria local.

### #51 — `Cuentas por pagar` y `Reportes -> Cuentas por pagar` mezclan colones con dólares, incluyen compras de contado y suman bruto en gráficos
- **Severidad:** 2 (Alto — Reporte financiero incorrecto)
- **Módulo:** Compras (`Cuentas por pagar`, `/buys/countswihoutpay`) / Módulo Reportes (`/moduloReportes/cuentas-por-pagar`)
- **Pasos para reproducir:**
  1. Consultar `/buys/countswihoutpay` y `/moduloReportes/cuentas-por-pagar` tras registrar compras en CRC (`#3, #7, #10, #12`), USD (`#11`, `IMP-1`) y devolución parcial (`DEV-1`).
- **Resultado esperado:** Separar o convertir saldos por moneda, excluir compras de contado ya canceladas y usar el saldo neto actualizado en KPIs y gráficos.
- **Resultado real:** Ambas pantallas carecen de columna de moneda; muestran `₡30.510,00`, `$56,50` y `$50,00` mezclados y `Reportes -> Cuentas por pagar` suma directamente `Saldo pendiente = 64.516,50` (CRC + USD sin tipo de cambio), incluye compras de contado (`#3` y `#12`), y sus gráficos (`Evolución` y `Distribución por estado`) suman `68.754,00` (`MONTO ORIGINAL` antes de `DEV-1`).
- **Mensaje de error exacto:** Ninguno (cálculo mixto en KPI: `"Saldo pendiente 64.516,50"`, gráfico `"68.754,00"`).
- **Documento/evento/póliza afectados:** `Compras #3`, `#7` (`DEV-1`), `#10`, `#11`, `#12`, `Importación #1`.
- **Impacto contable:** ₡0,00 directo en libro; distorsión total de saldos reportados en CxP gerencial.
- **Propuesta de corrección:** Excluir compras de contado de CxP, mostrar columna/símbolo de moneda, consolidar KPIs en moneda base usando el tipo de cambio o agrupar por moneda, y alimentar los gráficos con `SALDO` neto.

### #52 — `Orden de compra manual` y su PDF exponen PK interno (`366`) en `CÓDIGO`, rotulan `"Cliente:"` y parten importes
- **Severidad:** 2 (Alto — Documento externo con identificador interno incorrecto)
- **Módulo:** Compras → Orden de compra manual (`/buys/purchaseorder`) y `/documentos/orden-compra/2/pdf`
- **Pasos para reproducir:**
  1. Abrir `/buys/purchaseorder`, agregar artículo `200` (`UAT-ART-200`) para proveedor `UAT-PROV-1128A CRC` y guardar (`Orden de compra N.º 2`).
  2. Abrir `/documentos/orden-compra/2/pdf` y el modal `Buscar articulo`.
- **Resultado esperado:** Columna `CÓDIGO` muestra `200` (`Cod_Articulo`); el PDF rotula `"Proveedor:"`, usuario real de sesión, una sola línea por importe y modal con tilde `"Buscar artículo"`.
- **Resultado real:** Tanto la rejilla de creación como el PDF muestran `366` (PK interno) en `CÓDIGO`; el PDF rotula `"Cliente: UAT-PROV-1128A CRC"`, `"Elaborado por: sistema"`, duplica `"N.º: 2"` / `"N.º de orden: 2"`, parte `"₡1.297,8"` / `"4"` y `"CANT"` / `"."`; el modal dice `"Buscar articulo"`.
- **Mensaje de error exacto:** `"366"` en columna `CÓDIGO`, `"Cliente: UAT-PROV-1128A CRC"`, `"Elaborado por: sistema"`, `"Buscar articulo"`.
- **Documento/evento/póliza afectados:** `Orden de compra N.º 2` (`/documentos/orden-compra/2/pdf`).
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Mapear `Cod_Articulo` en la grilla y DTO del PDF, ajustar etiquetas `"Proveedor:"` y usuario creador real, y ampliar anchos de columnas numéricas en QuestPDF.

### #53 — `Importaciones` acredita costos logísticos e IVA aduanal en `2.1.1.1` CxP (`+₡6.100`), deja activo `Agregar costo` cerrada y su reporte falla en margen y CSV
- **Severidad:** 1 (Crítico — Descuadre de CxP vs Mayor y exportación dañada)
- **Módulo:** Compras → Importaciones (`/buys/importations/1`) / Reportes → Importaciones (`/moduloReportes/importaciones`)
- **Pasos para reproducir:**
  1. Crear y cerrar `Importación #1` (`$50 USD × 515 = ₡25.750` de `UAT-PROV-1128D USD`) con Flete `₡2.000`, PROCOMER `₡500`, Ley 6946 `₡250` e IVA aduanal `₡3.350`, adjuntando DUA y Factura PDF.
  2. Revisar la póliza de `ImportacionCerrada`, volver a `/buys/importations/1`, ejecutar `Auxiliar CxP -> Conciliar auxiliar` y consultar/exportar `/moduloReportes/importaciones`.
- **Resultado esperado:** `2.1.1.1` solo se acredita por la deuda real con el proveedor (`₡25.750,00`), mientras los costos logísticos/impuestos se acreditan a sus acreedores/bancos puente (`₡6.100,00`); al cerrar la importación debe bloquearse `Agregar costo`; el reporte debe mostrar el margen real vs `Precio A` y exportar CSV válido.
- **Resultado real:** La póliza acredita `C 2.1.1.1 31.850,00` completo (inflando CxP en `₡6.100,00`, lo que produce `-₡31.800,00` de diferencia en `Auxiliar CxP` para proveedor `179`); tras cerrar, el botón `Agregar costo` sigue habilitado; en `Reportes -> Importaciones` el `Margen esperado` marca `0,00%` (pese a `Precio A = ₡10.000` vs costo `₡2.850`), el filtro muestra `Proveedor (ID)` y `Excel (CSV)` escribe decimales con coma sin comillas rompiendo todas las columnas.
- **Mensaje de error exacto:** CSV literal: `"28500,000000000000,10,68,0,0016,..."`; en `Auxiliar CxP`: `"179 | 50,00 | 31.850,00 | -31.800,00"`.
- **Documento/evento/póliza afectados:** `Importación #1` (`UAT-IMP-1128A`), evento `ImportacionCerrada` `Importaciones #1`.
- **Impacto contable:** `+₡6.100,00` sobreacreditados en `2.1.1.1 Cuentas por pagar proveedores` (además de discrepancia de moneda contra CxP USD).
- **Propuesta de corrección:** Separar en la plantilla `ImportacionCerrada` la cuenta de acreedor/pago de fletes e IVA aduanal vs `2.1.1.1` proveedor del exterior, deshabilitar `Agregar costo` cuando `Estado == Cerrada`, corregir cálculo de `Margen esperado` y entrecomillar campos en la exportación CSV.

### #54 — `Auxiliar CxP`: `Conciliar auxiliar` compara USD sin convertir contra CRC y su grilla mezcla otros módulos con `DÉBITO = CRÉDITO`
- **Severidad:** 1 (Crítico — Conciliador contable inutilizable en moneda extranjera)
- **Módulo:** Contabilidad → Auxiliar CxP (`/accounting/subledger-ap`)
- **Pasos para reproducir:**
  1. Abrir `/accounting/subledger-ap`, pulsar `Buscar` y `Conciliar auxiliar` con compras en colones, dólares y `Importación #1`.
- **Resultado esperado:** La rejilla muestra movimientos filtrados de `2.1.1.1` por proveedor con débito y crédito reales; `Conciliar auxiliar` convierte saldos USD de `LEGADO` al tipo de cambio para compararlos en CRC contra `MOTOR`.
- **Resultado real:** La rejilla principal lista los 14 asientos de todo el libro (incluidos `Inventario #2`–`#7`) mostrando el total del asiento duplicado en ambas columnas (`DÉBITO = CRÉDITO`, ej. `1.600,00 | 1.600,00`); `Conciliar auxiliar` enfrenta directamente `LEGADO = 56,50` (USD) vs `MOTOR = 25.278,67` (CRC) para proveedor `177` y `50,00` vs `31.850,00` para `179`.
- **Mensaje de error exacto:** `"3 diferencia(s) encontrada(s) (tolerancia ₡0.01): 176 (64.410,00 vs 51.697,50), 177 (56,50 vs 25.278,67), 179 (50,00 vs 31.850,00)"`.
- **Documento/evento/póliza afectados:** Proveedores `176`, `177`, `179` (`Compras #7–#12`, `DEV-1`, `DEV-2`, `Importación #1`).
- **Impacto contable:** Bloquea la conciliación de CxP contra Mayor mientras existan operaciones en dólares.
- **Propuesta de corrección:** Consultar únicamente líneas de cuenta `2.1.1.1` por tercero en la grilla y convertir/homologar saldos USD de legado a colones en `Conciliar auxiliar CxP`.

### #55 — `Auxiliar Inventario` omite sobrantes y anulaciones en `Conciliar auxiliar`; `Toma Física` expone nota interna y su PDF imprime `TOTAL: ₡0,00` e ID de bodega
- **Severidad:** 1 (Crítico en conciliador; Sev 3 en impresión de toma)
- **Módulo:** Contabilidad → Auxiliar Inventario (`/accounting/subledger-inventory`) / Compras → Toma Física (`/buys/physical-count`, `/documentos/toma-fisica/2/pdf`)
- **Pasos para reproducir:**
  1. Ejecutar las tomas `Toma #2` (sobrante `+3.000`), `#3` (faltante `-4.500`), `#4` (mixta `+5.172,22 / -3.000`), `#5` (cuadra `0`), `#6` (sobrante `+1.500` y anulada `ANU-6` `-1.500`) y `#7` (materia prima `+1.600`).
  2. Abrir `Toma Física -> Ver reporte`, pulsar `Imprimir toma física` e inspeccionar `/documentos/toma-fisica/2/pdf`.
  3. Abrir `/accounting/subledger-inventory` y pulsar `Buscar` + `Conciliar auxiliar`.
- **Resultado esperado:** `Conciliar auxiliar` incluye entradas por sobrantes y reversos por anulación en el total `LEGADO` para cuadrar en `0` contra `MOTOR`, y muestra solo movimientos de inventario; el PDF de toma física muestra el nombre de la bodega, no usa `"Cliente:"` ni filas `"—"` vacías y totaliza el ajuste positivo (`₡3.000,00`) sin notas de desarrollo.
- **Resultado real:** En `Auxiliar Inventario`, `LEGADO` solo contabiliza `Costeo de pérdidas` (faltantes): cuadra `Toma #3` (`4.500 = 4.500`), pero en `Toma #2` muestra `0 vs 3.000`, en `#4` `3.000 vs 8.172,22` y en `#6` `0 vs 1.500` dos veces, además de mostrar `BODEGA 14` (ID) y columnas `DÉBITO = CRÉDITO` repetidas de todo el diario. En `Toma Física`, el modal muestra `"Consecutivo N.º 00000002 (= id de la toma)"` y `/documentos/toma-fisica/2/pdf` imprime `"Bodega: 14"`, `"Cliente: Bodega 14"` (con `"—"` en ubicación), `Unidades ganadas: 2`, `COSTO DIF.: 3.000,00` pero **`TOTAL: ₡0,00`** (`Costo de pérdidas: 0,00`).
- **Mensaje de error exacto:** `"Consecutivo N.º 00000002 (= id de la toma)"`; en PDF: `"Bodega: 14"`, `"Cliente: Bodega 14"`, `"TOTAL: ₡0,00"`.
- **Documento/evento/póliza afectados:** `Tomas #2–#7`, `ANU-6`, `Bodega 14`, `/documentos/toma-fisica/2/pdf`.
- **Impacto contable:** Falsas diferencias en `Conciliar auxiliar` de Inventario cuando existen tomas con sobrantes o anulaciones.
- **Propuesta de corrección:** Sumar `sobrantes` y excluir/revertir `AjusteInventarioAnulado` en el cálculo `LEGADO` de `Auxiliar Inventario`, filtrar movimientos de cuentas de inventario (`1.1.6.1.*`), resolver nombre de bodega, quitar el bloque `"Cliente:"` y calcular el `TOTAL` del PDF de toma incluyendo sobrantes/ganancias.

### #56 — `Traslado entre bodegas` lista destinos de sucursales sin emisor contable válido y no permite traslado entre sucursales
- **Severidad:** 3 (Medio — UX / Dependencia de `#45`)
- **Módulo:** Compras → Traslado entre bodegas (`/buys/warehouse-transfer`)
- **Pasos para reproducir:**
  1. Abrir `/buys/warehouse-transfer`, elegir origen `Zapote` (CostaPets) y desplegar `Bodega de destino *`.
  2. Seleccionar `UAT-BOD-SUC2` (de `UAT-SUC-1128A Edición`, que no se pudo asociar a emisor por `#45`), agregar artículo `200` y guardar.
- **Resultado esperado:** Indicar en el combo la sucursal o filtrar destinos sin emisor configurado (y permitir traslados entre sucursales del mismo emisor una vez corregido `#45`).
- **Resultado real:** Permite seleccionar `UAT-BOD-SUC2` y llenar toda la tabla antes de rechazar al confirmar.
- **Mensaje de error exacto:** `"El traslado entre centros solo se hace cuando ambos pertenecen al mismo emisor."`
- **Documento/evento/póliza afectados:** `UAT-BOD-SUC2` (`UAT-SUC-1128A Edición`).
- **Impacto contable:** Bloquea probar el caso de traslado entre sucursales (`CON póliza`) hasta resolver `#45`.
- **Propuesta de corrección:** Mostrar la sucursal/emisor junto al nombre de cada bodega destino y resolver `#45` para habilitar traslados entre sucursales del mismo emisor.

### #57 — `Reportes -> Vencimiento de lotes` devuelve `0 registros` aun consultando 2026–2028 con 80 unidades con lote activas
- **Severidad:** 2 (Alto — Reporte operativo principal vacío)
- **Módulo:** Módulo Reportes → Inventario → Vencimiento de lotes (`/moduloReportes/lotes`)
- **Pasos para reproducir:**
  1. Verificar en `/moduloReportes/inventario` (`Existencias y lotes`) que existen `80,00` unidades con lote con vencimiento en 2027 (`UAT-LOT-1128MP` vence `30/06/2027`, además de lotes `002`, `116`, `118`, `121`).
  2. Abrir `/moduloReportes/lotes`, cambiar rango de fechas de vencimiento a `30/10/2026` – `31/12/2028` (y también probar sin fechas o filtrando `UAT-LOT-1128MP`) y pulsar `Consultar reporte`.
- **Resultado esperado:** Listar los lotes próximos a vencer (con rango por defecto hacia futuro, ej. próximos 30–90 días) y sus unidades/costos en riesgo.
- **Resultado real:** Por defecto carga un rango pasado de 30 días (`30/10/2026 – 28/11/2026`) e incluso al ampliarlo hasta `31/12/2028` o consultar sin filtros devuelve `0 registros | Unidades en lote 0,00`.
- **Mensaje de error exacto:** `"0 registros | Unidades en lote 0,00"`.
- **Documento/evento/póliza afectados:** Lotes `UAT-LOT-1128MP` (`2027-06-30`), `002`, `116`, `118`, `121`.
- **Impacto contable:** ₡0,00 (riesgo alto de pérdida por vencimiento no detectado en farmacia/alimentos).
- **Propuesta de corrección:** Revisar la consulta/filtro de fechas de vencimiento del reporte `/moduloReportes/lotes` (y su fuente de lotes de toma/compra) y fijar rango por defecto hacia adelante.

### #58 — Reportes de Inventario formatean enteros con `,00`, `Mermas` muestra ID de bodega y `Trazabilidad` duplica compra anulada
- **Severidad:** 3 (Medio — Presentación y limpieza de reportes)
- **Módulo:** Módulo Reportes (`Existencias y lotes`, `ABC y Pareto`, `Rotación y reorden`, `Mermas`, `Trazabilidad por lotes`, `Importaciones`)
- **Pasos para reproducir:**
  1. Consultar los reportes de inventario tras ejecutar las pruebas de Fase 2.
  2. Revisar KPIs, columna de bodega en `Mermas`, líneas de `Compras #9` en `Trazabilidad` y filtro `Proveedor` en `Importaciones`.
- **Resultado esperado:** Conteos enteros sin decimales `,00`, nombres de bodega y proveedor en lugar de IDs numéricos, y movimientos únicos por compra/anulación en Kardex.
- **Resultado real:** `ABC y Pareto`, `Rotación y reorden` y `Existencias y lotes` muestran enteros como `80,00`, `209,00`, `30,00`; `Mermas` imprime `"Bodega 14"` en lugar de `UAT-BOD-1128B`; `Trazabilidad` duplica las líneas de entrada y anulación de `Compras #9` (`ANU-C-9`); `Importaciones` rotula filtro como `Proveedor (ID)`.
- **Mensaje de error exacto:** Textos literales `"Bodega 14"`, `"Proveedor (ID)"`, `"80,00"`.
- **Documento/evento/póliza afectados:** `Compras #9` (`ANU-C-9`), `Bodega 14`, KPIs de inventario.
- **Impacto contable:** ₡0,00 directo (`Mermas` cuadra exactamente en `₡7.500,00` contra `Mayor 6.1.6.8`).
- **Propuesta de corrección:** Formatear conteos enteros con `N0`, resolver nombres de bodega/proveedor desde catálogo y corregir la proyección de Kardex para compras anuladas.

### #59 — `Inventarios -> Ver detalle` en artículos sin imagen lanza `NullReferenceException` al consultar imagen
- **Severidad:** 2 (Alto — Excepción no controlada expuesta al usuario)
- **Módulo:** Inicio → Inventarios (`/initial/inventory`)
- **Pasos para reproducir:**
  1. Abrir `/initial/inventory`, localizar un artículo sin imagen (ej. `200 UAT-ART-200 Bonificado Edit`) y pulsar `Ver detalle`.
  2. Además, abrir `Editar artículo -> pestaña Existencias` sobre `200`.
- **Resultado esperado:** `Ver detalle` muestra la ficha sin error aunque no exista imagen asociada y `Existencias` muestra las bodegas/saldos del artículo.
- **Resultado real:** `Ver detalle` abre un diálogo de error exponiendo `NullReferenceException`; asimismo `Editar -> Existencias` falla en `200` (`"No se pudo consultar la existencia."`, ampliando `#44`).
- **Mensaje de error exacto:** `"No se pudo consultar la imagen del artículo\nObject reference not set to an instance of an object."` / `"No se pudo consultar la existencia."`
- **Documento/evento/póliza afectados:** Artículo `200` (`UAT-ART-200 Bonificado Edit`).
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Validar contra `null` la respuesta/stream de imagen en el endpoint y proxy de artículos (devolviendo "sin imagen" en 204/404 controlado) y corregir la consulta de existencias por artículo.

### #60 — Botón `Recargar` en `Seguimiento Cotizaciones` lanza `InvalidOperationException` y tumba el circuito Blazor
- **Severidad:** 2 (Alto — Caída total de sesión interactiva de circuito)
- **Módulo:** Presupuestos → Seguimiento Cotizaciones (`/sales/budgets/seguimiento`)
- **Pasos para reproducir:**
  1. Abrir `/sales/budgets/seguimiento` (`Proforma #6`).
  2. Pulsar el botón de recarga (`Recargar`) en la barra de filtros/rejilla.
- **Resultado esperado:** Refresca los datos de la rejilla sin errores ni pérdida del circuito.
- **Resultado real:** Lanza una excepción no controlada en `AppRejilla.RefrescarAsync` (`SeguimientoCotizaciones.Recargar()`), muestra `#blazor-error-ui` (`"Ocurrio un error inesperado. Recargar"`) y rompe el circuito SignalR completo (obligando a recargar toda la página).
- **Mensaje de error exacto:** `System.InvalidOperationException: Cannot call RefreshDataAsync method on disposed component. at Havit.Blazor.Components.Web.Bootstrap.HxGrid1.RefreshDataAsync() at AppRejilla.RefrescarAsync() at SeguimientoCotizaciones.Recargar()`.
- **Documento/evento/póliza afectados:** `/sales/budgets/seguimiento` (`Proforma #6`).
- **Impacto contable:** ₡0,00 directo (pérdida de contexto/desbloqueos `clave interna` de otras pestañas abiertas).
- **Propuesta de corrección:** Proteger el ciclo de vida / `@ref` de `AppRejilla` (verificar componente montado o capturar `ObjectDisposedException` / re-ejecutar carga de datos vía estado en `SeguimientoCotizaciones`).

### #61 — `Seguimiento Cotizaciones` desplaza la selección de `<select>` al editar desde `PENDIENTE` y ambos módulos de Presupuestos presentan fallas menores de tildes/PDF
- **Severidad:** 3 (Medio — Riesgo operativo de marcar cotización como `Rechazada` por error)
- **Módulo:** Presupuestos (`Proformas o Cotización` / `Seguimiento Cotizaciones`)
- **Pasos para reproducir:**
  1. En `/sales/budgets/seguimiento`, abrir `Actualizar seguimiento` sobre una cotización en estado `PENDIENTE` (`Proforma #6`).
  2. Cambiar el `<select>` de estado hacia `Aceptada` por primera vez.
  3. Revisar textos y el PDF `/documentos/presupuesto/6/pdf`.
- **Resultado esperado:** Seleccionar `Aceptada` fija `Aceptada` al primer intento; las etiquetas y el PDF no duplican rótulos ni omiten tildes.
- **Resultado real:** Al salir de `PENDIENTE`, la lista `<select>` elimina dinámicamente la opción `PENDIENTE` y desplaza los índices en 1, haciendo que el primer intento de elegir `Aceptada` quede en `Rechazada` (obligando a re-seleccionar). Además faltan tildes (`NUMERO`, `Cedula`, `Validez (dias)`, `Agregar articulo`, `Revision`), falta botón directo de convertir a venta dentro de `Proformas` y el PDF repite `"Cliente\nCliente: ..."`, `"Dirección/Teléfono/Correo: —"` y `"12:00 a. m."`.
- **Mensaje de error exacto:** N/A (desplazamiento visual en `<select>`; textos literales `"Validez (dias)"`, `"Agregar articulo"`, `"Cliente\nCliente:"`).
- **Documento/evento/póliza afectados:** `Proforma #6` (`/documentos/presupuesto/6/pdf`).
- **Impacto contable:** ₡0,00 (riesgo de rechazar cotizaciones vigentes por error del operador).
- **Propuesta de corrección:** Mantener lista estable de opciones en el `<select>` de estado (sin mutar la colección durante `@bind`), corregir tildes y limpiar el prefijo duplicado `"Cliente:"` en las plantillas QuestPDF de presupuesto/factura.

### #62 — `Bandeja de documentos`: modal `Detalle del documento` muestra `Moneda: —`, `Subtotal gravado/exento: 0,00`, ID de artículo y desfase horario de `+2 h`
- **Severidad:** 2 (Alto — Información fiscal inconsistente en consulta de documentos)
- **Módulo:** Inicio → Bandeja de documentos (`/initial/documents`)
- **Pasos para reproducir:**
  1. Abrir `/initial/documents`, pestaña `Facturas`, fijar `Desde = 2026-08-01`, pulsar `Buscar`.
  2. En `Factura Credito #5` (`2.146,30` subtotal + `279,02` IVA = `2.425,32`), abrir `Ver detalle` (o `Estatus contable`) y comparar fecha con `Recibos y fallidas` (`Operaciones fallidas`) y `Envíos de correo`.
- **Resultado esperado:** `Detalle del documento` muestra `Moneda: CRC`, `Subtotal gravado: 2.146,30`, código de artículo (`CodArticulo`), sin duplicar `"Cliente:"` en PDF, y marca horaria coherente con `Envíos` / `Operaciones fallidas`.
- **Resultado real:** `Detalle del documento` muestra `Moneda: —`, `Subtotal gravado: 0,00`, `Subtotal exento: 0,00` e imprime `4` bajo el nombre del artículo (`Alimento Barf Perro Adulto`); la fila indica `05/11/2026 15:26` mientras `Operaciones fallidas` y `Envíos de correo` muestran `05/11/26 17:26` (`+2 h`), y el PDF `/documentos/factura-electronica/561/pdf` repite `"Cliente\nCliente: ..."`.
- **Mensaje de error exacto:** Textos literales en modal: `"Moneda: —"`, `"Subtotal gravado: 0,00"`, `"Subtotal exento: 0,00"`.
- **Documento/evento/póliza afectados:** `Factura Credito #5` (`50605112600310288677700100101010000000005101002430`, PDF `561`).
- **Impacto contable:** ₡0,00 directo (desorienta al verificar base gravada/exenta de comprobantes rechazados).
- **Propuesta de corrección:** Poblar `Moneda`, `SubtotalGravado` y `SubtotalExento` en el DTO de detalle de factura desde la cabecera real y unificar la zona horaria mostrada entre `Bandeja de documentos`, `Operaciones fallidas` y `Envíos de correo`.

### #63 — `Recibos y fallidas`: filtro `Estado` omite `PendienteConfirmacion` y `Operaciones fallidas` muestra IDs crudos (`Cliente 27/210/92`)
- **Severidad:** 3 (Medio — Filtro incompleto y exposición de PK de clientes)
- **Módulo:** Ventas → Recibos y fallidas (`/sales/receipts`)
- **Pasos para reproducir:**
  1. Abrir `/sales/receipts`, fijar `Desde = 2026-08-01` y pulsar `Buscar`: aparece `Recibo #14` con `ESTADO = PendienteConfirmacion`.
  2. Desplegar el filtro `Estado`.
  3. Abrir la pestaña `Operaciones fallidas 6`.
- **Resultado esperado:** El selector `Estado` permite filtrar `PendienteConfirmacion` y `Operaciones fallidas` muestra el nombre real del cliente.
- **Resultado real:** El combo `Estado` solo ofrece `Todos`, `Confirmado` y `Anulado` (imposible filtrar los pendientes de confirmación); en `Operaciones fallidas`, las 5 facturas electrónicas muestran `"Cliente 27"`, `"Cliente 210"`, `"Cliente 92"` en la columna `CLIENTE` (a diferencia de `Envíos de correo`, que sí resuelve el nombre real).
- **Mensaje de error exacto:** Textos literales en columna `CLIENTE`: `"Cliente 27"`, `"Cliente 210"`, `"Cliente 92"`; columna `ESTADO` de `Recibo #14`: `"PendienteConfirmacion"`.
- **Documento/evento/póliza afectados:** `Recibo #14` y 5 facturas electrónicas rechazadas en `Operaciones fallidas`.
- **Impacto contable:** ₡0,00 (dificulta el seguimiento de cobros con depósito pendiente de confirmación).
- **Propuesta de corrección:** Agregar `PendienteConfirmacion` al combo `Estado` de `Recibos emitidos` y proyectar el nombre del cliente en `Operaciones fallidas`.

### #64 — Atajo superior `Venta` navega a `/initial/billing/1` (legado no migrado) en lugar de `/initial/billing` (`Facturación`)
- **Severidad:** 2 (Alto — Acceso principal de caja/facturación roto en barra superior)
- **Módulo:** Shell / Barra superior → botón `Venta` (`/initial/billing/1` vs `/initial/billing`)
- **Pasos para reproducir:**
  1. En la barra superior fija del sistema, pulsar el botón rápido `Venta`.
  2. Comparar con abrir `Inicio -> Facturación` o `Ventas -> Facturación` desde el menú lateral.
- **Resultado esperado:** Ambos accesos abren la pantalla migrada de `Facturación` en Blazor.
- **Resultado real:** `Inicio -> Facturación` y `Ventas -> Facturación` abren `/initial/billing` (pantalla Blazor real), pero el botón `Venta` de la barra superior abre `/initial/billing/1` (`Venta # 1`) y cae en `PantallaPendiente` (`"Esta pantalla todavia no se migra al sitio nuevo. La aplicacion anterior no responde en http://localhost:3000."`).
- **Mensaje de error exacto:** `"Esta pantalla todavia no se migra al sitio nuevo. La aplicacion anterior no responde en http://localhost:3000."`
- **Documento/evento/póliza afectados:** Ruta `/initial/billing/{Numero?}` vs acceso rápido `Venta`.
- **Impacto contable:** ₡0,00 (impide facturar a quien use el botón rápido superior si la SPA legacy no está levantada).
- **Propuesta de corrección:** Agregar `@page "/initial/billing/{Numero:int?}"` (o parámetro de ruta opcional) en `Facturacion.razor` o apuntar el botón rápido a `/initial/billing` para mantener las pestañas numeradas `Venta # 2` funcionando sin caer en `PantallaPendiente`.

### #65 — Detalles menores de UX/formato en `Envíos de correo`, `Alertas`, `Perfiles de emisión` y `Nota de crédito externa`
- **Severidad:** 3 (Medio — Usabilidad y formato numérico)
- **Módulo:** `Inicio -> Envíos de correo`, `Inicio -> Alertas`, `Ventas -> Perfiles de emisión`, `Ventas -> Nota de crédito externa`
- **Pasos para reproducir:**
  1. En `/initial/mail-outbox`: abrir `Reenviar` en `ORDEN-COMPRA-2`, escribir un correo alterno sin pulsar `Tab` y observar el botón `Reenviar a este correo` (y el filtro `Emisor (id)`).
  2. Abrir `/initial/alerts` y revisar montos de documentos (`₡`).
  3. Abrir `/sales/emission-profiles` (`Ticofoodster / CostaPets / Crédito`) y `/sales/external-credit-note` con un XML sin `<Emisor><Identificacion><Numero>`.
- **Resultado esperado:** `Reenviar a este correo` se habilita al escribir (`oninput`), selector muestra nombre de emisor en vez de ID, `Alertas` formatea números en `es-CR` (coma decimal), `Perfiles` oculta códigos internos (`decisión A0.2`, `D1:`) y `NC externa` no deja hueco `"identificación , que"`.
- **Resultado real:** `Reenviar a este correo` sigue `disabled` hasta perder foco (`Tab`); `Envíos de correo` rotula `Emisor (id)`; `Alertas` muestra `"12,384.80"` / `"28,630.81"` (punto decimal US); `Perfiles` muestra `"D1:serie #30"` sin espacio y `"(decisión A0.2)"`; `NC externa` muestra `"fue emitida por la identificación , que no es..."` si falta nodo de identificación.
- **Mensaje de error exacto:** `"12,384.80"`, `"Emisor (id)"`, `"D1:serie #30"`, `"fue emitida por la identificación , que"`.
- **Documento/evento/póliza afectados:** `ORDEN-COMPRA-2`, `Alertas`, `Perfiles de emisión`.
- **Impacto contable:** ₡0,00.
- **Propuesta de corrección:** Usar `@bind:event="oninput"` en `Correo de destino`, reemplazar `Emisor (id)` por dropdown de emisores, unificar cultura `es-CR` en `Alertas`, limpiar textos técnicos en `Perfiles` y usar fallback `"<sin identificación>"` en `NC externa`.

### #66 — Caja histórica #12 con efectivo esperado negativo (`-24.864,68`) y cierre que registra sobrante

- **Severidad:** 2 (Alto — integridad de caja: el sistema permite cerrar una caja con efectivo esperado negativo y convierte la diferencia en ingreso)
- **Módulo:** `Caja -> Arqueo Caja`, `Caja -> Conciliación de caja` (apertura `#12`, Caja 2, `Diego Arias`)
- **Pasos para reproducir:**
  1. En `Arqueo Caja` seleccionar `#12 · Diego Arias · Caja 2`: el texto muestra `Sistema espera: -24.864,68 (fondo 0,00 + efectivo -24.864,68)`.
  2. En `Conciliación de caja` seleccionar `N.º 12`: `FONDO INICIAL 0,00`, `EFE CRC ingresos 12.425,32`, `egresos 37.290,00`, `saldo -24.864,68` (4 movimientos).
  3. Registrar arqueo con conteo `0` (opción B autorizada) y cerrar.
- **Resultado esperado:** Una caja con fondo `0` y ventas en efectivo no debería terminar con saldo negativo; el sistema debería bloquear el cierre o pedir justificación/reverso antes de convertir el faltante en sobrante.
- **Resultado real:** Se registró el arqueo y el cierre `#6`: `Caja cerrada. Cierre #6, total de sistema -24.864,68`, diferencia `24.864,68 (sobrante: a ingreso por sobrante de caja)`. Los documentos listados para la caja (`factura 1` EFE `10.000,00`, `factura 12` EFE `3.000,00`) no explican los egresos de `37.290,00`.
- **Mensaje de error exacto:** `Sistema espera: -24.864,68 (fondo 0,00 + efectivo -24.864,68)`; `Cierre #6, total de sistema -24.864,68`.
- **Documento/evento/póliza afectados:** Apertura `#12`, Arqueo (conteo `0`, observación `UAT-CAJA-1128A conteo 0 colones autorizado por humano (opcion B)`), Cierre `#6`.
- **Póliza verificada (Diario, 11/2026, sucursal 3, fecha 2026-11-28):** `Débito 1.1.1.2 Caja cobro ruta 24.864,68` / `Crédito 4.2.1.1 Sobrantes de caja y valores 24.864,68` ("Sobrante de caja"). Confirmado también en Mayor de `4.2.1.1` (saldo `24.864,68`).
- **Revisión de los 4 egresos de la #12:** en Mayor `1.1.1.2`, período `11/2026`, sólo aparecen dos movimientos del UAT (`+24.864,68` sobrante y `+10.000,00` fondo de `#15`). En `1.1.1.1 Caja chica`, `11/2026` sin movimientos. Los 4 movimientos que usa Conciliación (`EFE CRC`, egresos `37.290,00`) **no se pudieron localizar** en el período abierto `11/2026` ni en las cuentas de caja revisadas: probablemente están en un período cerrado (`10/2026` o anterior), que la pantalla de Mayor no ofrece. Queda como brecha de trazabilidad: Conciliación y Mayor no muestran el mismo origen de saldo.
- **Impacto contable:** Se registró **ingreso (4.2.1.1) de ₡24.864,68** sobre un conteo que no es un conteo físico real (supuesto UAT). La cuenta de caja `1.1.1.2` queda en cero para esa caja, pero el ingreso es artificial si el saldo negativo viene de egresos mal registrados. Requiere revisión contable y, si el humano lo decide, reverso con justificación.
- **Propuesta de corrección:** (a) bloquear cierre cuando el saldo esperado es negativo y exigir revisión de egresos; (b) mostrar en Conciliación el detalle de los 4 movimientos de egreso; (c) el arqueo no debería aceptar conteo `0` sin confirmación explícita de "caja vacía"; (d) revisar por qué los egresos (`37.290,00`) no se conectan a documentos de la caja.

### #67 — Cobro de contado (factura `2`, ₡11.300 en efectivo) no aparece en Diario ni en Mayor `1.1.1.2` mientras la Conciliación lo cuenta como ingreso

- **Severidad:** 1 (Crítico provisional: el efectivo cobrado en caja no tiene reflejo contable visible; la causa exacta queda por confirmar)
- **Módulo:** `Venta -> Facturación`, `Caja -> Cobrar` (`/initial/charge`), `Caja -> Conciliación de caja`, `Contabilidad -> Diario`, `Contabilidad -> Mayor`
- **Pasos para reproducir:**
  1. Con la caja `#16` abierta (fondo ₡10.000), crear una preventa de contado en `Facturación` (`Factura Contado`, subtotal ₡10.000 + IVA ₡1.300 = ₡11.300) y guardarla.
  2. En `Cobrar`, con clave interna, localizar la preventa y cobrarla en `EFECTIVO 11.300`, confirmando `Sí`.
  3. Revisar `Conciliación de caja` de `#16`, luego `Diario` (`11/2026`, sucursal `CostaPets`) y `Mayor` de `1.1.1.2` (`11/2026`, sucursal `Todas`).
- **Resultado esperado:** El cobro en efectivo genera póliza (`Débito 1.1.1.2 Caja cobro ruta` contra la contrapartida de ventas) y se refleja en el mayor contable de caja.
- **Resultado real:** El cobro se registra: "Cobrado. Comprobante electrónico en proceso" (factura `2`, `Factura Contado`, total ₡11.300,00). La Conciliación de `#16` cuenta `EFE CRC ingresos 11.300,00` (saldo esperado ₡21.300,00). **Pero** en el `Diario` (`11/2026`, sucursal `CostaPets`) y en el `Mayor` de `1.1.1.2` (`11/2026`, sucursal `Todas`) **no aparece ninguna línea de ₡11.300** tras el cierre `#8`: el mayor de `1.1.1.2` sólo muestra fondos, sobrante `#6`, faltante `#8` y devoluciones de fondo.
- **Mensaje de error exacto:** Ninguno en pantalla.
- **Documento/evento/póliza afectados:** Factura `2` (`Factura Contado`, ₡11.300), preventa cobrada, apertura `#16`, cierre `#8`.
- **Hipótesis a confirmar (no verificadas):** (a) la póliza de venta/cobro sólo se contabiliza cuando el comprobante electrónico queda aceptado por Hacienda (estado `en proceso` en el momento de la prueba); (b) el `CobroAplicado` en contado no postea a `1.1.1.2`. Hasta confirmar, la caja física y el mayor contable no cuadran en ₡11.300.
- **Impacto contable:** El cierre `#8` (faltante ₡3.000) contabiliza `Débito 121 / Crédito 1.1.1.2` sobre una caja cuyo ingreso de ventas no aparece en el mayor contable. El saldo final de `1.1.1.2` queda en ₡21.864,68 (sobrante `#6` residual ₡24.864,68 − faltante `#8` ₡3.000), sin el cobro de ₡11.300.
- **Propuesta de corrección:** Confirmar en Bandeja de documentos el estado contable de la factura `2` tras la aceptación de Hacienda. Si la póliza depende de la aceptación, la Conciliación debe mostrar los ingresos pendientes de contabilizar. Si no, el `CobroAplicado` debe postear a `1.1.1.2` en el momento del cobro.
- **Estado de verificación:** Pendiente de confirmar la causa. Reproducido en esta sesión; no se ha comprobado aún el estado Hacienda de la factura `2`.
- **Nota de método:** el `Diario` con sucursal `Todas` no se pudo revisar en el viewport actual (la pantalla muestra "Diario muestra demasiado dato para esta pantalla. Abrala desde un equipo de escritorio."), así que la comprobación de Diario se hizo sólo con sucursal `CostaPets`. La comprobación con sucursal `Todas` se hizo en el `Mayor` de `1.1.1.2`, que sí muestra datos. El `Mayor` de `1.1.1.1` (`11/2026`) no tiene movimientos.

### #68 — El arqueo de una caja sin ventas la deja `Arqueada` y bloquea Facturación ("Este usuario no tiene ninguna caja abierta")

- **Severidad:** 2 (Alto: el arqueo debería ser el último paso del ciclo de caja; registrarlo antes de vender deja al cajero sin caja operativa)
- **Módulo:** `Caja -> Arqueo Caja`, `Venta -> Facturación`
- **Pasos para reproducir:**
  1. Abrir la caja `#15` con fondo ₡10.000 sin ventas.
  2. Registrar el arqueo `#15` con conteo ₡10.000 (sin movimientos).
  3. Ir a `Facturación` con el mismo cajero.
- **Resultado esperado:** La caja sigue operativa hasta la conciliación/cierre, o el sistema advierte que el arqueo cierra el turno.
- **Resultado real:** La apertura pasa a `Arqueada` y `Facturación` muestra "Este usuario no tiene ninguna caja abierta.". Hubo que cerrar `#15` como cuadre (`Caja cerrada. Cierre #7, total de sistema 10.000,00`) y abrir una caja nueva (`#16`) para poder vender.
- **Mensaje de error exacto:** "Este usuario no tiene ninguna caja abierta."
- **Documento/evento/póliza afectados:** Apertura `#15`, Arqueo `#15`, Cierre `#7` (sin diferencia).
- **Propuesta de corrección:** Separar el arqueo parcial (informativo, la caja sigue abierta) del arqueo final; o que `Facturación` acepte cajas `Arqueadas` del mismo día con aviso; y documentar el orden esperado (ventas → arqueo → conciliación → cierre).

---

### #69 — Ventas de contado cobradas el 28/11 no generan eventos `VentaEmitida` ni `CobroAplicado` en la Bandeja, y no llegan al Diario

- **Severidad:** 1 (provisional: ventas cobradas sin reflejo contable; confirma y amplía #67)
- **Módulo:** `Venta -> Facturación`, `Caja -> Cobrar`, `Contabilidad -> Bandeja`, `Contabilidad -> Diario`
- **Pasos para reproducir:**
  1. Con caja `#17` abierta, crear preventa de contado `#3` (`UAT-CLI-1128A Contado`, total ₡11.300) y guardarla.
  2. En `Cobrar` cobrar `EFECTIVO 11.300` (la factura queda `Factura 3`, "Cobrado").
  3. Cerrar la caja (`#9`, cuadre) y revisar `Contabilidad -> Bandeja` (`Eventos`, estado `Todos`, sin filtros) y `Diario` (28/11, CostaPets).
- **Resultado esperado:** Un evento `VentaEmitida` y uno `CobroAplicado` por la factura `3`, con póliza `Débito 1.1.1.2 Caja cobro ruta 11.300` contra ventas e IVA.
- **Resultado real:** En la Bandeja aparecen `DevolucionFondoCaja`, `AperturaCaja`, `DiferenciaCaja`, `AjusteInventario`, `CompraRegistrada`, `CompraAnulada` y `ImportacionCerrada` del 28/11, pero **ningún** `VentaEmitida` ni `CobroAplicado`. El filtro de origen `Venta` devuelve "Sin eventos para el filtro indicado". En el Diario de 28/11 no hay ninguna línea de ₡11.300.
- **Mensaje de error exacto:** "Sin eventos para el filtro indicado." (filtro origen `Venta`).
- **Documento/evento/póliza afectados:** Factura `2` y factura `3` (`Factura Contado`, ₡11.300 cada una, cobradas en efectivo), cierres `#8` y `#9`.
- **Impacto contable:** ₡22.600 de ventas de contado cobradas sin póliza visible. La caja sí los cuenta (arqueo `#17`: "Sistema espera 21.300 = fondo 10.000 + efectivo 11.300").
- **Propuesta de corrección:** Revisar por qué la emisión y el cobro de la factura de contado no generan evento en la Bandeja (¿Hacienda `en proceso`? ¿plantilla de `VentaEmitida` no vigente?), y mostrar en Bandeja los documentos del día que no tienen evento.

---

### #70 — DESCARTADO (error de lectura del tester): `DepositoConfirmado` SÍ se contabiliza contra la cuenta bancaria

- **Severidad:** — (descartado). Verificado en `Contabilidad -> Mayor` (cuenta 58, período 11/2026): la cuenta 58 es **`1.1.2.1 — BAC colones`**; "Origen del fondo de caja" es solo la descripción de las líneas de apertura de caja. Por tanto `DepositoConfirmado` debita BAC colones y el fondo de caja se origina en esa cuenta bancaria. Mapeo verificado en el selector del Mayor: 57 = `1.1.1.2 Caja cobro ruta`, 66 = `1.1.5.1 Cuentas por cobrar a empleados` (el faltante > tope sí va al cajero), 89 = `4.2.1.1 Sobrantes de caja y valores`, 121 = `6.1.6.9 Faltantes de caja y valores`, 124 = `6.1.6.12 IVA soportado no acreditable`, 148 = `1.1.6.1.4 Mercadería para la venta`, 77 = `2.1.1.1 Cuentas por pagar proveedores`.
- **Observación menor que sí queda:** el fondo de caja sale siempre de BAC colones (no de Caja chica); si el negocio entrega el fondo desde otra cuenta, se necesita configurarlo. Lo que sigue abajo es el texto original, conservado solo como historial.
- **Severidad original:** 2 (provisional)
- **Módulo:** `Caja -> Depósitos -> Consulta Depósitos` (confirmar), `Contabilidad -> Bandeja`, `Contabilidad -> Diario`
- **Pasos para reproducir:** generar el depósito `UAT-DEP-1128A` (BAC SJ, cuenta `784165 · COLON`, ₡15.000) y confirmarlo en Consulta Depósitos.
- **Resultado esperado:** póliza `Débito [cuenta bancaria 784165 COLON] / Crédito 57 Caja cobro ruta`, o al menos una cuenta bancaria identificable.
- **Resultado real:** `Débito 58 "Depósito confirmado" 15.000` / `Crédito 57 "Efectivo depositado" 15.000`. La cuenta 58 se llama "Origen del fondo de caja" y ya se usa en aperturas y devoluciones de fondo. El saldo de la cuenta de banco no se ve en el Diario.
- **Impacto:** el mayor de la cuenta 58 mezcla el fondo de caja con depósitos bancarios; el saldo del banco no sale en balance.
- **Propuesta:** mapear la cuenta del banco (cuenta 784165 COLON) a una cuenta contable propia y usarla en `DepositoConfirmado`.

### #71 — Barra "Ocurrió un error inesperado" en Consulta Depósitos (observado una vez, no reproducido)

- **Severidad:** 3 (provisional)
- **Módulo:** `Caja -> Depósitos -> Consulta Depósitos`
- **Pasos:** tras confirmar el depósito, al cambiar el filtro de Estado a `Confirmado` y pulsar Consultar, la pantalla quedó en "Buscando" y apareció la barra "Ocurrió un error inesperado. Recargar" (la pantalla no mostró el resultado). Recargar la página y repetir la búsqueda funcionó.
- **Nota:** puede venir de la manipulación de la página por CDP y no del producto. Hace falta repetirlo en una sesión limpia.

### #72 — Mayor de `1.1.1.2 Caja cobro ruta` queda con saldo ₡11.864,68 con todas las cajas del día cerradas (provisional)

- **Severidad:** 2 (provisional; requiere conciliar con el negocio)
- **Módulo:** `Contabilidad -> Mayor` (cuenta 57, período 11/2026, 28/11), `Caja -> Conciliación`
- **Resultado real:** saldo final ₡11.864,68. Movimientos del día: 7 débitos "Fondo de caja entregado" contra 6 créditos "Fondo de caja devuelto"; débito de ₡24.864,68 "Sobrante de caja" (cierre anterior a esta sesión), sobrantes ₡1.000, faltantes ₡3.000 y ₡6.000, "Efectivo depositado" ₡15.000. Los cobros de contado en efectivo (₡11.300) no aparecen (ver #67 y #69).
- **Resultado esperado (4.7):** con las cajas cerradas, el saldo de la cuenta de caja debería quedar en cero o igual al efectivo realmente pendiente de depositar, sin acumulación diaria.
- **Impacto:** la cuenta de caja se infla con sobrantes y entregas sin su devolución; no cuadra con el efectivo físico.
- **Actualización:** el 7.º "fondo entregado" sin devolución corresponde a la apertura **`#21` (Caja 2, fondo ₡10.000), que sigue abierta** (Bandeja: `AperturaCaja Aperturas #21`; Apertura Caja avisa "Este cajero ya tiene la apertura #21 abierta"). Esa apertura se usó después para la Fase 3. Queda por identificar de qué cierre sale el sobrante de ₡24.864,68 (sesión anterior, no se tocó).
- **Relación con #69/#73/#74:** las ventas del día no llegaron a Hacienda como aceptadas, por lo que no generan `VentaEmitida`/`CobroAplicado`; el efectivo cobrado está en la caja operativa pero no en el Mayor.

### #73 — Factura a "Cliente de contado" falla con `ErrorTecnico`: `NumTelefono = 00000000` inválido en el XML

- **Severidad:** 1 (provisional: bloquea la emisión a cliente de contado genérico)
- **Módulo:** `Ventas -> Facturación` -> `Caja -> Cobrar` -> `Documentos Emitidos`
- **Pasos:** Facturación (serie Factura de Contado, COLON, bodega FERIA, botón "Contado", servicio `UAT-SRV-1128`, ₡16.950) -> Guardar preventa (#5) -> Cobrar (efectivo ₡10.000 + tarjeta ₡6.950, ref `UAT-TARJ-1`) -> "Cobrado. Comprobante electrónico en proceso".
- **Resultado real:** Documentos Emitidos, factura #5, estado `ErrorTecnico`. Mensaje Hacienda: `The '...facturaElectronica:NumTelefono' element is invalid - The value '00000000' is invalid according to its datatype 'Integer' - The MinInclusive constraint failed.` El cajero ya cobró y no recibe ningún aviso de que el comprobante falló.
- **Resultado esperado:** el XML omite el nodo de teléfono cuando el cliente no lo tiene (es opcional en el esquema 4.4) o el sistema bloquea antes de cobrar.
- **Impacto:** toda venta de contado a cliente genérico queda sin comprobante válido y sin póliza contable.
- **Propuesta:** no enviar `NumTelefono` si el valor es 0/vacío.

### #74 — Facturas del cliente `UAT-CLI-1128A Contado` rechazadas por Hacienda: "El contribuyente que firma la factura electrónica no es el emisor (código -60)"

- **Severidad:** 1 (provisional; puede ser de entorno: certificado de firma de pruebas)
- **Módulo:** `Documentos Emitidos` (facturas #2, #3, #4 del 28/11, todas `Rechazado`)
- **Resultado real:** mensaje Hacienda `-60`: la cédula del certificado de firma no coincide con la del emisor (Ticofoodster MD S.R.L, empresa 1). Ver también "Comprobante recibido en ambiente de pruebas".
- **Impacto:** ninguna factura del día fue aceptada; no hay `VentaEmitida` ni `CobroAplicado` en la Bandeja (explica #67 y #69).
- **Pendiente de decisión:** confirmar con SUVESA si el certificado cargado en `Parámetros -> Empresas` es el del emisor. Si es limitación de entorno, clasificar la Fase 3 de emisión como **"Bloqueado por entorno"**.

### #75 — El cajero puede cobrar y cerrar caja con documentos rechazados sin ninguna alerta

- **Severidad:** 2 (provisional)
- **Módulo:** `Caja -> Cobrar`, `Conciliación`
- **Resultado real:** `Cobrar` confirma "Cobrado" aunque el comprobante termine en `Rechazado`/`ErrorTecnico`; la caja operativa suma ese efectivo en el arqueo pero el Mayor no (ver #72). No hay indicador visible al cajero ni bloqueo de cierre por documentos pendientes de reintento. Existe "Reintentar emisión" en `Opciones fiscales`, pero hay que ir a buscarlo.
- **Propuesta:** aviso en Cobrar (estado del comprobante tras unos segundos) y alerta en Conciliación con documentos no aceptados.

### #76 — "Estatus contable" da un mensaje engañoso cuando el documento no fue aceptado

- **Severidad:** 3
- **Resultado real:** `Este documento no ha generado eventos contables (puede que la contabilidad no esté activa en su sucursal).` La contabilidad sí está activa en CostaPets; la causa real es que Hacienda no aceptó el documento.
- **Propuesta:** mostrar "Documento no aceptado por Hacienda (estado X); no genera póliza".

### #78 — Abono Pagar: "Cuenta destino" no se puede elegir cuando el número de cuenta del proveedor es alfanumérico (IBAN)

- **Severidad:** 1 (provisional: bloquea el abono a cualquier proveedor cuya cuenta destino no sea solo dígitos; los IBAN de Costa Rica empiezan con letras `CR`)
- **Módulo:** `Compras -> Abono Pagar` (`Views/Compras/AbonoPagar.razor`, línea 26: `<option value="@c.NumCuenta">` enlazado a `_cuentaDestino`, declarado `long`)
- **Pasos:** Abono Pagar (clave interna) -> proveedor `UAT-PROV-1128A CRC` (cuenta destino `CR-PROV-CRC-1128A`) -> banco BAC SJ, cuenta `784165 · COLON`, recibo, abono ₡10.000 en `UAT-CMP-1128A` -> elegir cuenta destino.
- **Resultado real:** la selección vuelve a "Seleccione..." y el botón muestra "Complete recibo, banco, cuenta bancaria y cuenta destino antes de registrar". Con `UAT-PROV-1128B` (`CR-PROV-USD-1128B`) pasa igual. Solo funciona con `UAT-PROV-1128D USD` (cuenta numérica `100112804`).
- **Impacto:** no se puede registrar abono en colones a los proveedores UAT A y B (ni en general a cuentas alfanuméricas).
- **Propuesta:** guardar la cuenta destino como `string` (o enlazar por id de cuenta), sin parsear a número.

### #79 — Abono en dólares: conversión a colones con tasas inconsistentes (₡600 y ₡515 por USD vs oficial ₡447,41) y la factura sale de las pendientes (provisional)

- **CORRECCIÓN POSTERIOR (Revaluación, simulación al 30/11):** el abono SÍ fue de USD 20: `1.1.2.2 BAC dólares` queda en `−20,00 USD` y `2.1.1.1` en USD conserva saldo `−36,50 USD`. Mi lectura inicial ("saldó USD 50") era errónea. El defecto real: la póliza convierte USD 20 a `₡12.000` en el banco (₡600/USD) y `₡10.300` en CxP (₡515/USD), con tasa de venta oficial `₡447,41`; la diferencia se lleva a `6.3.1.2` ("Pérdida por diferencial cambiario ₡1.700") sin que corresponda al tipo de cambio del día. Además la factura `UAT-IMP-1128A` (saldo restante USD 30) deja de aparecer en las pendientes del proveedor tras el abono, y el abono acredita la cuenta `1.1.2.2 BAC dólares` aunque se eligió `784165 · COLON`.
- **Severidad:** 1 (provisional; falta confirmar el tipo de cambio que usa la pantalla)
- **Texto original (conservado como historial):**
- **Módulo:** `Compras -> Abono Pagar`, `Contabilidad -> Diario`
- **Pasos:** moneda Dólares, banco BAC SJ, cuenta `784165 · COLON` (única disponible), proveedor `UAT-PROV-1128D USD` (cuenta `100112804`), factura `UAT-IMP-1128A` saldo USD 50, abono **20**, recibo `UAT-ABONO-1128B`, Registrar abono -> confirmar (con doble clic en "Registrar").
- **Resultado real:** "Abono registrado correctamente". La factura desaparece de las pendientes del proveedor (el proveedor sale de la lista) y la Bandeja muestra **un solo** evento `PagoProveedorAplicadoUsd Compras #3` (el doble clic no duplicó, cumple #4). Póliza: `Debito 77 Cuentas por pagar en dólares 10.300` / `Credito 59 Banco en dólares 12.000` / `Debito 143 Pérdida por diferencial cambiario 1.700`. Esos montos corresponden a USD 50 (`50×206 = 10.300`; `50×240 = 12.000`), no a USD 20.
- **Resultado esperado:** saldo restante USD 30 y póliza proporcional al abono de USD 20.
- **Otros:** con moneda Dólares la lista "Cuenta bancaria" solo ofrece `784165 · COLON` (no hay cuenta en dólares configurada: se paga dólares desde una cuenta en colones y la póliza acredita "Banco en dólares" 59). Después de registrar, el formulario no se refresca: sigue mostrando saldo 50,00 y abono 20,00 hasta recargar (#80).

### #80 — Abono Pagar no refresca la pantalla tras registrar

- **Severidad:** 3
- **Resultado real:** tras "Abono registrado correctamente" las líneas siguen con el saldo anterior y el monto abonado; hay que recargar. Riesgo de que el usuario registre dos veces.

### #81 — Reporte `Ventas` suma como "Venta neta" facturas rechazadas por Hacienda

- **Severidad:** 2 (provisional)
- **Módulo:** `Módulo Reportes -> Ventas` (rango Hoy)
- **Resultado real:** "4 registros", `Venta neta 50.850,00`, `Documentos 4`, estado "Cancelada" para las facturas #2, #3, #4 (`Rechazado`) y #5 (`ErrorTecnico`). Contabilidad: ninguna `VentaEmitida` y el Mayor no recoge esas ventas; el reporte `IVA Repercutido` aclara que solo cuenta "comprobantes aceptados por Hacienda".
- **Impacto:** la venta del reporte comercial (₡50.850) no cuadra con la contabilidad (₡0) ni con lo fiscalmente aceptado.
- **Propuesta:** excluir (o separar en una columna) los documentos no aceptados; añadir columna "Estado Hacienda".

### #82 — Reporte `Arqueos y cierres` no refleja cierres ni diferencias

- **Severidad:** 2 (provisional)
- **Módulo:** `Módulo Reportes -> Arqueos y cierres` (rango Hoy)
- **Resultado real:** "7 registros", `Arqueos 7`, **`Cierres 0,00`**, `Total sistema 0,00`; la columna "MONTO SISTEMA" repite exactamente el "TOTAL CONTADO" (p. ej. apertura #18: 7.300 / 7.300 aunque el sistema esperaba 6.300 y hubo sobrante de 1.000; apertura #19: 4.000 / 4.000 aunque esperaba 10.000 y hubo faltante de 6.000). Todos aparecen con estado "Arqueo" aunque ya se cerraron (cierres #10, #11, #12 y anteriores).
- **Resultado esperado:** monto de sistema del arqueo, diferencia y estado "Cerrada".
- **Otro:** la numeración "Arqueo #10…#16" del reporte no coincide con la de `Consulta de Arqueos` (N.º 12, 15…20).

### #83 — Pre-cierre 11/2026: bloqueado, y el aviso "Cargando" queda fijo tras terminar

- **Severidad:** informativo (resultado de Fase 10.1) / 3 (aviso "Cargando" fijo)
- **Módulo:** `Contabilidad -> Cierre -> Ejecutar pre-cierre` (11/2026, solo verificación; **no se cerró ningún período**)
- **Resultado:** "No se puede cerrar todavía. Eventos bloqueantes: 0 — Diferencias sin resolver: 20". Bloqueos: (1) "3 documento(s) del período debieron contabilizarse y no tienen evento contable: revíselos en Reproceso" (las facturas rechazadas/error, ver #73/#74); (2) "Falta la revaluación mensual de los saldos en moneda extranjera"; (3) "20 diferencia(s) de conciliación sin resolver" (CxC 9.230.590,55; CxP −64.569,67; Inventario 2.921.244,21).
- **Otro:** el aviso flotante "Cargando" no desaparece aunque la respuesta ya llegó (visible más de 50 s).

### #85 — "Ejecutar revaluación" falla con error SQL crudo de llave foránea y bloquea el pre-cierre

- **Severidad:** 1
- **Módulo:** `Contabilidad -> Revaluación` (11/2026, USD, tasa 447,41)
- **Pasos:** Empresa 1, Emisor 1, ejercicio 2026, mes 11, moneda USD -> Simular (ajuste: `1.1.2.2 BAC dólares` 3.051,80 y `2.1.1.1` −1.351,80) -> Ejecutar revaluación -> "¿Publicar la revaluación de 11/2026 a la tasa 447,4100? Se crea una póliza y no se puede repetir." -> Sí, continuar.
- **Resultado real:** diálogo "No se pudo ejecutar la revaluación: The INSERT statement conflicted with the FOREIGN KEY constraint "FK_AsientosContables_EventosContables_IdEventoContable". ..." Se reprodujo dos veces; "Revaluaciones ejecutadas" sigue vacío. Es el mismo patrón de FK del hallazgo previo #26 (que sí quedó resuelto para pólizas manuales), ahora en la póliza de revaluación.
- **Exposición de información:** el aviso completo revela `The conflict occurred in database "CostaPetsPOSStaging", table "dbo.EventosContables", column 'Id'` (nombre de base y tabla al usuario final).
- **Impacto:** no se puede registrar la revaluación mensual en moneda extranjera; el pre-cierre de 11/2026 la exige ("Falta la revaluación mensual de los saldos en moneda extranjera", #83). Además se muestra el error técnico de SQL al usuario.
- **Propuesta:** crear el evento contable de revaluación antes del asiento; mostrar mensaje funcional.

### #86 — Reproceso (simulación): regenerar `CompraRegistrada #9` sin regenerar su `CompraAnulada` descuadraría el mayor; pólizas históricas con montos erróneos

- **Severidad:** 2 (provisional)
- **Módulo:** `Contabilidad -> Reproceso -> Simular` (Empresa 1, Emisor 1, sin filtros)
- **Resultado:** "Simulada — 35 evento(s) simulado(s) — 3 con diferencia". Difieren: `CompraRegistrada Compras #9` (antes `Dr 13.422.300 / Cr 15.167.199 / Dr 1.744.899`; después `Dr 30.000 / Cr 33.900 / Dr 3.900`) y `CompraRegistrada Compras #11` (antes `Dr 22.370,50 / Cr 25.278,67 / Dr 2.908,16`; después `Dr 50 / Cr 56,50 / Dr 6,50`). `CompraAnulada Compras #9` aparece "Igual" (reversa ₡13.422.300).
- **Riesgo:** al aprobar el reproceso, el registro de #9 pasaría a ₡30.000 pero su anulación seguiría reversando ₡13.422.300, dejando el mayor descuadrado en ₡13,4 M. **No se aprobó el reproceso por esa razón.**
- **Causa probable:** pólizas históricas contabilizadas con importes en moneda extranjera sin convertir/convertidos mal (relacionado con #54 y con el monto de ₡13,4 M en `2.1.1.1`/`6.1.6.12` de la Balanza).
- **Propuesta:** el reproceso debe regenerar el par registro/anulación junto, o bloquear cuando exista un evento de anulación dependiente.
- **Dato adicional:** el sobrante de `₡24.864,68` (`4.2.1.1`, ver #72) corresponde a `DiferenciaCaja Cajas #6` (cierre #6 de una sesión anterior).

### #84 — Redondeo distinto entre pantallas: Mayor CxP 98.526,16 vs 98.526,17

- **Severidad:** 3
- **Resultado real:** `Conciliación contra el mayor` muestra el mayor de `2.1.1.1` en 98.526,16 y el pre-cierre en 98.526,17 (misma cuenta, mismo corte); la Balanza trae 98.526,16.
- **Propuesta:** un solo redondeo/formato central (ya existe un hallazgo similar, #47 e).

### #77 — Detalle de documento con datos vacíos y error técnico crudo al ver XML

- **Severidad:** 3
- **Resultado real:** "Detalle del documento" muestra `Moneda —`, `Subtotal gravado 0,00`, `Subtotal exento 0,00` aunque el total es ₡16.950 (gravado ₡15.000). "Ver XML firmado" de la factura #5 muestra `El API respondió 404: {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.5","title":"Not Found",...}` (JSON técnico, contra la regla de no mostrar errores técnicos). Además el toast al guardar la preventa dice `Documento # — total 16.950,00` sin número.
- **Propuesta:** completar los campos del detalle y traducir el 404 a "El documento no tiene XML firmado porque no llegó a firmarse".

### #87 — Consignación: la prefactura descuenta la existencia de consignación de inmediato; "Cierre total" y conteo borrador desactualizado

- **Severidad:** 2
- **Pasos:** Consignación → Conteo físico → conteo #4 (Borrador del 21/10) → "Generar prefactura" → clave interna, serie `Consignacion`, empresa, actividad → Generar prefactura.
- **Resultado real:** (a) El Kardex registra al instante una `Venta` documento `566` (−1,000 Pupet Shampoo, existencia 3,000 → 2,000) aunque la factura no se ha emitido ni cobrado; si la preventa se descarta, no hay en pantalla una forma evidente de devolver el stock. (b) El conteo #4 estaba "Borrador" desde el 21/10 y no incluía lo ingresado después (UAT-ART-200): al abrirlo no avisa que su base de "consignado" está desactualizada. (c) Tras confirmar "Generar prefactura" la pantalla no navega a la preventa ni muestra el número generado; hay que adivinarlo en el Kardex. (d) Boletas nuevas valoran a `precio` (₡10.000 por unidad) mientras las antiguas valoran a `costo` (₡5.000): la columna "VALOR" mezcla bases sin mostrar la diferencia.
- **Propuesta:** mostrar número de preventa y enlace tras generar; avisar si el conteo es anterior a movimientos posteriores; definir y mostrar la base de valoración (costo vs precio).

### #88 — Reportes con cifras que se contradicen entre sí y con el libro contable (mismo período, 01–28/11/2026)

- **Severidad:** 1 (el usuario no puede saber cuál cifra es la oficial)
- **Resultado real (todo medido en pantalla el 28/11):**

| Concepto | Reporte A | Reporte B | Referencia |
|---|---|---|---|
| Ventas del mes | `Ventas detalle` "Venta neta" **82.131,53** (sin IVA) | `Panel ejecutivo` "Facturación neta" y `Ventas vs compras` **92.808,63** (con IVA, 10 docs.) | IVA repercutido (10 comprobantes no aceptados) = 10.677,10 = la diferencia exacta. Ambas incluyen facturas **rechazadas** (#81) y el Panel la llama "neta" |
| Valor del inventario a costo | `Reporte Inventario` **2.983.931,38** | `Panel ejecutivo` **3.012.378,60** | Mayor de Inventario **3.020.136,93** (ver #55) |
| Cartera vencida | `Panel ejecutivo` "Cartera vencida +90 días" **0,00** y `Reporte CxC` "Vencido +90 = 0" | `Cobranza → Seguimiento`: **132 facturas vencidas, saldo 9.166.990,76** (mora hasta 340 días) | Mayor CxC 9.230.590,55 |
| Saldo de CxC | `Reporte CxC` "Saldo pendiente" **57.450,25** (solo movimientos del período) | Mayor CxC **9.230.590,55** | El rótulo "Saldo pendiente" no dice que es solo del período |
| IVA acreditable de compras | `Reporte Compras` "IVA acreditable" **7.910,50** | `IVA soportado` "Acreditable neto" **1.302,50** (total 9.310,50) | |
| Mermas | `Reporte Mermas` "Costo de mermas" **7.500,00** (2 líneas) | Distribución/evolución del mismo reporte: **3.000,00** | |
| Trazabilidad | Encabezado Entradas **149,50** / Salidas **49,50** | Distribución Salida **237,50**, Toma física 30,00, Entrada 20,00 | |
| Margen | `Panel ejecutivo` "Margen bruto estimado" **28.235,63** (ventas − compras) | `Rentabilidad` "Margen bruto" **48.239,46** | |
| CxP | `Reporte CxP` "Saldo pendiente" **64.466,50** | Mayor CxP 98.526,16; gráfico del mismo reporte 68.704,00 | (#51) |

- **Propuesta:** definir una sola fuente por KPI (idealmente el libro/auxiliar), excluir documentos no aceptados por Hacienda de "Venta neta", rotular claramente "período" vs "saldo total", y añadir la nota "(con IVA)" donde aplique.

### #89 — Bitácora de auditoría: IDs temporales negativos, hora desfasada 6 h y tope de 500 registros

- **Severidad:** 2
- **Resultado real:** (a) La columna de entidad muestra identificadores como `-9223372036854774807` (llave temporal de EF) para `SolicitudFaltante`, `PromesaPago`, `InteraccionCobro`, `SeguimientoCobro` y `SeguimientoCobroFactura` recién creados, en vez del id real (el `Modificar` de `SeguimientoCobro` sí muestra `6`). (b) Los registros de las 15:5x se muestran como `21:5x` (hora UTC rotulada "hora del equipo"); el pie de otros reportes dice `Actualizado 16:13` en hora local. (c) Con un solo día salen "500 registros · Página 1 de 50": el tope de 500 no se avisa como truncado. (d) Filtros de fecha en texto libre (`dd/MM/yyyy`), no selector.
- **Propuesta:** guardar el id definitivo tras `SaveChanges`, convertir a hora local y avisar cuando se alcance el límite.

### #90 — `Prorrata` tarda más de 30 segundos con "Calculando…" sin progreso

- **Severidad:** 2 (rendimiento > 5 s)
- **Resultado real:** Con emisor Ticofoodster, año 2026, hasta noviembre, el botón Calcular deja "Calculando…" más de 30 s (resultado visible entre 30 y 50 s). Otros reportes responden en < 6 s. El resultado es coherente (100 %, sin IVA de condición 05).
- **Propuesta:** consulta asíncrona con indicador o caché por emisor/año.

### #91 — `Importaciones` y `IVA`: filtros por defecto en el mes anterior y reporte de importaciones solo por ID

- **Severidad:** 3
- **Resultado real:** `IVA repercutido` e `IVA soportado` arrancan en octubre (mes anterior); un usuario que abre el reporte en noviembre ve "No hay comprobantes aceptados" y puede declarar en cero. `Importaciones` pide "Proveedor (ID)" numérico en vez de buscador por nombre. `IVA soportado` resta devoluciones de compra (₡2.047,50, incluida la `DEV-2` de ₡1.560 de una compra cuyo IVA aún estaba "Pendiente de Mensaje Receptor", es decir, nunca acreditado), de modo que el "Acreditable neto" (1.302,50) castiga dos veces; el reporte lo avisa con "confirme el ajuste con el contador".
- **Propuesta:** rango por defecto = mes en curso; buscador de proveedor; no restar devoluciones de compras no acreditadas.

### #92 — Cobranza: validaciones de la promesa de pago sin mensaje visible

- **Severidad:** 3
- **Resultado real:** En `Seguimiento 6 → Promesa de pago`, un monto mayor al saldo (₡200.000 > ₡138.228,68) y una fecha pasada (01/11/2026) dejan el modal abierto sin guardar y **sin ningún toast ni texto de error captado**; el usuario no sabe por qué no guarda. Con datos válidos guarda bien ("Promesa de pago registrada").
- **Propuesta:** mensaje junto al campo (`Monto máximo 138.228,68`, `La fecha debe ser futura`).

### #93 — Módulo Inventario / Gestión Comercial: demoras y textos

- **Severidad:** 3
- **Resultado real:** "Consulta Estados Albaranes" tarda ~10 s en mostrar "No hay peticiones pendientes" (indicador "Obteniendo..."); el banner dice "la consulta de peticiones está activado" (concordancia). `Calendario hábil` muestra "Cargando / Total del año 0" mientras el panel de metas ya considera 21 días hábiles. `Producción → Calculadora` permite abrir "Producir" sin lotes de insumos y solo avisa "Faltan 0,048 — elija otro lote" por insumo, sin decir que no hay existencias del insumo en la bodega.
- **Propuesta:** indicar "Sin existencias de este insumo en la bodega".

### #94 — `Puesta en marcha`: los selectores Empresa y Emisor quedan vacíos al llegar por navegación interna

- **Severidad:** 2
- **Pasos:** estando dentro de la app, ir a `Contabilidad → Puesta en marcha` (navegación del menú, sin recargar).
- **Resultado real:** `Empresa` y `Emisor` solo muestran "Seleccione..." (sin la opción `Ticofoodster MD S.R.L`) durante más de 10 s y la pantalla queda sin contenido (ni estado de puesta en marcha ni sucursal piloto). Con recarga completa de la página (F5 / abrir la URL) los selectores sí cargan y aparece "El libro opera como oficial… Sucursal piloto… Iniciar modo sombra". Las demás pantallas contables (Dimensiones, Gastos, Deducibilidad…) cargan sus selectores con la misma navegación.
- **Propuesta:** cargar las listas en `OnInitializedAsync` igual que el resto de pantallas contables; mostrar indicador de carga.

### #95 — `Reclasificación de inventario`: la simulación es silenciosa y su aviso confunde "libro 0,00" con el libro real

- **Severidad:** 2
- **Resultado real:** (a) Con Empresa/Emisor/fecha elegidos, un primer `Simular` (clic programático, dos veces) no mostró resultado ni toast durante 15 s; con un clic real el resultado apareció y con él el botón `Ejecutar reclasificación` (observado así una vez; puede ser un artefacto de la automatización, no confirmado). (b) El resultado dice "Saldo de la cuenta general 1.1.6.1 = 0,00" y "El libro tiene 0,00 y el inventario físico valorado suma 3.012.378,60; la diferencia de −3.012.378,60 se lleva a mercadería", cuando el libro del inventario (`1.1.6.1.x`) tiene **98.892,72** — el mensaje compara contra la cuenta de control (0 por diseño). Ejecutar tal cual crearía una póliza por ₡3,0 M contra mercadería sin que exista el inventario inicial en el libro. (c) La propuesta mueve **₡230.263,04 a `1.1.6.1.3` Producto terminado** cuando el libro solo tiene ₡98.892,72 en inventario (re-test #6: el `002` sigue como Producto terminado).
- **Propuesta:** mostrar el saldo real de las subcuentas, bloquear `Ejecutar` si la diferencia con el libro supera un umbral, y exigir primero `Saldos iniciales`.

### #96 — Estados financieros: sin ingresos por ventas, "Cuadra" con 0,01 de diferencia, diferencial cambiario clasificado como "Comisiones bancarias" y bitácora con usuario "sistema"

- **Severidad:** 2
- **Resultado real:** (a) Estado de resultados con 0,00 de ingresos y costo de ventas por las ventas rechazadas/no contabilizadas (efecto de #73/#74/#69), por lo que la utilidad (−91.418,76) solo refleja gastos y sobrantes. (b) `Situación financiera` y `Balanza` muestran el sello **"Cuadra"** aunque Total activos 107.107,40 ≠ pasivos 198.526,17 + patrimonio −91.418,76 = 107.107,41; en el Balance, la suma de renglones de pasivo es 198.526,16 pero el total dice 198.526,17 (mismo origen que #84). (c) En NIIF, `6.3.1.2 Diferencial cambiario` (1.700) sale bajo "Gastos financieros → 6.3.1 Comisiones y gastos bancarios". (d) `Contabilidad → Bitácora` registra todas las acciones (`ForzarContabilizacion` de Compra #10, `FijarPuestaEnMarcha`, `AsignarCuentaPorBanco`) con usuario **`sistema`** aunque las ejecutó `darias` / el tester. (e) `IVA no acreditable` 8.855,67 (6.1.6.12) no coincide con 4.400,50 del reporte `IVA soportado` (ver #88).
- **Propuesta:** redondear una sola vez en el servidor, clasificar `6.3.1.2` como diferencial cambiario, registrar el usuario real en la bitácora contable.

---

## 6. RE-PRUEBA DE HALLAZGOS PREVIOS (1–26 de `docs/UAT_CONTABILIDAD_EN_VIVO.md`)

| # | Hallazgo previo | Estado en re-prueba 2026-11-28 | Evidencia |
|---|---|---|---|
| 1 | Sobrante de toma física no tiene asiento | **Corregido** | `Toma #2` (`+₡3.000`), `Toma #4` mixta (`+₡5.172,22`) y `Toma #7` (`+₡1.600` Materia prima) generaron `AjusteInventario` acreditando `4.2.1.2`. |
| 2 | Salida de inventario de consignación facturada no se contabiliza | **Bloqueado por entorno** | La prefactura (venta #566) descontó stock en el Kardex, pero la factura no puede emitirse (Hacienda sandbox, #73/#74): "Estados de Consignación" dice "No hay liquidaciones facturadas para el período". No se pudo ver `VentaEmitida`. |
| 3 | El banco del cobro no es el banco del asiento | **Parcial** | En depósitos el asiento usa la cuenta del banco elegido (`784165 · COLON` → `Dr 58 / 1.1.2.1 BAC colones`, #24). En el abono a proveedor, la cuenta elegida no coincide con la moneda del asiento (#78/#79: acredita `1.1.2.2 BAC dólares` en una cuenta colones). |
| 4 | El abono se puede confirmar dos veces | **No reproducido** | `Abono Pagar` registró `UAT-ABONO-1128B` una vez y la factura salió de pendientes; no se probó un segundo envío (la pantalla no refresca, #80, lo que sí permite reenviar). |
| 5 | Traslado a bodega consignación misma sucursal sin rastro contable (decisión diseño) | **Se mantiene (diseño)** | Reposición de central (Zapote → central, 3 u.), ingreso #6 y salida #7 no generaron ningún evento en la Bandeja (los últimos eventos del 28/11 son caja/depósitos/póliza manual). Sigue sin póliza, como se decidió. |
| 6 | Artículo 002 caía en `1.1.6.1.3` Producto terminado | **Persiste (en BD staging)** | En `Inventarios -> 002 -> Editar`, `002 Alimento Barf Perro Adulto` sigue como `Tipo de artículo = 3 (Producto terminado)` (con fórmula de producción activa). Además su pestaña `Existencias` falla (`#44`). |
| 7 | Compra 2026-11-11 (Compras #14) en error | **No verificable (otra BD)** | En esta BD no existe Compras #14 (`0` eventos en Bandeja). |
| 8 | `EsDeducible` no se ve en el catálogo | **RESUELTO** | `Catálogo cuentas → 1.1.6.1 → Editar` muestra la casilla "Deducible" (`ec-deducible`) junto a Efectivo/Monetaria/Movimiento/Control. `Deducibilidad` lista las pólizas con su estado (`DiferenciaCaja` 3.000 y `FaltanteCastigado` 6.000 en `6.1.6.9`, "No" deducible, con "Respaldo / Declarar deducible"). |
| 9 | Cuenta `1.1.6.1` admite movimiento teniendo subcuentas | **RESUELTO** | `1.1.6.1 Inventario disponible venta` aparece como **Control** (insignia en el árbol) y su "Permite movimiento" está desmarcado; los movimientos están en `1.1.6.1.1`/`1.1.6.1.4`. |
| 10 | Liquidación de consignación muestra facturado 0 | **No verificable** | No existe ninguna liquidación facturada en el rango (la emisión está bloqueada por entorno, #73/#74). |
| 11 | Corte de comisiones liquida todo el rango (diálogo con detalle) | **No verificable (entorno)** | Sin comisiones liquidables, `Cerrar período` queda deshabilitado; no se pudo abrir el diálogo de corte. |
| 12 | Ruido de clave duplicada en comisiones | **No se reproduce** | La pantalla carga y consulta sin errores de consola ni toast; sin datos no se puede afirmar más. |
| 13 | Fecha en Estados de consignación impresa como `.ToString(...)` | **No verificable** | La tabla de Estados está vacía (sin liquidaciones facturadas). Las fechas del Kardex salen bien formateadas (`28/11/2026 15:45`). |
| 14 | Descuento/impuesto de compra muestran `0:N2%` | **Parcial (pendiente validar campos tras desbloqueo 2.1)** | PDF `Compra #7` imprime importes correctamente; falta inspeccionar el grid de edición de `Compra` al reingresar `clave interna`. |
| 15 | Rejillas de comisiones y prefactura muestran id interno en vez de código/lote | **Parcial** | Conteo y prefactura de consignación muestran código y descripción (`112 Pupet Shampoo…`) y lote (`2602012`), no ids internos. Comisiones: pendiente. |
| 16 | Aclaración depósito de factura vs depósito de caja en pantalla | **Corregido** | `Consulta Depósitos` muestra banner explícito diferenciando `CobroAplicado` (depósito de factura) vs `DepositoConfirmado` (traslado efectivo caja → banco). |
| 17 | Conciliación no lista caja en estado `A` | **RESUELTO** | `Conciliación de caja` lista las aperturas abiertas (p. ej. `N.º 15 — Diego Arias`, luego #17–#21) con su desglose por forma de pago. |
| 18 | Arqueo no muestra efectivo esperado del sistema | **RESUELTO** | `Arqueo Caja` muestra "Sistema espera: X (fondo + efectivo)" para colones y dólares antes de registrar el conteo (p. ej. 21.300,00 = fondo 10.000 + efectivo 11.300). |
| 19 | Cierre de caja no dice la diferencia que va a contabilizar | **RESUELTO** | Al cerrar, la pantalla indica la diferencia y a qué cuenta va ("sobrante: a ingreso por sobrante de caja"; "faltante: a gasto si no pasa el tope de la empresa; si lo pasa, a cobrar al cajero"). |
| 20 | Apertura de caja responde número `0` | **RESUELTO** | Aperturas #15–#21 registradas con número real (p. ej. `#20`, `#21`); la Bandeja las muestra como `Aperturas #N`. |
| 21 | Fondo de caja no entra al libro (`AperturaCaja` / `DevolucionFondoCaja`) | **RESUELTO** | `AperturaCaja` y `DevolucionFondoCaja` aparecen `Contabilizado` en Bandeja; póliza `Dr 57 / Cr 58` al abrir y `Dr 58 / Cr 57` al cerrar (verificado en Diario y Mayor). |
| 22 | Faltante > ₡5.000, rebajo por planilla y castigo | **PARCIAL** | Faltante > tope genera `Dr 66 / Cr 57` (por cobrar al cajero, 1.1.5.1); **castigo ejecutado y OK** (`Dr 121 / Cr 66`). "Rebajo por planilla" existe en `Diferencias de caja` pero no se ejecutó. |
| 23 | `NotaCreditoEmitida` sin plantilla vigente | **Plantilla vigente; no ejercido** | Las 20 plantillas están `Activa v1` (incluida `NotaCreditoEmitida`), pero no se pudo emitir una nota de crédito/anulación aceptada (bloqueo Hacienda #73/#74), así que el evento no se disparó. |
| 24 | Depósito de caja confirmado (`DepositoConfirmado`) | **RESUELTO** | Confirmar `UAT-DEP-1128A` genera `DepositoConfirmado Instrumentos #2` contabilizado con `Dr 58 (1.1.2.1 BAC colones) / Cr 57`. "No confirmar" no genera evento. |
| 25 | Pre-cierre bloqueado | **Persiste (en esta BD)** | Existe `Cobro #13` (`2026-11-05`) sin contabilizar en `Integridad`; las 20 plantillas ya quedaron `Activa` en 0.3 y puesta en marcha en `2026-09-30`. |
| 26 | Póliza manual no inserta asiento por FK a evento | **RESUELTO** | Póliza manual `Dr 6.1.1.1 Salarios 100.000 / Cr 2.1.2.1 Salarios por pagar 100.000` (CostaPets, 28/11): "Póliza creada", aparece en `Bandeja -> Pólizas` ("2 línea(s) 100.000,00"). Una póliza descuadrada (100.000 vs 90.000) se rechaza con "La partida no cuadra: Débito 100.000,0000 vs Crédito 90.000,0000". La póliza contra cuenta de control (`1.1.4.1`) abre la compuerta "Confirmar contraseña / Esta acción de Contabilidad requiere reautenticación"; la clave interna se rechaza ("Contraseña incorrecta") porque pide la contraseña de la cuenta `darias`; **el caso con contraseña válida no se ejecutó** (credencial distinta a la autorizada). |

---

## 7. CONCILIACIÓN FINAL

**Conciliación contra el mayor, corte 28/11/2026** (`Contabilidad -> Conciliación contra el mayor`, Empresa 1, Emisor 1; la pantalla indica "3 diferencia(s) por resolver"):

| Comparación | Cuenta | Auxiliar | Mayor | Diferencia |
|---|---|---|---|---|
| Cuentas por cobrar | 1.1.4.1 | 9.230.590,55 | 0,00 | **9.230.590,55** |
| Cuentas por pagar (compras y gastos) | 2.1.1.1 | 33.956,50 | 98.526,16 | **−64.569,67** |
| Inventario disponible para la venta | 1.1.6.1 | 3.020.136,93 | 98.892,72 | **2.921.244,21** |

- **CxC:** el mayor está en cero porque las ventas del día no se contabilizan (facturas rechazadas por Hacienda: #73, #74) y no hay saldos iniciales cargados; el auxiliar (operativo) arrastra la cartera histórica de ₡9,2 M.
- **Inventario:** la diferencia es de ₡2,9 M; el auxiliar valora existencias a la fecha ("43 existencia(s) sin costo no entran en la valoración") y el mayor solo trae los movimientos contabilizados desde la puesta en marcha (sin saldos iniciales).
- **CxP:** el mayor es **mayor** que el auxiliar en ₡64.569,67; sin explicación aún (relacionado con #54, USD vs CRC, y con el abono en dólares #79).
- **No se concilian aún:** bancos, cajas y procesadores de pago ("Bancos, cajas y procesadores de pago todavía no se concilian contra el mayor en este reporte"). Mayor `1.1.1.2` (cuenta 57): ₡11.864,68 con todas las cajas cerradas, ver #72.
- **Balanza de comprobación al 28/11/2026: CUADRA** (débitos = créditos = ₡30.661.361,07). Saldos relevantes: `1.1.1.2 Caja cobro ruta 11.864,68`; `1.1.2.1 BAC colones 5.000,00`; **`1.1.2.2 BAC dólares −12.000,00` (saldo acreedor)**; `1.1.5.1 CxC empleados 0,00` (tras el castigo); `4.2.1.1 Sobrantes de caja 25.864,68`; `6.1.6.9 Faltantes de caja 9.000,00` (3.000 + castigo 6.000); `6.3.1.2 Diferencial cambiario 1.700,00`; `2.1.1.1 CxP proveedores 98.526,16`; `2.1.3.1 IVA devengado`: **no aparece** (no hay ventas contabilizadas, ver #74). El sobrante de `₡24.864,68` de `#72` forma parte de `4.2.1.1` (₡25.864,68 = ₡24.864,68 + ₡1.000 del cierre #10); es de un cierre de una sesión anterior.
- **BAC dólares en saldo negativo (₡−12.000):** viene del abono en dólares #79: se eligió la cuenta bancaria `784165 · COLON` pero la póliza acredita `1.1.2.2 BAC dólares`. Ver también #79.
- **Estados financieros al 28/11/2026 (Estado de resultados, Balance, Flujo, NIIF — coinciden entre sí):** Ingresos por ventas **0,00** y costo de ventas **0,00** (las ventas del día no llegan al libro: #73/#74/#69); Otros ingresos 35.636,90 (sobrantes de caja 25.864,68 + inventario 9.772,22); Gastos 127.055,66 (salarios 100.000, IVA no acreditable 8.855,67, merma 7.500, faltantes de caja 9.000, diferencial cambiario 1.700); **Utilidad neta −91.418,76**. Balance: activos 107.107,40 = pasivos 198.526,17 + patrimonio −91.418,76 (107.107,41; la pantalla dice "Cuadra" con 0,01 de redondeo, ver #84/#96). Flujo: efectivo final 4.864,68 = Caja 11.864,68 + BAC colones 5.000 + BAC dólares −12.000 (**cuadra con el balance**).
- **IVA vs 2.1.3.1:** no existe saldo en `2.1.3.1 IVA por pagar` (sin ventas contabilizadas, consistente con `IVA repercutido` = 0 aceptado y 10 comprobantes no aceptados con IVA 10.677,10). `1.1.7.1 IVA soportado` en el libro = 3.350,00 (solo la importación), mientras el reporte `IVA soportado` dice acreditable neto 1.302,50 (resta devoluciones de compra que el libro nunca registró, #48) y el estado de resultados lleva 8.855,67 a `6.1.6.12 IVA no acreditable` contra 4.400,50 "no acreditable" del reporte. No concilian (ver #88, #96).
- **Inventario:** Mayor 98.892,72 (= 1.1.6.1.1 1.600 + 1.1.6.1.4 97.292,72) contra valoración física 3.012.378,60 (Panel) / 2.983.931,38 (Reporte) / 3.020.136,93 (auxiliar): la brecha de ~₡2,9 M es el inventario inicial sin cargar (no hay `Saldos iniciales`). La simulación de **Reclasificación de inventario** propone mover ₡230.263,04 a Producto terminado y ₡−231.863,04 a Mercadería y avisa "El libro tiene 0,00 y el inventario físico suma 3.012.378,60; investíguela antes de ejecutar": **no se ejecutó** (ver #95).

---

## 8. MEJORAS PROPUESTAS

- **[Crítico — Contabilidad Compras / Devoluciones / Importaciones]** Corregir en prioridad 1: (a) compras de contado acreditando `2.1.1.1` (`#47`), (b) falta de evento contable en `Devoluciones compra` y su falso registro en `Documentos sin contabilizar` (`#48`), (c) contabilización de compras con MR `Rechazado` sin pasar por `Forzar` (`#50`), (d) crédito indebido a `2.1.1.1` por logística e IVA aduanal en `Importaciones` (`#53`), (e) redondeo consistente entre `Diario` y `Balanza` (`#47`) y (f) conciliadores de `Auxiliar CxP` (USD vs CRC, `#54`) y `Auxiliar Inventario` (sobrantes y anulaciones, `#55`).
- **[Alto — Documentos PDF y Reportes]** Corregir `CÓDIGO` con PK interno (`366`, `368`) y rótulo `"Cliente:"` en PDFs de Compra, Devolución y Orden de compra (`#49`, `#52`), corregir consulta vacía de `Vencimiento de lotes` (`#57`), separar monedas y excluir contado en `Cuentas por pagar` (`#51`), y corregir `Margen esperado = 0,00%` y CSV con comas decimales sin comillas en `Importaciones` (`#53`).
- **[Alto — Integridad de Datos / API]** Corregir los bugs de persistencia/baja en Maestros y Catálogos (`#32`–`#35`, `#38`–`#43`, `#59` imagen `Ver detalle` en `Inventarios`), resolver `#45` en `Configuración emisor` y suprimir toda excepción SQL/.NET cruda hacia el usuario.
- **[Alto — Operación/Contabilidad]** Verificar/automatizar la semilla o asistente de inicialización de libro para que no queden las 20 plantillas en `Borrador` sin advertencia bloqueante al entrar al módulo operativo.
- **[Medio — UX/Control]** Reemplazar inputs numéricos de llaves foráneas (`Denominaciones`, `Carta de exoneración`) por selectores con descripción, filtrar registros inactivos en combos (`#36`), confirmar todas las bajas y agregar botón/filtro para reactivar inactivos (`#31`).
- **[Medio — UX/Rendimiento]** Añadir spinner/skeleton visible en `AppSelectorLibroContable` y vistas con cargas >2 s (`Calendario hábil`, `Clientes`, `Usuarios`).
- **[Bajo — Cosmético]** Corregir `"Surcursales"`, `"Sub-Familiasde"`, `"Si, continuar"`, `"Cedula/Telefono/Direccion"` y decidir retiro o migración de las 2 rutas mockup (`Areas`, `Ubicaciones`).
- **[Decisión — Producto]** Retirar el **Módulo Inventario** (`/moduloInventario`, con su panel de Consulta Estados Albaranes e Inventario QR) del menú y de las rutas. Decisión del usuario el 28/11/2026 (16:28): no es funcional y debe salir. Antes de retirarlo, confirmar si las pantallas de inventario sueltas que dependen de él (`Inventarios`, `Toma física`, `Ajuste inventario`) siguen en el menú y si deben conservarse.
- **[Crítico — Entorno/Fiscal]** Habilitar un emisor de pruebas válido en el sandbox de Hacienda (firma del certificado = emisor, teléfono del receptor con formato válido) para poder certificar `VentaEmitida`, `CobroAplicado`, `NotaCreditoEmitida`, comisiones, liquidación de consignación e IVA repercutido (`#73`, `#74`). Sin esto la contabilidad de ventas no es certificable.
- **[Crítico — Cifras]** Unificar la fuente de ventas, IVA e inventario entre `Panel ejecutivo`, `Reportes`, `Inventario` y el mayor (`#88`), y corregir `Abono Pagar` (cuenta/moneda, refresco, doble envío; `#78`–`#80`), `Revaluación` (`#85`) y el pre-cierre (`#83`).
- **[Alto — Caja]** Registrar el asiento de ventas en efectivo al cobrar (`#67`, `#69`) y exigir el arqueo antes de cerrar con mensaje claro (`#68`).
- **[Medio — Contabilidad]** Reclasificación de inventario: mostrar errores en vez de simulaciones silenciosas (`#95`); estados financieros: presentar ingresos y tolerancia de cuadre explícita (`#96`); auditoría con IDs temporales negativos, hora UTC y tope 500 (`#89`); `Prorrata` > 30 s (`#90`); selectores de `Puesta en marcha` vacíos al navegar dentro de la app (`#94`).
- **[Medio — Consignación/Cobranza]** Consignación: la prefactura consume stock de inmediato y la valoración usa costo y no precio (`#87`); promesas de pago con validaciones silenciosas (`#92`).


---

## 9. DATOS DEJADOS EN EL ENTORNO

Registros creados durante la **Fase 1** con prefijo `UAT-*-1128*` (respetando todos los datos preexistentes):

- **Bancos:** `BCR UAT-CAT-1128A Crédito` (activo) con cuenta bancaria `CR-UAT-CRC-1128A` (`COLON`, `Ticofoodster MD S.R.L`).
- **Configuración de Plazos:** `UAT-PLAZO-1128A Días` (46 días, Consignación=Sí — deshabilitado/oculto tras prueba).
- **Denominaciones de Moneda:** `(1, 6, MONEDA)` (deshabilitada tras prueba).
- **Familias:** Sub-familia `UAT-SUBFAM-1128A` eliminada limpiamente; Familia `UAT-FAM-1128A` no creada por bug `#32`.
- **Formas de Pago:** `UAT-FP-1128A Crédito` (código `UATFP1128A`, Clasif. Efectivo — activa en Propiedades con `ACTIVA = false`, Orden `99`).
- **Impuestos:** `UAT-IMP-1128A Tasa` (`99/99`, 2 % — inactivo).
- **Presentaciones:** `110 | UAT-PRES-1128A | Unid` y duplicado `111 | UAT-PRES-1128A | Kg` (por bug `#34`).
- **Rutas:** `UAT-RUTA-1128A Región` (5 % agente / 4 % SAC, predeterminado `Luis Diego Mesen Aguilar`, activa).
- **Tarifas:** `UAT-TAR-1128A Catálogo` (orden 6 — inactiva).
- **Tipos de Bonificación:** `UAT-BON-1128A` eliminada limpiamente tras probar CRUD completo.
- **Tipos de Cobro:** `UAT-TCOB-1128A Créditos` (inactivo).
- **Tipos de Exoneración:** `98 | UAT-EXO-1128A` (activo).
- **Tipos de Factura:** `7 | UAT-TFAC-1128A Crédito` (inactivo).
- **Tipos de Identificación:** `UAT-TID-1128A Jurídica` (`98`, inactivo — sigue visible en combos por bug `#36`).
- **Parámetros:** Usuario `UAT-USR-1128A` (`Usuario UAT Edición`, `Activo = false`); Sucursal `UAT-SUC-1128A Edición` (`FE 002`); Serie Facturación `UAT-SER-1128A Suc2` (`00103`, Interna — editada); Serie Operativa `UAT-SO2` (`Trámite de cobro`, activa); Plantilla de Impresión `UAT-PLT-1128A` (A4, Serie `39`); Bodegas `UAT-BOD-1128A Depósito` (deshabilitada), `UAT-BOD-1128B` (CostaPets, activa) y `UAT-BOD-SUC2` (`UAT-SUC-1128A Edición`, activa); Caja `99` creada y quitada.
- **Clientes:**
  - `900011128` — `UAT-CLI-1128A Contado` (Contado, Cc `uat-cc1@example.com;uat-cc2@example.com`, `Bonificado = true`, `Varias sucursales` `UAT-SUC-A`, Ruta `UAT-RUTA-1128A Región`)
  - `900011129` — `UAT-CLI-1128B` (Crédito activado, límite ₡100.000, plazo 30 días, Ruta `UAT-RUTA-1128A Región`)
  - `900011130` — `UAT-CLI-1128C` (Jurídica, Contado, sin carta por rechazo Hacienda número documento)
  - `900011131` — `UAT-CLI-1128D` (DIMEX, creado 2 veces por falta de validación de duplicado: teléfonos `88882222` y `88883333`)
- **Proveedores:**
  - `3102991128` — `UAT-PROV-1128A CRC` (`176`, cuenta `CR-PROV-CRC-1128A` en `BCR UAT-CAT-1128A Crédito`, `COLON`, `2.1.1.1`)
  - `3102991129` — `UAT-PROV-1128B` (`177`, cuenta `CR-PROV-USD-1128B` en `BAC SJ`, `DOLAR`, `2.1.1.1`)
  - `3102991130` — `UAT-PROV-1128C CRC` (`178`)
  - `3102991131` — `UAT-PROV-1128D USD` (`179`)
- **Inventarios / Artículos:**
  - Alfanuméricos (no editables por bug `#41`): `UAT-REG-1128`, `UAT-ART-1128A..D` (`UAT-ART-1128D` Materia prima c/ lote `UAT-LOT-1128MP` en `UAT-BOD-1128B`), `UAT-SRV-1128`
  - Numéricos (editables): `200` (`UAT-ART-200 Bonificado Edit`, `Bonificado = true`, `Compra 10 lleva 1`, costo promedio actualizado `₡2.586,11`, 20 u totales), `201` (`UAT-ART-201 Regalo`), `202` (`UAT-ART-202 Por Peso Kg`, 5 u en `UAT-BOD-1128B`), `203` (`UAT-ART-203 Con Lote`, lote `UAT-LOT-1128C` vence `2027-12-31`), `204` (`UAT-ART-204 Servicio Vet`, `Servicio = true`, CABYS `8612900000300`)
- **Documentos Fase 2 creados:**
  - **Compras:** `Compras #3` (`UAT-CMP-1128A`, Contado fecha `2026-12-15`, `₡30.510`), `Compras #7` (`UAT-CMP-1128B`, Crédito `₡17.797,50`), `Compras #8` (`₡13.560`), `Compras #9` (`UAT-CMP-1128C`, `$56,50` anulada), `Compras #10` (`00100001010000011281`, `₡13.560`, MR `Rechazado`), `Compras #11` (`UAT-CMP-1128F`, `$56,50 @ 447,41`), `Compras #12` (`UAT-CMP-1128G`, Contado `₡6.780`).
  - **Devoluciones compra:** `DEV-1` (`-₡4.237,50` sobre `#7`), `DEV-2` (`-₡13.560,00` sobre `#8`).
  - **Orden de compra:** `Orden de compra N.º 2` (`UAT-PROV-1128A CRC`, `UAT-ART-200` × 5, `₡11.281,25`, `Entregado`).
  - **Importaciones:** `Importación #1` (`UAT-IMP-1128A`, `DUA-1128A`, `UAT-PROV-1128D USD` `$50 × 515`, `Cerrada`, costo nacionalizado `₡28.500` + IVA aduanal `₡3.350`, PDFs `uat-dua-1128a.pdf` y `uat-fac-ext-1128a.pdf`).
  - **Pretomas / Tomas físicas (`UAT-BOD-1128B`):** `Pretomas #10–#15` / `Tomas #2–#7` (`Toma #6` / `ANU-6` anulada).
  - **Traslado entre bodegas:** `Traslado #2` (`TRA-2`, `Zapote -> UAT-BOD-1128B`, `200` × 2, `₡5.172,22`).
- **Presupuestos y Correos (Fase 3 parcial):**
  - `Proforma #6`: `UAT-CLI-1128A Contado` (`900011128`), `UAT-PROF-1128A`, art `200` × 2 (`₡22.600,00`), estado actualizado a `Aceptada`.
  - `Envíos de correo`: `ORDEN-COMPRA-2` reencolado a `uat-reenvio@example.com` (`Pendiente 0/5`).
- **Contabilidad (0.3):**
  - Cuenta nueva en catálogo: `1.1.2.4 — BCR UAT colones` (Activo, Deudora, CRC, movimiento, efectivo, monetaria, padre `1.1.2`).
  - Mapeo `Cuentas por banco`: `BAC SJ -> 1.1.2.1 — BAC colones` y `BCR UAT-CAT-1128A Crédito -> 1.1.2.4 — BCR UAT colones`.
  - `20/20` plantillas simuladas y activadas (`v1 | Activa | 2026-11-01`).
  - `Fecha de puesta en marcha`: `2026-09-30`.

---

- **Caja (Fase 4):** aperturas `#15`–`#21` (cierres `#7`–`#11` y la `#20` cerrada; la `#21` queda **abierta**), pre-depósitos `#4` (₡15.000) y `#5` (₡5.000), depósitos `UAT-DEP-1128A` (confirmado, `DepositoConfirmado Instrumentos #2`) y `UAT-DEP-1128B` (`No confirmado`), castigo de la caja `#19` (faltante > tope), facturas `2`–`5` (`Rechazado`/`ErrorTecnico` por el sandbox de Hacienda) y preventa `#5`.
- **Compras/pagos:** abonos `UAT-ABONO-1128A/B` (colones y dólares) en `Abono Pagar`.
- **Consignación:** boletas `#6` (ingreso) y `#7` (salida), reposición de 3 u. en bodega central desde Zapote, conteo `#4` → prefactura/venta `#566` (#87).
- **Cobranza:** seguimiento `#6`, promesa de pago ₡50.000 e interacción registrada.
- **Comercial:** solicitud de faltante `UAT Shampoo avena 500ml`.
- **Contabilidad:** póliza manual de planilla `Dr 6.1.1.1 Salarios 100.000 / Cr …` (UAT); reclasificación **solo simulada** (no ejecutada); reproceso **simulado**.
- **No creado a propósito:** cierre mensual, cierre anual, revaluación ejecutada.

---

## 10. BLOQUEOS Y PENDIENTES

1. **Sandbox de Hacienda (#73/#74):** toda factura queda `Rechazado` (−60, el firmante no es el emisor) o `ErrorTecnico` (teléfono `00000000`). Bloquea: `VentaEmitida`, `CobroAplicado`, `NotaCreditoEmitida`, comisiones, liquidación de consignación, devoluciones de venta, IVA repercutido y el crédito/pronto pago de la Fase 3.
2. **Fase 2.1 `Importar XML`:** requiere cargar un archivo del equipo del usuario; no automatizable desde el navegador integrado. Traslado entre sucursales bloqueado por `#56`.
3. **Fase 7 Producción:** no se pudo producir por falta de lotes de insumos; Qvet sin peticiones pendientes de facturar.
4. **Fase 8:** póliza a una cuenta de control pide reautenticación con la contraseña de la cuenta (la clave interna no sirve ahí); no se ejecutó.
5. **Fase 10:** el pre-cierre queda bloqueado (`#83`, cobro `#13` del 05/11 sin contabilizar) y la revaluación falla (`#85`). **Cierre mensual y anual NO ejecutados**: requieren confirmación humana explícita.
6. **Fase 11 no ejecutado:** prueba de permisos con un rol restringido (se habría perdido la sesión de caja) y sucursal sin contabilidad.
7. **Decisión del usuario (28/11/2026, 16:28): Módulo Inventario fuera del producto.** El usuario indicó que `/moduloInventario` no es funcional y que debe salir. Queda documentado; no se modificó código ni menú durante la UAT. Pendiente: retirar la ruta y la entrada de menú (`MenuSeePos`), actualizar la matriz de permisos (código `MODULO_INVENTARIO.*`) y decidir el destino de las pantallas de inventario que dependen de él.
8. **Pendiente de limpieza opcional:** cerrar la apertura `#21` (arqueo + cierre) y anular los datos `UAT-*` si el entorno se reutiliza.
