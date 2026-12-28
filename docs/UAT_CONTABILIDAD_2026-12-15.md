# UAT módulo Contabilidad — staging.pos2650.com (2026-12-15)

Usuario: `darias` · Sucursal: Costa Pets · Navegador integrado, ancho 1600 px.
Alcance real: **recorrido parcial**. Se probó configuración, catálogo, períodos, bitácora y el render de las demás pantallas. **No** se generó ninguna póliza (requiere venta/compra/cobro de punta a punta), por lo que no se validó el cuadre de asientos, balanza, balance, estado de resultados ni conciliaciones con datos.

## Cambios que hice en staging (para que se sepa)
1. Creé el libro del emisor Ticofoodster MD S.R.L (no existía).
2. Cargué el catálogo inicial (149 cuentas; plantillas quedan en borrador).
3. Guardé las cuentas de uso sugeridas (retención, dólares, tránsito, comisiones).
4. Encendí la sucursal CostaPets (contabilidad efectiva: Activa).
5. Abrí el período 12/2026.

## Hallazgos

| # | Sev. | Pantalla | Hallazgo |
|---|------|----------|----------|
| C-1 | Alta | Menú | `darias` solo ve **Configuración emisor** dentro de Contabilidad. Las otras ~30 pantallas (Diario, Balanza, Cierre, Plantillas, Bitácora…) cargan escribiendo la URL. O faltan permisos `CONTABILIDAD.*` en la semilla de ese entorno, o las rutas no exigen permiso. Hay que confirmar cuál (ambas son fallas). |
| C-2 | Alta | Catálogo, Cierre, Configuración emisor | Después de una acción exitosa la pantalla **no se refresca**: tras cargar 149 cuentas sigue diciendo "Este libro todavía no tiene cuentas"; tras abrir 12/2026 sigue "No hay períodos" y el selector vacío; tras encender la sucursal sigue "Apagada/Inactiva". Solo al recargar aparece el estado real. Induce a repetir la acción. |
| C-3 | Media | Varias | Al entrar, los selectores Empresa/Emisor muestran la única opción pero el estado interno es "Seleccione…", y la pantalla pide seleccionar. Con un solo valor posible debería autoseleccionarse. (Por confirmar si es la pantalla o artefacto del navegador integrado.) |
| C-4 | Media | Todas | En ancho 1024 px todas las pantallas contables muestran "Pantalla de escritorio… ábrala desde un equipo de escritorio" y el menú oculta Contabilidad/Parámetros. Umbral alto para laptops con zoom. |
| C-5 | Baja | Puesta en marcha | Muestra "Estado del libro: Oficial" cuando la sucursal estaba apagada y sin libro; el estado no refleja que la contabilidad no estaba operando. |
| C-6 | Info | Staging | El entorno llegó sin libro, catálogo ni períodos: cualquier prueba contable exige este arranque previo (ver plan). |

## Pruebas que pasaron
- Abrir período duplicado 12/2026: rechazado con mensaje claro ("Ya existe el período 12/2026 para este libro").
- Cuentas de uso: el catálogo propone códigos por defecto y se guardan.
- Bitácora: registra los 3 eventos (Activar configuración, Crear catálogo inicial, Crear período) con usuario y hora; sin errores de "AuditLog".
- Tipos de cambio: muestra el del día desde Hacienda (compra 438,78 / venta 445,11).
- Aprobaciones, Bandeja, Reproceso, Revaluación, Saldos iniciales, Auxiliares: cargan sin error (vacías).

## No probado (pendiente)
Pólizas desde venta/compra/cobro/depósito/devolución, activación de plantillas y vigencia, Diario/Mayor/Balanza/Balance/Resultados/Flujo con datos, cierre de período y anual, saldos iniciales (carga CSV), revaluación con saldos en USD, conciliaciones (mayor vs auxiliares), diferencias de caja, procesadores de pago, deducibilidad, dimensiones, reclasificación de inventario, aprobaciones (maker-checker).

