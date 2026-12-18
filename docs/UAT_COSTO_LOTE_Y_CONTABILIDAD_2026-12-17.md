# UAT staging — Costo por lote, producción y Contabilidad (2026-12-17)

Entorno: https://staging.pos2650.com · usuario `darias` · sucursal **Costa Pets** · viewport 1600x1000.
Alcance: solo pruebas desde el navegador; no se modificó código. Datos creados con prefijo `UAT-261217-`.
Resultado: OK / FALLA / BLOQUEADO / NO PROBADO.

## A. Costo por lote, gastos, producción y margen

| ID | Resultado | Observación |
|----|-----------|-------------|
| A1 ficha gasto | OK con observaciones | "Es gasto" deshabilita Maneja lotes/Servicio/Bonificado; Precios solo pide Impuesto; en edición se ocultan Lotes/Existencias/Movimientos. Facturar el gasto se rechaza: «UAT Flete de compra» es un gasto… y no se puede facturar. **Falla menor:** en edición, la casilla Fórmula/receta sigue activa (F-08). El gasto aparece en el buscador de Facturación (se rechaza al elegirlo). |
| A2 artículos | OK | Creados FLETE, CARNE, POLLO, CERDO (lote) y MEZCLA (producto terminado con fórmula 0,5 carne / 0,3 pollo / 0,2 cerdo). La fórmula solo admite tipo Materia prima: hubo que cambiar los 3 insumos de tipo Normal a Materia prima. |
| A3 compra con flete | OK | Compra 33 (factura UAT-261217-001, crédito): reparto del gasto 16,67/16,67/16,66 → costo lote 3,1667 / 2,8335 / 3,5553, origen "Compra". Ficha Costo base sigue en 3. CxP = 542,40 (Reporte Cuentas por pagar). Asiento: Dr Mercadería 480,00, Dr IVA soportado no acreditable 62,40, Cr CxP 542,40. |
| A4 Cambiar costo | OK | Costo 0 → «debe ser mayor a cero»; sin motivo → «Indique el motivo»; con motivo cambia a origen "Manual" y registra Historial (3 entradas). darias ve "Cambiar costo" (equivale a Super Administración). |
| A5 Calculadora | OK con observaciones | Etiqueta «Lote X · existencia N · costo C»; totales exactos por lote; costo total 31,44, 3,14 por unidad; convertir crea lote origen "Producción", Costo base 3,14, precio A sin cambio (10, margen 68,6 %). Lote sin costo bloquea: «El lote 001 de «Conejo Entero» no tiene costo…». Anular devuelve insumos y retira el terminado. **Fallas:** preview/confirmación dicen 3,46 pero la Bitácora guarda 3,25 con merma (F-06); etiqueta «costo sin costo» (F-10). B4 insumo inactivo: BLOQUEADO (no existe pantalla para inactivar artículos). |
| A6 reporte margen | OK | Resumen: 1 producción, costo 3,14, margen A 68,6 %. Historial con costo/precio/margen; "Incluir anuladas" muestra #64 Anulada 67,5 %. CSV: NO PROBADO (descarga requiere autorización). |
| A7 reportes | OK con observaciones | Gastos: flete 56,50 una sola vez. Ventas vs. compras: 17/12 compras 430,00 (neto de IVA y sin flete). Compras: monto 485,90 "sin 56,50 de gastos". **Fallas:** el saldo pendiente de Compras (485,90) difiere del real de CxP (542,40) (F-07); "Comprado" del Panel ejecutivo (1.712.531,50) incluye compras canceladas y no concuerda con Ventas vs. compras (1.435.774,91) (F-09). |

## B. Mejoras anteriores

