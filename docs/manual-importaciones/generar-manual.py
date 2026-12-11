#!/usr/bin/env python3
"""Genera el manual Word de Bodega y Despacho a partir de capturas reales de SeePOS."""
import re
from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.oxml import OxmlElement
from docx.shared import Cm, Pt, RGBColor

DIR = Path(__file__).resolve().parent
OUT = DIR / "Manual-SeePOS-Importaciones.docx"

AZUL = RGBColor(0x10, 0x72, 0xA9)
NARANJA = RGBColor(0xEE, 0x75, 0x19)
GRIS = RGBColor(0x5C, 0x5C, 0x5C)
OSCURO = RGBColor(0x1F, 0x2A, 0x37)


def set_run(run, *, size=11, bold=False, color=OSCURO, italic=False):
    run.font.name = "Calibri"
    run._element.rPr.rFonts.set(qn("w:eastAsia"), "Calibri")
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = color


def shade(paragraph, hex_color):
    pPr = paragraph._p.get_or_add_pPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), hex_color)
    shd.set(qn("w:val"), "clear")
    pPr.append(shd)


def add_heading_custom(doc, text, level=1):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(16 if level == 1 else 12)
    p.paragraph_format.space_after = Pt(6)
    run = p.add_run(text)
    set_run(run, size=16 if level == 1 else 13, bold=True, color=AZUL if level == 1 else NARANJA)
    if level == 1:
        pPr = p._p.get_or_add_pPr()
        pBdr = OxmlElement("w:pBdr")
        bottom = OxmlElement("w:bottom")
        bottom.set(qn("w:val"), "single")
        bottom.set(qn("w:sz"), "12")
        bottom.set(qn("w:space"), "4")
        bottom.set(qn("w:color"), "1072A9")
        pBdr.append(bottom)
        pPr.append(pBdr)
    return p


def add_body(doc, text, *, bold=False, italic=False):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(8)
    p.paragraph_format.line_spacing = 1.15
    run = p.add_run(text)
    set_run(run, size=11, bold=bold, italic=italic, color=OSCURO)
    return p


def add_bullet(doc, text, *, bold_prefix=None):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.left_indent = Cm(1)
    if bold_prefix:
        r1 = p.add_run(bold_prefix)
        set_run(r1, size=11, bold=True)
        r2 = p.add_run(text)
        set_run(r2, size=11)
    else:
        r = p.add_run(text)
        set_run(r, size=11)
    return p


def add_callout(doc, titulo, texto, fill="EEF6FB"):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.left_indent = Cm(0.3)
    shade(p, fill)
    r = p.add_run(titulo)
    set_run(r, size=11, bold=True, color=AZUL)
    p2 = doc.add_paragraph()
    p2.paragraph_format.space_after = Pt(10)
    p2.paragraph_format.left_indent = Cm(0.3)
    shade(p2, fill)
    r2 = p2.add_run(texto)
    set_run(r2, size=10.5, color=OSCURO)
    return p2


def add_step(doc, numero, titulo, detalle):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(4)
    r1 = p.add_run(f"Paso {numero}. ")
    set_run(r1, size=12, bold=True, color=NARANJA)
    r2 = p.add_run(titulo)
    set_run(r2, size=12, bold=True, color=OSCURO)
    add_body(doc, detalle)


_FIG = [0]


def add_figure(doc, filename, caption):
    caption = re.sub(r"^Figura \d+\. ", "", caption); _FIG[0] += 1; caption = f"Figura {_FIG[0]}. {caption}"
    path = DIR / filename
    if not path.exists():
        add_body(doc, f"[Falta captura {filename}]", italic=True)
        return
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(2)
    run = p.add_run()
    run.add_picture(str(path), width=Cm(16.2))
    cap = doc.add_paragraph()
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.space_after = Pt(12)
    r = cap.add_run(caption)
    set_run(r, size=9.5, italic=True, color=GRIS)