## Plan de ataque
1. **C-1 (1 día):** revisar semilla de seguridad en staging (`CONTABILIDAD.*` para el perfil de darias) y que cada `@page` contable lleve `ExigePermiso`/`Codigo`; prueba automática que lo verifique.
2. **C-2 (1–2 días):** tras cada acción llamar a la recarga de datos (catálogo, períodos, estado del emisor); prueba bUnit por pantalla.
3. **C-3/C-4 (0,5 día):** autoseleccionar cuando hay una sola opción; bajar el umbral de "pantalla de escritorio".
4. **C-5:** derivar el estado de Puesta en marcha de la configuración efectiva.
5. **Segunda ronda UAT (2 días):** con catálogo y período ya abiertos: activar plantillas, facturar contado/crédito, cobrar, comprar, depositar, devolver; validar cada póliza (cuadre, período, vigencia), reportes contra auxiliares, cierre de período, revaluación, saldos iniciales.
6. Documentar el arranque de un entorno nuevo (libro → catálogo → cuentas de uso → encender sucursal → abrir período → activar plantillas).

---

# Segunda ronda — pólizas con datos (2026-12-15)

## Qué se ejecutó
1. Plantilla **VentaEmitida** v1 simulada (venta 100 + IVA 13, costo 60) → "Cuadra" → **activada** (vigencia 2026-12-01).
2. Apertura de caja: ya existía la apertura #7 de darias (la pantalla lo detecta y lo informa).
3. Facturación de contado: **sí se pudo emitir** (ver ronda 4), pero Hacienda la rechaza (C-23).
4. **Compra #32** de contado a Agroveterinaria La Finca (artículo 002, 1 × 1.502,41 + IVA 13 % = 1.697,72, efectivo, bodega Zapote). Quedó el evento `CompraRegistrada` en **Error** porque la plantilla estaba en borrador (control correcto); se simuló y activó la plantilla, se pulsó **Reintentar** y pasó a **Contabilizado** en menos de 15 s.
5. Diario, Balanza y Balance general al 15/12/2026.

## Resultado contable
| Cuenta | Débito | Crédito |
|---|---|---|
| 1.1.6.1.4 Mercadería | 1.502,41 | |
| 6.1.6.12 IVA soportado **no acreditable** | 195,31 | |
| 2.1.1.1 CxP proveedores | 1.697,72 | 1.697,72 |
| 1.1.1.2 Caja cobro ruta | | 1.697,72 |
| **Total** | **3.395,44** | **3.395,44** |

Diario, Balanza y Balance general **cuadran** y son coherentes entre sí (Activos −195,31 = Patrimonio −195,31).

## Hallazgos nuevos
| # | Sev. | Hallazgo |
|---|------|----------|
| C-7 | ~~Alta~~ **RETRACTADO** | Hallazgo original ("facturación inutilizable") fue un error de la prueba: la pantalla exige primero la clave interna y elegir bodega; después Empresa, Serie y Actividad sí cargan. Reemplazado por C-23 y C-24. |
| C-8 | Media | **IVA de la compra va 100 % a "no acreditable"** (gasto 6.1.6.12) y no a IVA soportado 1.1.7.1. Resultado: utilidad del ejercicio −195,31 y activo total menor al esperado. Validar con contabilidad si la prorrata/acreditabilidad está bien configurada o si es un defecto del cálculo. |
| C-9 | Media | **Caja cobro ruta con saldo negativo (−1.697,72):** la compra de contado salió de la caja pero el fondo de la apertura #7 nunca se contabilizó (plantilla AperturaCaja sigue en borrador). Las plantillas de caja deben activarse juntas, o el sistema debe advertirlo. |
| C-10 | Media | **Diario ilegible:** las líneas muestran el id de cuenta (149, 77, 125, 57) en vez de código y nombre; la columna Origen sale como "#" vacío; no hay número de póliza. |
| C-11 | Baja | **Formato numérico inconsistente:** Diario y Balanza usan espacio como separador de miles (`1 697,72`); Compras y Plantillas usan punto (`1.697,72`). |
| C-12 | Baja | **Simular plantilla exige JSON a mano** sin ejemplo, y activar es imposible sin simular. Se necesita un payload de muestra autogenerado por evento. |
| C-13 | Baja | Registrar compra no muestra mensaje de éxito visible (el formulario se limpia y nada más); no dice el número de compra ni el estado contable. |
| C-14 | Info | Compra: al elegir bodega/forma de pago por teclado no cambia el valor (solo ratón/JS); verificar accesibilidad por teclado en selectores. |