| ID | Resultado | Observación |
|----|-----------|-------------|
| B1 Importaciones | BLOQUEADO parcial | Pantalla y formulario existen (DUA/DELIMP opcional, "Importar desde PDF", TC DUA). No había PDF real de DUA/DELIMP para subir, por lo que lectura de PDF, flete/seguro como costos y anulación liberando DUA no se ejecutaron. Manual/video no localizado en la pantalla. |
| B2 Bandeja documentos | OK | Filtro «Consecutivo» presente; 1536 devuelve solo ese; 8 devuelve los 3 documentos con consecutivo 8 de distintas series. |
| B3 Consulta depósitos | OK parcial | "Confirmar depósito" exige número del banco (botón deshabilitado vacío) y fecha; muestra PDF de recibo y tiquete. No se pidió clave interna al abrir (sesión ya activada, no verificado). No se confirmaron depósitos (son de otros usuarios). Descarga de PDF: NO PROBADO. |
| B4 insumo inactivo | BLOQUEADO | No hay forma de inactivar artículos en el sitio nuevo. |
| B5 permiso margen | OK | darias ve "Margen de artículos producidos" en Módulo Reportes. |

## C. Contabilidad

darias ve los 7 grupos y las 29 pantallas del menú (Arranque 3, Catálogos 5, Operación diaria 4, Libros 4, Cierre 7, Estados 5, Control interno 2).

| ID | Resultado | Observación |
|----|-----------|-------------|
| C1 Configuración emisor / Puesta en marcha | OK | Emisor Ticofoodster MD S.R.L, sucursal Costa Pets encendida, libro oficial. |
| C2 Saldos iniciales | FALLA (pendiente C-28) | "Todavía no hay cargas": causa de las diferencias de conciliación. |
| C3 Catálogo, dimensiones, plantillas, procesadores, tipos de cambio | OK con observación | Catálogo y TC (Hacienda 17/12) cargados; dimensiones vacías; plantillas muestran leyenda "Borrador: revísela y actívela". `ProduccionCerrada` sin versión vigente (F-01). Crear/editar cuenta UAT: NO PROBADO. |
| C4 Bandeja | FALLA | CompraRegistrada #33 Contabilizada. ProduccionCerrada #63/#64 en Error ("no tiene una versión vigente"). VentaEmitida con "La partida no cuadra" siguen en error (C-27 pendiente de desplegar/activar). |
| C5 Póliza manual | OK | Descuadrada (100/90) rechazada: «La partida no cuadra». Cuadrada 100/100 (Caja chica / BAC colones) creada: «Póliza creada». |
| C6 Mayor/Auxiliares/Conciliación | FALLA | Corte 30/11: mayor 0 vs auxiliar CxC 6.189.588,90, CxP 889.967,26, inventario 7.264.231,44. Auxiliar CxP 4 diferencias; CxC 80 diferencias; inventario 0 (41 existencias sin costo excluidas). |
| C7 Revaluación, reclasificación, diferencias de caja, deducibilidad | OK / observación | Pantallas cargan sin datos. Deducibilidad no lista el IVA no acreditable 6.1.6.12 (F-12). |
| C8 Cierre y cierre anual | OK | Pre-cierre bloquea: 27 eventos en error, 47 documentos sin evento, 92 diferencias; enlace a Bandeja → Integridad. No se cerró nada. Cierre anual: solo revisión de pantalla. |
| C9 Estados financieros | OK con observación | Balanza débitos = créditos = 3.233.679,24. Balance: Activos 886.617,37 = Pasivos 589.584,88 + Patrimonio 297.032,49. Utilidad 297.032,49 coincide en Resultados, Balance y NIIF. Flujo −245.961,27 coherente con cajas. Saldos negativos: Caja cobro ruta −245.961,27, Producto terminado −859.581,08, Mercadería −49.257,59 (F-05). |
| C10 Control interno | FALLA | Aprobaciones: solo Reabrir período/Cerrar año/Ajustar período anterior; sin roles asignados; no cubre pólizas manuales (F-04). Bitácora no registra la creación de la póliza manual (F-03). |
| C11 Venta contado/crédito/cobro | BLOQUEADO | No se emitió: el cliente de contado trae un correo real de tercero y las facturas previas terminaron en ErrorTecnico de Hacienda. |
| C12 Coherencia A↔C | FALLA parcial | La compra con flete se refleja bien en inventario (480,00 = suma de costos de lote), pero las producciones no generan asiento (F-01). |

