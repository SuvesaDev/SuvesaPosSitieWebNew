# Plan de mejoras tras el UAT del 2026-11-28

Fuente: `docs/UAT_REPORTE_2026-11-28.md` (69 hallazgos vigentes #27–#96; 14 de severidad 1, 32 de severidad 2).
Veredicto del reporte: **NO CERTIFICABLE**.

Condicionante general: ninguna factura de venta llegó a ser aceptada por Hacienda en el sandbox (#73, #74).
Por eso la contabilidad de ventas, cobros, notas de crédito, comisiones, consignación e IVA repercutido no se pudo
verificar. Los hallazgos #67, #69, #73 y #74 son **provisionales** hasta repetir la prueba con el entorno desbloqueado.

## Ola 0 — Desbloquear el entorno (casi sin código)

| Acción | Hallazgos |
|---|---|
| Certificado de firma del sandbox de Hacienda = emisor Ticofoodster (hoy código −60) | #74 |
| No enviar `NumTelefono` si es 0 o vacío (único arreglo de código de esta ola, pequeño) | #73 |
| Aplicar migraciones pendientes y cargar `Saldos iniciales` (brecha ₡2,9 M inventario, ₡9,2 M CxC) | #7, #55 |
| Regularizar el cobro #13 del 05/11 sin contabilizar (bloquea el pre-cierre) | #25, #83 |
| Cargar lotes de insumos (Producción) y datos de Qvet | #93 |

## Ola 1 — Integridad contable (severidad 1)

1. **Compras**
   - Contado acredita `2.1.1.1` CxP: debe afectar caja/banco y no dejar deuda abierta (#47).
   - Validar rango razonable de tipo de cambio al guardar (`Compras #9` generó ₡15,17 M con TC 268.446) (#47).
   - Redondeo uniforme para que Diario y Balanza no difieran en ₡0,01 (#47, #84).
2. **Devoluciones de compra**: sin evento contable y con falsos «Pago a proveedor» sin contabilizar que bloquean el cierre (#48).
3. **Compra con Mensaje Receptor rechazado** se contabiliza sola: debe exigir «Forzar» con motivo (#50).
4. **Importaciones**: costos logísticos e IVA aduanal acreditan CxP (+₡6.100); `Agregar costo` sigue activo con la importación cerrada (#53).
5. **Abono Pagar**: cuenta destino alfanumérica/IBAN no seleccionable (#78); abono en dólares acredita cuenta equivocada,
   saldo BAC dólares −12.000 y tasas inconsistentes (#79); la pantalla no refresca y permite reenviar (#80).
6. **Revaluación**: error SQL de llave foránea; bloquea el pre-cierre (#85).
7. **Reproceso**: regenerar `CompraRegistrada` sin su `CompraAnulada` descuadraría el mayor (#86).
8. **Conciliadores**: Auxiliar CxP compara USD contra CRC sin convertir (#54); Auxiliar Inventario omite sobrantes y anulaciones (#55).
9. **Ventas de contado sin póliza** (#67, #69): probablemente se resuelven con la Ola 0; si persisten tras desbloquear
   Hacienda, es defecto real de `CobroAplicado`.

## Ola 2 — Control fiscal y de caja

- Cobrar debe avisar al cajero si el comprobante termina rechazado; «Estatus contable» debe decir «no aceptado por Hacienda»;
  Conciliación debe alertar sobre documentos no aceptados (#75, #76).
- El reporte de Ventas suma facturas rechazadas como venta neta (#81).
- El arqueo de una caja sin ventas la deja inoperativa: separar arqueo parcial de arqueo final (#68).
- Auditar y limpiar saldos residuales de cajas históricas (#66, #72).
- Reporte Arqueos y cierres no refleja cierres ni diferencias (#82).

## Ola 3 — Reportes que no concuerdan

- Definir **una sola fuente por indicador** y rotular «período» vs «saldo total» y «con IVA» vs «sin IVA» (#88).
  Ejemplos medidos: ventas 82.131 vs 92.808; cartera vencida >90 días 0 en Panel vs 132 facturas / ₡9,17 M en Cobranza;
  IVA acreditable 7.910 vs 1.302; inventario con tres cifras distintas.
- Estado de resultados: mostrar ingresos, tolerancia de cuadre explícita, diferencial cambiario mal clasificado (#96).
- Cuentas por pagar mezcla monedas (#51); Vencimiento de lotes devuelve 0 (#57); enteros con `,00` (#58);
  Bitácora con IDs negativos y hora desfasada (#89); Prorrata >30 s (#90); filtros por defecto en mes anterior (#91).

## Ola 4 — Integridad de datos y errores técnicos

- Altas/bajas/ediciones que fallan: Familias (#32), Monedas fiscales (#33), Presentaciones duplica (#34),
  Tipos de exoneración (#35), Clientes (#38–#40), Inventarios (#41–#44), Ver detalle sin imagen (#59).
- Caídas del circuito Blazor: Configuración emisor (#45), Recargar en Cotizaciones (#60).
- Selectores vacíos: Puesta en marcha (#94), Libro contable/Usuarios (#27).
- Manejo central que oculte errores SQL/.NET crudos al usuario (#32, #33, #35, #45, #60, #77, #85).

## Ola 5 — PDF, UX y cosmético

- PDF con ID interno en `CÓDIGO` y rótulo «Cliente:» para proveedor (#49, #52); Toma física `TOTAL ₡0,00` (#55); Bandeja de documentos (#62).
- Atajo `Venta` roto (#64); Recibos y fallidas (#63); detalles menores (#65).
- Inactivos que siguen en combos (#36); bajas sin confirmación ni reactivación (#31).
- Ortografía: «Surcursales», «Sub-Familiasde», etc. (#28).
- Pendientes de #1–#26: artículo 002 como Producto terminado (#6), banco del asiento (#3), #14, #15, #22.

## Ola 6 — Producto y proceso

1. **Retirar el Módulo Inventario** (decisión del usuario, 28/11 16:28): ruta, entrada en `MenuSeePos`, permisos `MODULO_INVENTARIO.*`.
   Decidir el destino de las pantallas de inventario sueltas. Al tocar el árbol correr `tools/anotar_codigos_menu.py` (sitio) y
   `tools/generar_semilla_seguridad.py` (API), y actualizar `FiltroMenuTests` (hoy 14 raíces / 181 nodos).
2. Decidir Areas y Ubicaciones (mockups sin migrar) (#29).
3. Pruebas de regresión por cada arreglo de severidad 1 y 2; ampliar el plan UAT con pronto pago, crédito a favor,
   cambio de producto, pagos en tránsito, nota de crédito externa y Gestión Comercial.
4. **Nueva corrida UAT** al terminar las olas 0–2, incluyendo lo no ejecutado: póliza contra cuenta de control
   (requiere contraseña de la cuenta), cierre de mes y cierre anual (requieren confirmación humana), permisos con rol
   restringido y sucursal sin contabilidad.

## Orden recomendado

Ola 0 y Ola 1 primero (en paralelo si hay dos personas); sin la Ola 0 no se valida nada de ventas.
Luego olas 2 y 3, después la 4, y al final las olas 5 y 6.

**Validar antes de arreglar:** el TC 268.446 de `Compras #9` (#47) y las tasas del abono en dólares (#79) pueden ser
datos de prueba mal digitados y no defectos de código.