## Pasó
- Control de activación: no deja activar una plantilla sin simularla antes con un caso que cuadre.
- Evento sin plantilla vigente → "Error — requiere acción", con Reintentar / Regenerar / No aplica; tras activar, Reintentar lo contabiliza solo.
- Póliza de compra balanceada, con vigencia desde 2026-12-01 y sucursal 3 en cada línea.
- Balanza, Balance general y Diario consistentes entre sí.
- Clave interna de venta/compra/apertura se valida con el usuario de prueba.

## Cambios dejados en staging en esta ronda
Plantillas **VentaEmitida** y **CompraRegistrada** activas; compra **#32** registrada (inventario del art. 002 +1 en Zapote) y su póliza. Ninguna venta ni cobro.

## Aún sin probar
Anulación de compra (reverso de póliza), cierre de período, saldos iniciales, revaluación USD, conciliación mayor vs auxiliares, plantillas de caja/depósito/diferencia, devolución de compra, estado de resultados con ingresos, flujo de efectivo, aprobaciones.

## Plan actualizado
1. **Entorno (C-23, 0,5 día):** corregir el ErrorTecnico de emisión electrónica del emisor Ticofoodster en staging y repetir venta/cobro/nota de crédito/depósito/cierre de caja.
2. **C-8 (1 día):** revisar con contabilidad el tratamiento del IVA de compras; si es defecto, corregir el cálculo de acreditable/proporcional.
3. **C-9 (0,5 día):** activar AperturaCaja y las de caja en bloque; o aviso al contabilizar contra caja sin fondo.
4. **C-10/C-11/C-12/C-13 (1–2 días):** Diario con código+nombre y origen enlazado, formato es-CR único, payload de muestra al simular, mensaje de éxito en compra.
5. Tercera ronda: anulación de compra, cierre de período, saldos iniciales, revaluación, conciliaciones.

---

# Tercera ronda — anulación, conciliación, saldos iniciales, revaluación, cierre (2026-12-15)

## Resultados
| Prueba | Resultado |
|---|---|
| Anular compra #32 (contado) | **Rechazada correctamente**: "Es una compra de contado, ya pagada: use una devolución de compra." La regla (solo crédito sin pagos, período abierto) está en el texto del modal. **No se probó el reverso de póliza** (exige una compra a crédito; ver plan). |
| Conciliación contra el mayor al 15/12 | Detecta 3 diferencias: CxC 2.687.193,92 (mayor 0), CxP 1.321.118,64 (mayor 0), Inventario 7.194.240,34 vs 1.502,41. Confirma que **faltan saldos iniciales**. Avisa 39 existencias sin costo. Cada línea ofrece "Aceptar con motivo". |
| Comparación paralela de saldos iniciales | Funciona: marca diferencias por cuenta (incluida una cuenta inventada 9.9.9.9). La cuenta que coincide (1.1.6.1.4) no aparece. La carga CSV/Excel no se pudo ejercitar (el navegador integrado no sube archivos). |
| Revaluación USD (simular) | Bloquea con mensaje claro: falta tipo de cambio de venta al cierre (30/11 y 31/12; solo existe el del 15/12 y la búsqueda hacia atrás es de 10 días). No se pudo simular con saldos USD. |
| Pre-cierre 12/2026 | **Bloquea correctamente**: 0 eventos bloqueantes, 4 diferencias de conciliación, 124 documentos del período sin evento contable. |
| Reproceso (simular) | Solo lista el evento de la compra #32 ("Igual"); reproduce la misma póliza. |