## Fallas priorizadas

| # | Severidad | Falla | Reproducción |
|---|-----------|-------|--------------|
| F-01 | Alta | Producción no se contabiliza: `ProduccionCerrada` sin plantilla vigente; #63/#64 en Error. | Producción → Calculadora → convertir; Contabilidad → Bandeja. Sincronizar catálogo y activar plantilla. |
| F-02 | Alta | Saldos iniciales no cargados; conciliación con diferencias totales y saldos negativos (C-28). | Contabilidad → Conciliación contra el mayor, corte 30/11. |
| F-03 | Alta | Bitácora no registra la creación de pólizas manuales. | Crear póliza en Bandeja → Pólizas; revisar Bitácora (último registro 03:35). |
| F-04 | Media | Pólizas manuales sin flujo de aprobación; sin roles. | Contabilidad → Aprobaciones. |
| F-05 | Media | Saldos negativos de activos (cajas, producto terminado, mercadería). | Balanza/Balance al 17/12. |
| F-06 | Media | Costo por unidad con merma: preview 3,46 vs Bitácora 3,25 sin explicación. | Producir 10 con merma 1; comparar confirmación y Bitácora. |
| F-07 | Media | Reporte Compras: saldo pendiente excluye el gasto (485,90 vs 542,40). | Reportes → Compras y devoluciones, factura UAT-261217-001. |
| F-08 | Baja | Gasto en edición conserva casilla Fórmula/receta activa. | Editar UAT-261217-FLETE. |
| F-09 | Baja | "Compras" distintas entre Panel ejecutivo y Ventas vs. compras (incluye canceladas). | Comparar ambos reportes. |
| F-10 | Baja | Etiqueta de lote "costo sin costo". | Calculadora con lote 001. |
| F-11 | Baja | Buscar por código con guiones (`UAT-261217-CARNE`) no encuentra en el selector de Compra. | Compra → Buscar artículo. |
| F-12 | Baja | Deducibilidad no muestra IVA no acreditable. | Contabilidad → Deducibilidad 01–17/12. |
| F-13 | Baja | "Aceptar" de un diálogo de error cierra también el formulario. | Póliza manual descuadrada; artículo sin impuesto. |

## NO DESPLEGADO / SIN PERMISO / NO PROBADO
- Inactivar artículos (para B4): no existe en el sitio nuevo.
- Importaciones: lectura de PDF DUA/DELIMP, flete/seguro como costos, anulación con DUA — sin PDF de prueba.
- CSV de margen y PDF de depósitos: descargas no autorizadas.
- Venta de contado/crédito, cobro, nota de crédito: no emitidas (correo de tercero; Hacienda staging con ErrorTecnico).
- Alta/edición de cuenta contable, Regenerar de eventos, flujo de aprobación de asiento: no ejecutados.

## Datos UAT creados (para limpieza)
- Artículos: UAT-261217-FLETE, -CARNE, -POLLO, -CERDO, -MEZCLA.
- Compra 33 (factura UAT-261217-001, ISEMMA PARTNERS SRL, crédito, ₡542,40) con lotes UATC1, UATP1, UATK1 (cambio manual de costo en UATC1 y restaurado a 3,1667).
- Producciones #63 (lote UATM1, activa) y #64 (lote UATM2, anulada). Existencias actuales: carne 95, pollo 17, cerdo 28, mezcla 10.
- Póliza manual cuadrada «UAT-261217 póliza manual cuadrada» (Dr Caja chica 100 / Cr BAC colones 100) — reversar desde Bandeja → Pólizas.