def main():
    doc = Document()
    s = doc.sections[0]
    s.page_width, s.page_height = Cm(21.0), Cm(29.7)
    s.left_margin = s.right_margin = Cm(1.8); s.top_margin = Cm(1.6); s.bottom_margin = Cm(1.8)
    h = s.header.paragraphs[0]; h.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    set_run(h.add_run("SeePOS  ·  Manual operativo"), size=9, color=GRIS)
    f = s.footer.paragraphs[0]; f.alignment = WD_ALIGN_PARAGRAPH.CENTER
    set_run(f.add_run("Capturas tomadas de un entorno de pruebas  ·  No incluye claves de acceso"), size=8.5, color=GRIS)

    banda = doc.add_paragraph(); shade(banda, "1072A9")
    set_run(banda.add_run(" SEEPOS"), size=14, bold=True, color=RGBColor(0xFF, 0xFF, 0xFF))
    t = doc.add_paragraph(); t.paragraph_format.space_before = Pt(18); t.paragraph_format.space_after = Pt(4)
    set_run(t.add_run("Importaciones"), size=28, bold=True, color=AZUL)
    st = doc.add_paragraph(); st.paragraph_format.space_after = Pt(6)
    set_run(st.add_run("Expedientes de compra extranjera: de la factura del proveedor al costo nacionalizado"), size=14, color=NARANJA)
    add_body(doc, "Este manual explica, paso a paso, cómo registrar una importación en SeePOS: capturar la factura extranjera, "
                  "agregar los costos del envío, adjuntar los documentos y cerrar el expediente para que la mercadería entre al inventario "
                  "con su costo real (nacionalizado).")
    add_callout(doc, "Ejemplo usado en las capturas",
                "Factura extranjera FE-12101452 del proveedor UAT-PROV-1128B, en dólares, con tipo de cambio del DUA de ₡446,62.\n"
                "100 unidades de UAT-ART-1128A a $2,50 y 50 unidades de UAT-ART-1128B a $4,00 (total $450,00 = ₡200.979,00).\n"
                "Un flete marítimo de ₡25.000,00. Bodega UAT-BOD-1128B.\n"
                "Para las secciones de lectura del DUA y del DELIMP se usa un segundo expediente de ejemplo con los mismos artículos "
                "(100 × US$2,50 y 50 × US$4,00), que se anula al final.")
    add_callout(doc, "Antes de empezar",
                "Tenga a mano: la factura extranjera (PDF), el DUA (Declaración Única Aduanera) con el desglose por artículo "
                "(Ley 6946 e IVA aduanal), el tipo de cambio del DUA y las facturas de los costos locales (flete, agencia aduanal, almacén fiscal). "
                "Los artículos deben existir en el inventario y el proveedor extranjero debe estar creado. Si va a leer el DUA automáticamente, tenga también "
                "el PDF del comprobante de Hacienda y el del DELIMP de la agencia aduanal.", fill="FFF4EA")

    add_heading_custom(doc, "1. Dónde está y cómo se ve la bandeja", 1)
    add_body(doc, "Entre por Compras › Importaciones. La bandeja lista los expedientes y permite buscarlos. Cada fila muestra el número, "
                  "la factura extranjera, el DUA, el estado, las unidades y el costo nacionalizado. El botón Abrir entra al expediente.")
    add_bullet(doc, "Factura extranjera, DUA, proveedor extranjero, estado y rango de fechas (Desde / Hasta). Pulse Buscar.", bold_prefix="Filtros. ")
    add_bullet(doc, "Borrador (sin DUA), En tránsito, Pendiente costos, Pendiente fiscal, Lista para nacionalizar, Cerrada, Ajustada y Anulada.", bold_prefix="Estados. ")
    add_figure(doc, "01-bandeja.png", "Figura 1. Bandeja de importaciones con sus filtros y el botón Nueva importación.")
    add_figure(doc, "14-bandeja-filtrada.png", "Figura 2. Búsqueda por factura extranjera: el expediente aparece con su estado y costo nacionalizado.")

    add_heading_custom(doc, "2. Crear una importación", 1)
    add_step(doc, 1, "Abrir el formulario", "En la bandeja pulse Nueva importación (arriba a la derecha). Se abre el formulario vacío.")
    add_figure(doc, "02-nueva.png", "Figura 3. Formulario de nueva importación.")
    add_step(doc, 2, "Llenar la cabecera",
             "Complete los campos marcados con asterisco y los que tenga a mano:")
    add_bullet(doc, "el número de la factura del proveedor del exterior. Es obligatorio.", bold_prefix="Factura extranjera: ")
    add_bullet(doc, "el número de la declaración. Si lo deja vacío el expediente queda en Borrador; con DUA queda en Pendiente costos. Para cerrar se necesita el DUA.", bold_prefix="DUA: ")
    add_bullet(doc, "referencia del embarque o conocimiento de embarque.", bold_prefix="Embarque / BL: ")
    add_bullet(doc, "quién vende la mercadería. Bodega: donde entrará el inventario. Emisor: la empresa que importa.", bold_prefix="Proveedor, Bodega y Emisor: ")
    add_bullet(doc, "la serie con la que se responde a las facturas electrónicas locales. Solo aparecen las series del emisor elegido.", bold_prefix="Serie mensaje receptor: ")
    add_bullet(doc, "la moneda de la factura extranjera (USD o CRC), el tipo de cambio que usa el DUA y la fecha de ese tipo de cambio.", bold_prefix="Moneda, Tipo cambio DUA y Fecha TC DUA: ")
    add_figure(doc, "03-cabecera.png", "Figura 4. Cabecera completa. El tipo de cambio del DUA es el que convierte la mercadería a colones.")
    add_body(doc, "Leer el DUA desde el PDF (opcional). Debajo del campo DUA hay un selector de archivos. Suba el comprobante de mercancía "
                  "nacionalizada de Hacienda o el DELIMP de la agencia aduanal: el sistema llena el número de DUA, el tipo de cambio y su fecha, y "
                  "muestra qué llenó. Nunca borra lo que usted ya escribió. Verifique siempre esos datos antes de guardar.")
    add_figure(doc, "16-leer-dua-nueva.png", "Figura 5. Datos del DUA leídos desde el PDF: número, tipo de cambio y fecha.")
    add_callout(doc, "Importante", "El botón Crear expediente no se habilita sin Emisor y sin al menos un artículo. "
                "Si falta el emisor, el sistema muestra un aviso en rojo debajo del botón.")

    add_step(doc, 3, "Agregar los artículos de la factura",
             "Pulse Buscar artículo. Antes debe tener proveedor, bodega, moneda y tipo de cambio; si falta alguno, el sistema se lo avisa. "
             "Escriba el código o parte de la descripción y elija con las flechas y Enter, o con un clic.")
    add_figure(doc, "04-buscador.png", "Figura 5. Buscador de artículos. Muestra código, descripción, existencia y precio.")
    add_step(doc, 4, "Capturar la línea",
             "Al elegir el artículo aparece el cuadro de la línea. Complete lo que dice la factura y el DUA y pulse Agregar:")
    add_bullet(doc, "código y descripción que usa el proveedor (ayudan a comparar con la factura).", bold_prefix="Código y Descripción proveedor: ")
    add_bullet(doc, "cantidad y costo unitario en la moneda de la factura.", bold_prefix="Unidades y Costo unitario moneda: ")
    add_bullet(doc, "el tributo por unidad que indica el DUA. Entra al costo del artículo.", bold_prefix="Ley 6946 unitaria: ")
    add_bullet(doc, "el IVA pagado en aduana. Es crédito fiscal y NO entra al costo.", bold_prefix="IVA aduanal unitario: ")
    add_bullet(doc, "opcional. Si lo llena, al cerrar el precio A del artículo se actualiza; si lo deja vacío, solo se actualiza el costo.", bold_prefix="Precio A a aplicar: ")
    add_bullet(doc, "si el artículo maneja lotes, agregue cada lote con número, vencimiento y cantidad. La suma de los lotes debe ser igual a las unidades.", bold_prefix="Lotes: ")
    add_figure(doc, "05-linea.png", "Figura 6. Captura de una línea.")
    add_body(doc, "Repita para cada artículo. Con el lápiz edita una línea y con el basurero la quita.")
    add_figure(doc, "06-lineas.png", "Figura 7. Líneas agregadas a la importación.")
    add_callout(doc, "Importar desde PDF (opcional)",
                "El botón Importar desde PDF lee la factura extranjera y propone las líneas. Si el PDF es una imagen escaneada, el sistema lo lee con "
                "reconocimiento de texto (OCR) y lo avisa en azul: puede haber errores en códigos, cantidades y precios, y faltar líneas, así que revise cada una. "
                "Asocie el artículo interno con Asociar, corrija cantidad y costo, quite lo que no corresponda con el basurero (solo quita esa línea; "
                "la ventana no se cierra) y agregue a mano lo que no se leyó. Al terminar pulse Aplicar a la importación. "
                "Si no se puede leer el PDF, el aviso explica el motivo y puede capturar las líneas manualmente.")
    add_figure(doc, "17-importar-pdf-ocr.png", "Figura 8. Factura escaneada leída con OCR: las líneas llegan marcadas para revisar y sin artículo asociado.")
    add_step(doc, 5, "Crear el expediente", "Pulse Crear expediente. El sistema abre el resumen de la importación (por ejemplo, Importación #3).")
    add_figure(doc, "08-expediente.png", "Figura 9. Resumen del expediente: mercancía, tributos, costo nacionalizado y detalle por artículo.")

    add_heading_custom(doc, "3. Entender el resumen y el costo nacionalizado", 1)
    add_body(doc, "El resumen siempre está en colones y se recalcula cada vez que cambia algo. Cada renglón significa:")
    add_bullet(doc, "unidades × costo unitario, convertido con el tipo de cambio del DUA.", bold_prefix="Mercancía: ")
    add_bullet(doc, "los costos globales del envío (flete, seguro, agencia…) repartidos entre los artículos.", bold_prefix="Costos logísticos: ")
    add_bullet(doc, "suma de las Ley 6946 de las líneas. Entra al costo.", bold_prefix="Ley 6946: ")
    add_bullet(doc, "IVA de aduana y de las facturas locales aceptadas. Es crédito fiscal (IVA acreditable) y queda fuera del costo.", bold_prefix="IVA aduanal e IVA acreditable: ")
    add_bullet(doc, "mercancía + costos logísticos + Ley 6946 (+ PROCOMER y timbres, cuando existen).", bold_prefix="Costo nacionalizado: ")
    add_callout(doc, "Cómo se reparten los costos",
                "Los costos globales se reparten por VALOR de mercancía, no por unidad. En el ejemplo, la línea A vale ₡111.655 (55,55 %) y la B ₡89.324 (44,45 %). "
                "El flete de ₡25.000 deja ₡138,89 por unidad en A y ₡222,22 en B. Costo nacionalizado de A: ₡1.116,55 + ₡138,89 + ₡0,10 = ₡1.255,54 por unidad.")

    add_heading_custom(doc, "4. Agregar los costos del envío", 1)
    add_step(doc, 6, "Registrar cada costo", "En Costos logísticos capitalizables complete y pulse Agregar costo:")
    add_bullet(doc, "Flete, Seguro, Agencia aduanal, Documentación, Almacenaje, Manejo, Transporte local, Otro, PROCOMER o Timbres.", bold_prefix="Categoría: ")
    add_bullet(doc, "si la factura está en colones, escriba el monto capitalizable. Si está en dólares, escriba el monto en USD y el tipo de cambio de ESA factura (no el del DUA).", bold_prefix="Moneda y monto: ")
    add_bullet(doc, "el IVA de ese costo que se acreditará. No entra al costo.", bold_prefix="IVA acreditable: ")
    add_bullet(doc, "marque esta casilla para una proforma del recinto aún sin factura; indique el número de movimiento del recinto. "
                    "Un costo estimado debe sustituirse con la factura electrónica del mismo movimiento antes de cerrar.", bold_prefix="Proforma estimada: ")
    add_figure(doc, "09-costo-lleno.png", "Figura 10. Un flete listo para agregar.")
    add_figure(doc, "10-prorrateo.png", "Figura 11. Después de agregar el flete el resumen se recalcula y el costo por unidad incluye la parte del flete.")
    add_callout(doc, "Dónde NO se captura", "La mercancía no se agrega como costo (sale de las líneas) y la Ley 6946 y el IVA de aduana tampoco: van por línea. "
                "Para corregirlos use el lápiz de la línea en el resumen.", fill="FFF4EA")

    add_heading_custom(doc, "5. Leer tributos, flete y seguro desde el DELIMP", 1)
    add_body(doc, "El DELIMP (Declaración de Importación de la agencia aduanal) trae, por cada artículo, la Ley 6946 y el IVA aduanal. En vez de "
                  "digitarlos línea por línea, puede leerlos del PDF. Funciona con el DELIMP en PDF con texto; otros formatos de agencia pueden no "
                  "reconocerse, y entonces se capturan a mano como antes.")
    add_step(doc, 7, "Subir el DELIMP y revisar la propuesta",
             "En el expediente, en la tarjeta Leer tributos desde el DELIMP o el DUA, seleccione el PDF. El sistema asocia cada renglón del DELIMP con una "
             "línea del expediente por unidades y valor de factura, y calcula la Ley 6946 y el IVA aduanal por unidad. Revise la tabla:")
    add_bullet(doc, "marque o desmarque cada línea a aplicar. Las que se asociaron solo por el orden quedan resaltadas y sin marcar, para que las confirme.", bold_prefix="Aplicar: ")
    add_bullet(doc, "lo leído del DELIMP contra la línea del expediente. Las que no se pudieron asociar muestran Sin asociar y no se aplican.", bold_prefix="Asociación: ")
    add_bullet(doc, "el sistema avisa si la suma de las líneas no coincide con los totales del DELIMP (Ley 6946, IVA o factura). Es una advertencia; no bloquea.", bold_prefix="Cuadres: ")
    add_figure(doc, "18-delimp-propuesta.png", "Figura 9. Propuesta de tributos por unidad leída del DELIMP, y el bloque de flete y seguro.")
    add_step(doc, 8, "Aplicar los tributos y agregar flete y seguro",
             "Pulse Aplicar para guardar los tributos de las líneas marcadas. Nada se guarda antes de ese botón. Debajo, el bloque Flete y seguro del DELIMP "
             "muestra el flete y el seguro declarados en dólares con su equivalente en colones. Cada uno tiene su botón Agregar como costo, que crea el costo "
             "en la categoría Flete o Seguro, en dólares, con el tipo de cambio del DELIMP (puede cambiarlo antes de agregar).")
    add_figure(doc, "19-flete-seguro.png", "Figura 10. Flete y seguro agregados como costos; si ya hay costos de esa categoría, el botón ofrece Agregar de todos modos.")
    add_figure(doc, "20-resumen-delimp.png", "Figura 11. El resumen se recalcula con la Ley 6946, el IVA aduanal y los costos de flete y seguro.")
    add_callout(doc, "Antes de agregar flete y seguro",
                "Si el sistema ya tiene un costo de esa categoría, avisa y pide agregarlo de todos modos: evite duplicar un flete que ya cargó desde su factura. "
                "El seguro del DELIMP lo fija la aduana por fórmula (no es necesariamente un pago a una aseguradora); agréguelo solo si su empresa lo cuenta como costo.",
                fill="FFF4EA")

    add_heading_custom(doc, "6. Adjuntar documentos y evidencia", 1)
    add_step(doc, 9, "Subir cada archivo", "En Documentos y evidencia elija el Tipo, seleccione el archivo y pulse Adjuntar. Tipos: Factura extranjera PDF, DUA, "
             "Conocimiento de embarque, XML fiscal nacional, PDF fiscal nacional y Evidencia interna.")
    add_bullet(doc, "Para cerrar se necesitan como mínimo la Factura extranjera PDF y el DUA.")
    add_bullet(doc, "Cada archivo pesa hasta 20 MB y no se puede cargar dos veces el mismo archivo.")
    add_bullet(doc, "Un XML fiscal nacional (factura de un proveedor local: flete, agencia, almacén fiscal) exige elegir el Proveedor local y, "
                    "opcionalmente, la clave fiscal. De él sale la cuenta por pagar a ese proveedor al cerrar.")
    add_bullet(doc, "Para cada XML local elija en Mensaje Receptor la opción Aceptado, Aceptado parcialmente o Rechazado y pulse Enviar / reintentar en la fila del documento. "
                    "La importación no se cierra mientras una factura local no tenga el Mensaje Receptor aceptado.")
    add_figure(doc, "11-documentos.png", "Figura 12. Formulario para adjuntar documentos.")

    add_heading_custom(doc, "7. Cerrar la importación", 1)
    add_step(doc, 10, "Cerrar y registrar inventario",
             "Compruebe la Fecha de recepción física (el día en que la mercadería llegó a la bodega) y pulse Cerrar y registrar inventario.")
    add_figure(doc, "12-cierre.png", "Figura 13. Fecha de recepción física y botón de cierre.")
    add_body(doc, "Al cerrar el sistema:")
    add_bullet(doc, "registra la entrada de cada artículo en la bodega elegida, en la fecha de recepción;")
    add_bullet(doc, "deja el costo del artículo como promedio ponderado con lo que ya había (una segunda importación no reemplaza el costo de la primera);")
    add_bullet(doc, "actualiza el precio A solo en las líneas donde lo indicó;")
    add_bullet(doc, "crea la cuenta por pagar al proveedor extranjero (en su moneda) y una por cada factura XML de proveedor local.")
    add_callout(doc, "El cierre es definitivo", "Una importación cerrada no puede reabrirse ni modificarse (costos, tributos o documentos). "
                "Revise bien las cantidades, los costos y los documentos antes de cerrar.", fill="FDECEC")
    add_figure(doc, "13-cerrada.png", "Figura 14. Importación cerrada: el costo nacionalizado queda fijo.")
    add_figure(doc, "15-documentos-cerrada.png", "Figura 15. Tras el cierre aparece la compra generada al proveedor extranjero y el botón queda como Importación cerrada.")

    add_heading_custom(doc, "8. Anular una importación creada por error", 1)
    add_body(doc, "Si un expediente se creó por error, puede anularse mientras NO esté cerrada. Necesita el permiso de borrar en Importaciones.")
    add_step(doc, 11, "Anular el expediente",
             "Abra el expediente. Al final de la pantalla, en Anular esta importación, escriba el motivo (obligatorio, mínimo 5 caracteres) y pulse "
             "Anular importación. El sistema pide confirmar con Sí, continuar.")
    add_figure(doc, "21-anular.png", "Figura 12. Tarjeta para anular, con el motivo escrito.")
    add_figure(doc, "22-confirmar-anular.png", "Figura 13. Confirmación: la anulación no se puede deshacer.")
    add_bullet(doc, "se borran los archivos adjuntos (así pueden subirse en otra importación) y el motivo queda en las observaciones del expediente;", bold_prefix="Qué pasa: ")
    add_bullet(doc, "el expediente deja de aparecer en la bandeja y en los reportes. Para verlo, filtre la bandeja por Estado: Anulada;", bold_prefix="Dónde queda: ")
    add_bullet(doc, "una importación cerrada o ajustada, una ya anulada, una con cuenta por pagar generada o una cuyo Mensaje Receptor ya se envió a Hacienda;", bold_prefix="No se puede anular: ")
    add_bullet(doc, "al anular se libera el número de DUA (queda anotado en las observaciones): puede usarse de nuevo al crear el expediente correcto.", bold_prefix="Importante: ")
    add_figure(doc, "23-bandeja-anulada.png", "Figura 14. La importación anulada solo se ve filtrando por Estado Anulada.")

    add_heading_custom(doc, "9. Mensajes frecuentes y cómo resolverlos", 1)
    for tit, txt in [
        ("«Complete proveedor, bodega, moneda y tipo de cambio DUA antes de agregar artículos»", "Llene esos cuatro campos de la cabecera y vuelva a pulsar Buscar artículo."),
        ("«Seleccione el Emisor antes de crear el expediente»", "Elija el emisor; el botón Crear expediente se habilita."),
        ("«Para cerrar se requiere el número y el documento DUA»", "Verifique el campo DUA y adjunte el archivo del tipo DUA."),
        ("«Para cerrar se requiere el PDF de la factura extranjera»", "Adjunte el PDF con el tipo Factura extranjera PDF."),
        ("«Hay un costo estimado (proforma de recinto)»", "Sustituya la proforma con la factura electrónica del mismo movimiento antes de cerrar."),
        ("«No se cierra la importación mientras una factura local no tenga Mensaje Receptor aceptado»", "Envíe el Mensaje Receptor Aceptado de cada XML local."),
        ("«Este archivo ya fue cargado en una importación»", "El mismo archivo no se puede subir dos veces; adjunte el correcto."),
        ("«Este PDF no trae texto… no se pudo usar el reconocimiento de texto (OCR)»", "El PDF es una imagen y el servidor no puede leerla; el aviso dice el motivo. Capture las líneas a mano o pida a soporte revisar el OCR del servidor."),
        ("«No se reconoció el PDF como comprobante de DUA ni como DELIMP»", "El formato no es uno de los que el sistema lee. Capture el número de DUA, el tipo de cambio y los tributos a mano."),
        ("«Cannot insert duplicate key… IX_Importaciones_Dua»", "Ese número de DUA ya está en otro expediente activo. Revise el número o busque el expediente existente; si ese expediente se creó por error, anúlelo y el DUA queda libre."),
        ("«Este artículo maneja lotes…»", "Indique número, vencimiento y cantidad de cada lote; la suma debe ser igual a las unidades."),
    ]:
        add_bullet(doc, " " + txt, bold_prefix=tit)

    add_heading_custom(doc, "10. Lista de verificación", 1)
    for x in ["Cabecera completa: factura, DUA, proveedor, bodega, emisor, moneda y tipo de cambio.",
              "Todas las líneas con unidades, costo, Ley 6946 e IVA aduanal según el DUA (a mano o leídos del DELIMP y revisados).",
              "Costos del envío registrados (flete, seguro, agencia…).",
              "Documentos adjuntos: factura extranjera, DUA y, si hay, XML locales con Mensaje Receptor aceptado.",
              "Fecha de recepción física correcta.",
              "Cerrar y registrar inventario."]:
        add_bullet(doc, x)
    doc.save(OUT)
    print("Generado", OUT)


if __name__ == "__main__":
    main()