## Hallazgos nuevos
| # | Sev. | Hallazgo |
|---|------|----------|
| C-15 | Media | **Fecha sin cultura:** el buscador de compras muestra `12/15/2026 12:00:00 AM` (en-US con hora). Debe ser `15/12/2026`. |
| C-16 | Media | **Tercer formato de números:** el pre-cierre usa `2,687,193.92` (en-US); Diario/Balanza `1 697,72`; Compras `1.697,72`. Unificar a es-CR en todo el módulo. |
| C-17 | Alta | **Pre-cierre sin salida:** dice "124 documentos debieron contabilizarse y no tienen evento: revíselos en Reproceso", pero Reproceso solo lista eventos existentes; esos 124 documentos (previos al encendido de la sucursal el 15/12) no se pueden regularizar desde ahí. El período 12/2026 no se puede cerrar. Falta un camino (generar eventos retroactivos, o excluir lo anterior a la fecha de encendido con aceptación documentada). |
| C-18 | Baja | El pre-cierre habla de "4 diferencias" pero detalla 3 (la conciliación también da 3); el cuarto conteo parece incluir los 124 documentos. |
| C-19 | Baja | Reabrir una compra muestra la unidad como "—" (al crearla mostraba GRAMOS). |
| C-20 | Baja | Revaluación abre por defecto en el mes anterior y la búsqueda de tasa solo mira 10 días atrás: en entornos nuevos, o tras un fin de semana largo, falla sin remedio salvo cargar la tasa a mano. |
| C-21 | Info | La conciliación admite "Aceptar con motivo" sobre diferencias de millones; verificar que exija rol/aprobación (Aprobaciones) y deje bitácora. |
| C-22 | Info | Bancos, cajas y procesadores no se concilian contra el mayor (lo dice la propia pantalla): hueco de control para la certificación. |

## Pasó
- Reglas de anulación aplicadas en servidor con mensaje accionable.
- Conciliación y pre-cierre coherentes entre sí y con los auxiliares.
- Comparación paralela útil para validar saldos iniciales antes de cargarlos.
- Pre-cierre impide cerrar con diferencias y con documentos sin contabilizar.

## Estado global tras tres rondas
Sin fallas de cuadre en lo probado (póliza, Diario, Balanza, Balance). Las fallas son de **flujo** (C-1, C-2, C-17), de **datos/entorno** (C-7, saldos iniciales, C-9), de **criterio contable por confirmar** (C-8) y de **presentación** (C-10, C-11, C-15, C-16). Veredicto: **NO CERTIFICABLE todavía** para el módulo contable en staging.

## Plan de ataque consolidado
1. **Bloqueantes (semana 1):** C-1 permisos/menú; C-2 refresco tras acciones; C-17 salida del pre-cierre para documentos previos al encendido; C-23 emisión electrónica en ErrorTecnico.
2. **Criterio contable (semana 1, con contabilidad):** C-8 IVA acreditable; C-9 activar plantillas de caja en bloque; cargar saldos iniciales y repetir conciliación hasta diferencia 0.
3. **Presentación (semana 2):** C-10, C-11/C-16, C-15, C-12, C-13, C-19.
4. **Ronda 4 (con entorno listo):** venta contado/crédito, cobro, nota de crédito, depósito, cierre de caja, compra a crédito + anulación con reverso, devolución de compra, revaluación con saldos USD, cierre real de 12/2026 y reapertura, estado de resultados y flujo de efectivo con datos, aprobaciones, carga de saldos iniciales por CSV.
5. Pruebas automáticas nuevas: permisos por pantalla contable, refresco tras acción, formato es-CR en todo el módulo.


## Ronda 4 — Ventas (factura de contado)