## Resumen
1. Costo por lote, reparto de flete, producción con lotes, margen y reportes funcionan y cuadran.
2. Bloqueantes de contabilidad: producción sin plantilla activa, saldos iniciales ausentes y VentaEmitida de C-27 aún en error.
3. Controles internos débiles: Bitácora omite pólizas manuales y no hay aprobaciones para ellas.
4. Quedaron sin probar: importaciones con PDF, ventas/cobros y descargas.
5. Recomendación: liberar costo por lote/producción/reportes; condicionar la liberación contable a F-01, F-02, F-03 y activar C-27.

## Decisiones del negocio (2026-12-18)
- **F-04 cerrada:** las pólizas manuales NO pasan por aprobación. Se queda el modo actual; solo falta asignar el Autorizador (dueño) en Roles y modo si se quiere usar Aprobaciones para reabrir períodos y cierre anual.
- **Flete en inventario:** se mantiene dentro del inventario del mayor (480,00) aunque la ficha lo excluya (430,00). No es falla; el auxiliar a costo de lote cuadra con el mayor.
- **Saldos iniciales (F-02 / C-28):** los carga el usuario; la fecha de corte la define él al cargarlos.

## Seguimiento de fallas menores (2026-12-18)
| # | Resultado |
|---|-----------|
| F-08 | Parcialmente falso positivo: la casilla activa era "Solo con receta" (medicamentos), no la fórmula de producción (que sí se oculta). Se corrigió "Bonificado": queda deshabilitado y desmarcado cuando el artículo es gasto. |
| F-09 | No era falla de cálculo: en el reporte Compras, "Cancelada" significa factura **pagada**, y Ventas vs. compras va sin IVA y por otra fecha. Se renombró el estado a "Pagada" en Compras. |
| F-10 | Corregido: la etiqueta dice "sin costo" en vez de "costo sin costo" (selector y tabla de la calculadora). |
| F-11 | Corregido: si la búsqueda por descripción no da resultados y el texto no tiene espacios, se reintenta por código (`UAT-261217-CARNE`). |
| F-12 | Por diseño: Deducibilidad lista solo cuentas marcadas no deducibles; 6.1.6.12 está marcada deducible. Sin cambio. |
| F-13 | Pendiente: hay que reproducirlo en vivo (el "Aceptar" del mensaje cierra también el formulario). No se tocó. |
| B4 | Dato nuevo: el API sí tiene "inhabilitar artículo" (`Inhabilitado`); falta ubicar el botón en el sitio para probar el insumo inactivo. |

## Ronda 2 en staging (2026-12-18, con sitio y API desplegados)
Sitio con F-13 desplegado (tema.js) y API con F-07/F-09 (reporte Compras). Usuario darias, sucursal Costa Pets, datos `UAT-261217-`.

| Falla | Resultado | Evidencia |
|---|---|---|
| F-03 Bitácora de pólizas manuales | **Corregida** | Póliza manual nueva → Bitácora muestra `AsientoContable #56`, Crear, darias, con su concepto |
| F-07 Saldo de Compras con flete | **Corregida** | Compra UAT-261217-001: Monto 485,90, Saldo pendiente 542,40 |
| F-08 Bonificado en gasto | **Corregida** | Artículo gasto: "Bonificado" deshabilitado y desmarcado |
| F-09 Estado de Compras | **Corregida** | Se muestra "Pagada" / "Registrada" |
| F-11 Búsqueda por código | **Corregida** | `UAT-261217-CARNE` devuelve el artículo (1 de 216) |
| F-13 "Aceptar" cierra el formulario | **Corregida** | Póliza manual y anulación de producción: el error sale encima, "Aceptar" lo cierra y el formulario sigue abierto; sin restos de fondo ni bloqueo de scroll |
| F-06 Vista previa con merma | **No verificada** | Ver F-14 |
| F-10 Etiqueta "sin costo" | **No verificada** | Ver F-14 |