Flujo: Facturación (clave interna, bodega Zapote, serie, art. 002 ×1, lote) → Guardar preventa → Cobrar (EFECTIVO 2.425,32) → Bandeja de documentos.

| Resultado | Detalle |
|---|---|
| PASS | Preventa guardada y cobro generado; con serie Ferias (#1) y Contado (#8). |
| PASS | "Estatus contable" del documento explica: sin aceptación de Hacienda no genera póliza. Control correcto. |
| NO PROBADO | VentaEmitida/CobroAplicado y nota de crédito: ambas facturas quedan en **ErrorTecnico**; sin aceptación no hay evento contable. |

| ID | Severidad | Hallazgo |
|---|---|---|
| C-23 | Alta (entorno) | Facturas #1 (Ferias) y #8 (Contado) del emisor Ticofoodster quedan en ErrorTecnico; "Reintentar emisión" reencola pero vuelve a ErrorTecnico; "Ver respuesta Hacienda" devuelve 404 crudo del API. Bloquea probar ventas, cobros y notas de crédito contablemente. |
| C-24 | Media | Mensaje al guardar preventa dice "Documento # —" sin número; el botón "Cobrar" de Cobrar queda fuera de la vista (hay que bajar el scroll). |
| C-25 | Baja | Existencia del art. 002 inconsistente entre pantallas (Compra muestra 99, búsqueda de Facturación muestra 0/1); revisar si es por lote. |
| C-26 | Info | Un 404 técnico del API se muestra tal cual al usuario ("The API respondió 404: {type…}"). |

Siguiente paso: diagnosticar ErrorTecnico (respuesta de Hacienda/certificado del emisor) antes de repetir la prueba de venta y nota de crédito. Período 12/2026 sigue abierto.

## Correcciones aplicadas (2026-12-15)
- **C-17 (reclasificado a Media):** la salida sí existe: Bandeja → Integridad → Regularizar (requiere permiso de edición en Reproceso). El defecto era que el mensaje del pre-cierre mandaba a Reproceso. Corregido el mensaje (API, `CloseService.cs`) y agregado un botón a la Bandeja en `Cierre.razor`.
- **C-2 (parcial, sin verificar en staging):** en Catálogo de cuentas se recarga antes del aviso "Catálogo cargado" (el aviso espera el clic); en Configuración emisor se recarga y repinta antes del aviso "Listo".
- **C-1:** sin cambio. Ocultar el resto de Contabilidad con la sucursal apagada es por diseño; queda pendiente decidir si las pantallas deben bloquearse por URL.

## Verificación en staging tras el despliegue (2026-12-15)
- **Menú:** 7 grupos y 30 opciones correctos (Arranque, Catálogos y parámetros, Operación diaria, Libros y auxiliares, Cierre del período, Estados financieros, Control interno).
- **C-17:** el pre-cierre muestra el mensaje nuevo y el botón a Bandeja → Integridad. Se ejecutó **Regularizar 77**: se crearon los eventos retroactivos (ventas, compras y notas de crédito del 1 al 15/12) y el worker generó pólizas de 5 líneas.
- **C-2:** sin verificar (exige apagar/encender la sucursal).

### Hallazgo nuevo derivado de regularizar
| ID | Severidad | Hallazgo |
|---|---|---|
| C-27 | **Alta (bloquea el cierre)** | Tras regularizar, **19 eventos VentaEmitida** (ventas #395–#470, 12 al 14/12) quedan en *Error de configuración: "La partida no cuadra: Débito 58,796.7071 vs Crédito 59,075.7…"*. El crédito excede al débito entre ~0,01 y ~1.953 por documento (p. ej. #470: 278,99 ≈ IVA 13 % de 2.146,30). Los importes del asiento llevan **4 decimales sin redondear**. Hipótesis: IVA de líneas bonificadas o de descuento que el emisor absorbe se acredita sin su débito contrapartida, o falta redondeo a 2 decimales en el payload (`PayloadsVentaContable`). Pre-cierre: 36 eventos bloqueantes, 17 sin procesar, 47 documentos sin evento (cobros/depósitos/etc. que se resuelven en su pantalla). |
| C-28 | Info | Con las pólizas retroactivas el mayor de inventario queda en −48.824,80 (costo de ventas sin saldo inicial de inventario): confirma que faltan saldos iniciales. |

### Diagnóstico de C-27 (investigación en código, sin cambios aplicados)
**Causa raíz:** el IVA de las líneas bonificadas. `CalculoDocumento.LineaBonificada` (Web) deja la línea con SubTotal 0 y Total 0, pero con `MontoImpuesto` > 0 (el IVA del artículo regalado, que asume el emisor por regla de Hacienda). `Facturacion.razor` suma ese impuesto en `ImpVenta` del encabezado, mientras `Total` no lo incluye. La plantilla VentaEmitida (`CatalogoInicialTicoFoodster.cs`) es:
- Débito: Total + Descuento + Costo
- Crédito: SubTotalGravado + SubTotalExento + ImpVenta + Inventario

Cuadra solo si `Total + Descuento = SubTotal + ImpVenta`. Con bonificación, `ImpVenta` excede al IVA cobrado en el IVA del regalo ⇒ **crédito > débito exactamente por ese IVA** (p. ej. #470: 278,99 ≈ 13 % de 2.146,30). No hay ninguna variable ni línea de "IVA asumido" en el motor contable (el término no existe en `Class/Contabilidad`).

**Contablemente:** el IVA del regalo sí es un pasivo con Hacienda (IVA devengado correcto) y su contrapartida es un **gasto del emisor**, hoy sin cuenta ni línea.

**Causa secundaria (#459, −0,0104):** el payload usa `float` del DTO (`venta.Total`, etc.) y el asiento queda con 4 decimales; sin redondeo a 2 decimales, el residuo de punto flotante rompe el cuadre por centésimas.

**Propuesta (requiere decisión de contabilidad sobre la cuenta):**
1. En `PayloadsVentaContable.VentaEmitida` (y el equivalente de `VentasManager.cs:96` y de la nota de crédito) calcular `ImpuestoAsumido = max(0, SubTotal − Descuento + ImpVenta − Total)` y redondear todos los importes a 2 decimales.
2. Agregar a las plantillas VentaEmitida y NotaCreditoEmitida una línea Débito "Gasto por IVA de bonificaciones" (cuenta a definir, p. ej. en 6.1.x) con `ImpuestoAsumido`.
3. Reencolar los 19 eventos (Reintentar) y confirmar que cuadran; añadir prueba de humo con venta bonificada y con descuento.
4. Revisar si los eventos ya contabilizados antes de este cambio tienen el mismo defecto silencioso (no: el motor rechaza partidas descuadradas).

### C-27 — corrección aplicada en código (sin desplegar)
- Cuenta nueva **6.2.3.5 «IVA asumido en bonificaciones»** en el catálogo inicial.
- Líneas nuevas (orden 10) en **VentaEmitida** (débito) y **NotaCreditoEmitida** (crédito) con la variable `ImpuestoAsumido`.
- `GeneralLedgerService.AplanarPayload` deduce `ImpuestoAsumido = max(0, SubTotal − Descuento + ImpVenta − Total)` (si > 0,01) y redondea los importes del documento a 2 decimales (causa secundaria #459). Es central: los eventos ya registrados no necesitan regenerarse.
- Pruebas nuevas `IvaAsumidoBonificacionTests`; suite completa 2466 verdes.
- **Para activarlo en staging:** desplegar el API → Catálogo cuentas → «Sincronizar» (crea 6.2.3.5 y un borrador nuevo de VentaEmitida y NotaCreditoEmitida) → Plantillas: simular y activar ambas → Bandeja: reintentar los 19 eventos.
- Pendiente de contabilidad: confirmar si 6.2.3.5 es deducible (hoy la cuenta nace deducible).