Acciones de prueba: producción #63 (UATM1) anulada con motivo "UAT-261217 ronda 2…"; póliza manual "UAT-261217 ronda 2 póliza manual cuadrada" (Dr 1.1.1.1 / Cr 1.1.2.1, 100,00) — reversar desde Bandeja → Pólizas al limpiar.

### Hallazgos nuevos
- **F-14 (investigada, no es falla de la anulación ni del despliegue):** los lotes UATC1/UATP1/UATK1 siguen activos y con su existencia (100, 20 y 30), pero **vencieron** al cambiar el día. El formulario de Compra propone como vencimiento del lote la fecha de hoy (`_venceLote = DateTime.Today`) y solo rechaza fechas anteriores a la de la compra, así que se aceptó vencer el mismo 17/12. Desde el 18/12 el API no ofrece lotes vencidos (`getStockLotesArticulo`, §5 V1) y la calculadora los filtra; por eso la calculadora y la pestaña Lotes de la ficha salen vacías ("No hay lotes registrados"). El reporte Vencimiento de lotes sí los muestra como Vencido. Para repetir F-06/F-10 hace falta un lote con vencimiento futuro (nueva compra UAT).
- **F-17 (baja, sin verificar):** en el reporte Vencimiento de lotes la columna VENCE sale vacía aunque el estado se calcula con la fecha.
- **Mejora sugerida (decisión de negocio):** que Compra no proponga "hoy" como vencimiento y exija una fecha posterior a la de la compra, o avise; hoy un lote puede nacer ya a punto de vencer. Además, un lote vencido con existencia no se ve en la ficha, aunque el stock siga en el mayor.
- **F-15 (baja):** consola con `<rect> attribute width: Expected length, "3,97"` — un gráfico SVG escribe el ancho con coma decimal (cultura es-CR).
- **F-16 (baja):** guardar una póliza manual tardó ~25 s en mostrar el resultado.

### Sin cambios en esta ronda
Siguen en error 8 eventos de venta (`La partida no cuadra…`, C-27) y las producciones #63/#64 (`ProduccionCerrada` sin versión vigente, F-01). Son configuración de staging (sincronizar catálogo, activar plantillas, reintentar), no se tocaron. Saldos iniciales (F-02) los carga el usuario.

### Cierre de la ronda 2: compra con lotes vigentes y F-06 (2026-12-18)
Se registró la compra UAT-261217-002 (ISEMMA PARTNERS SRL, crédito 30 días, bodega Zapote): CARNE 100 u. a 3,00 (lote UATC2), POLLO 20 u. a 4,00 (UATP2), CERDO 30 u. a 5,00 (UATK2), todos con vencimiento 30/06/2027; gravado 530,00, IVA 68,90, total 598,90. Los lotes aparecen en la calculadora con existencia y costo.

| Falla | Resultado | Evidencia |
|---|---|---|
| F-06 Vista previa con merma | **Corregida** | Producción de 10 u. con merma de 1: insumos 40,70 → costo por unidad 3,82 (38,221 ÷ 10; la merma sobre el 3% sale del costo del terminado). Antes de la corrección daba 4,07. Solo se calculó; no se convirtió. |
| F-10 Etiqueta "sin costo" | **Sin verificar en vivo** | Todos los lotes nuevos tienen costo; queda cubierta por prueba unitaria (`EtiquetaLoteProduccionTests`). |
| F-14 | **Aclarada** | Con vencimiento futuro, los lotes sí se ofrecen. |

Datos de prueba nuevos para limpiar: compra UAT-261217-002 con lotes UATC2/UATP2/UATK2 (sin consumir). Asiento verificado (ver abajo).

**Asiento de la compra UAT-261217-002 (Compras #34):** evento `CompraRegistrada` Contabilizado; póliza del 18/12/2026 de 3 líneas por 598,90: Dr 1.1.6.1.4 Mercadería para la venta 530,00 · Dr 6.1.6.12 IVA soportado no acreditable 68,90 · Cr 2.1.1.1 Cuentas por pagar proveedores 598,90. Cuadra y repite la estructura de la compra #33.
