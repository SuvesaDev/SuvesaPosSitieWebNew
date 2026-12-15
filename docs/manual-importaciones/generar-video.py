#!/usr/bin/env python3
"""Genera el video narrado del manual de Importaciones (capturas + voz sintética de macOS + ffmpeg)."""
import subprocess, shutil
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

DIR = Path(__file__).resolve().parent
TMP = DIR / "_video_tmp"; OUT = DIR / "Video-SeePOS-Importaciones.mp4"
VOZ = "Paulina"; W, H = 1920, 1080
AZUL = (16, 114, 169); NARANJA = (238, 117, 25); FONDO = (24, 32, 44); CLARO = (245, 247, 250)
FUENTE = "/System/Library/Fonts/Helvetica.ttc"
def fuente(n, negrita=False): return ImageFont.truetype(FUENTE, n, index=1 if negrita else 0)

ESCENAS = [
 (None, "Importaciones", "Paso a paso para registrar una importación",
  "Bienvenido. En este video aprenderá a registrar una importación en SeePOS, desde la factura del proveedor extranjero hasta que la mercadería entra al inventario con su costo nacionalizado."),
 ("01-bandeja.png", "1. La bandeja de importaciones", "Compras › Importaciones",
  "Entre por el menú Compras, opción Importaciones. Aquí están todos los expedientes. Puede buscar por factura extranjera, DUA, proveedor, estado o rango de fechas. Para empezar, pulse Nueva importación, arriba a la derecha."),
 ("02-nueva.png", "2. Formulario de nueva importación", "Los campos con asterisco son obligatorios",
  "Se abre el formulario vacío. Los campos con asterisco son obligatorios."),
 ("03-cabecera.png", "3. Llenar la cabecera", "Factura, DUA, proveedor, bodega, emisor, moneda y tipo de cambio",
  "Escriba el número de la factura extranjera y el DUA. Elija el proveedor extranjero, la bodega donde entrará el inventario y el emisor. Indique la moneda de la factura y el tipo de cambio del DUA, que es el que convierte la mercadería a colones. Si deja el DUA vacío, el expediente queda en borrador, y para cerrarlo siempre se necesita."),
 ("16-leer-dua-nueva.png", "3b. Leer el DUA desde el PDF", "Número de DUA, tipo de cambio y fecha",
  "Si tiene el PDF del DUA, no necesita digitar esos datos. Debajo del campo DUA suba el comprobante de Hacienda o el DELIMP de la agencia aduanal, y el sistema llena el número de DUA, el tipo de cambio y su fecha, y le dice qué llenó. Verifique siempre esos datos antes de guardar."),
 ("04-buscador.png", "4. Buscar los artículos", "Buscar artículo: código o descripción",
  "Ahora agregue los artículos de la factura. Pulse Buscar artículo, escriba el código o parte de la descripción, y elija con las flechas y Enter, o con un clic."),
 ("05-linea.png", "5. Capturar cada línea", "Unidades, costo, Ley 6946 e IVA aduanal",
  "Complete la línea con lo que dicen la factura y el DUA: las unidades, el costo unitario en la moneda de la factura, la Ley 6946 por unidad, que sí entra al costo, y el IVA aduanal, que es crédito fiscal y no entra al costo. Si el artículo maneja lotes, agregue el número, el vencimiento y la cantidad de cada lote. Pulse Agregar."),
 ("06-lineas.png", "6. Revisar las líneas", "Lápiz para editar, basurero para quitar",
  "Repita para cada artículo. Con el lápiz puede corregir una línea y con el basurero la quita. También puede usar Importar desde PDF para que el sistema lea la factura y proponga las líneas; revíselas siempre antes de aplicar."),
 ("17-importar-pdf-ocr.png", "6b. Importar desde PDF, incluso escaneado", "Revise cada línea leída",
  "Con Importar desde PDF, el sistema lee la factura del proveedor y propone las líneas. Si el PDF es una imagen escaneada, lo lee con reconocimiento de texto, OCR, y lo avisa en azul. Puede haber errores en códigos, cantidades o precios, y faltar líneas, así que revise cada una. Asocie el artículo interno con el botón Asociar. El basurero quita solo esa línea y la ventana se queda abierta."),
 ("08-expediente.png", "7. Crear el expediente", "Resumen con el costo nacionalizado",
  "Cuando todo esté correcto, pulse Crear expediente. El sistema muestra el resumen en colones: la mercadería, la Ley 6946, el IVA aduanal y el costo nacionalizado de cada artículo."),
 ("09-costo-lleno.png", "8. Costos del envío", "Flete, seguro, agencia aduanal y otros",
  "Ahora agregue los costos del envío. Elija la categoría, por ejemplo Flete, escriba la descripción y el monto. Si la factura del flete está en dólares, use el tipo de cambio de esa misma factura, no el del DUA. Pulse Agregar costo."),
 ("10-prorrateo.png", "9. Reparto por valor", "El costo se reparte según el valor de cada artículo",
  "El sistema reparte los costos entre los artículos según su valor, no según su cantidad. Vea cómo el costo nacionalizado por unidad ya incluye la parte del flete."),
 ("18-delimp-propuesta.png", "9b. Leer el DELIMP", "Ley 6946 e IVA aduanal por unidad",
  "El DELIMP de la agencia aduanal trae la Ley 6946 y el IVA aduanal de cada artículo. En el expediente, suba el PDF en la tarjeta Leer tributos desde el DELIMP. El sistema asocia cada renglón con una línea por unidades y valor de factura, y calcula los tributos por unidad. Revise la tabla, marque las líneas y pulse Aplicar. Nada se guarda antes."),
 ("19-flete-seguro.png", "9c. Flete y seguro del DELIMP", "Agregar como costo, sin duplicar",
  "Debajo está el flete y el seguro que declaró el DELIMP, en dólares y en colones. Cada uno tiene su botón Agregar como costo, con el tipo de cambio del DELIMP, que puede cambiar. Si ya existe un costo de esa categoría, el sistema se lo avisa para que no lo duplique. El seguro lo fija la aduana por fórmula; agréguelo solo si su empresa lo cuenta como costo."),
 ("20-resumen-delimp.png", "9d. Resumen actualizado", "Tributos, flete y seguro ya incluidos",
  "El resumen se recalcula con los tributos y los costos agregados, y el costo nacionalizado de cada artículo los incluye."),
 ("11-documentos.png", "10. Documentos y evidencia", "Factura extranjera PDF y DUA son obligatorios para cerrar",
  "En Documentos y evidencia elija el tipo, seleccione el archivo y pulse Adjuntar. Para cerrar necesita, como mínimo, la factura extranjera en PDF y el DUA. Si hay facturas de proveedores locales en XML, indique el proveedor local y envíe el Mensaje Receptor aceptado; sin eso no se puede cerrar."),
 ("12-cierre.png", "11. Cerrar la importación", "Fecha de recepción física y Cerrar y registrar inventario",
  "Revise la fecha de recepción física y pulse Cerrar y registrar inventario. Atención: el cierre es definitivo. Registra las existencias, deja el costo como promedio ponderado y crea las cuentas por pagar. Revise todo antes de cerrar."),
 ("15-documentos-cerrada.png", "12. Importación cerrada", "Compra generada y botón en Importación cerrada",
  "Listo. La importación queda cerrada, con la compra generada al proveedor extranjero, y ya no se puede modificar."),
 ("14-bandeja-filtrada.png", "13. Consultar después", "Buscar y abrir el expediente",
  "Cuando necesite consultarla, búsquela en la bandeja por la factura extranjera y pulse Abrir."),
 ("21-anular.png", "14. Anular una importación creada por error", "Solo antes del cierre",
  "Si un expediente se creó por error, puede anularlo mientras no esté cerrado. Al final de la pantalla, escriba el motivo y pulse Anular importación. Necesita el permiso de borrar en Importaciones."),
 ("22-confirmar-anular.png", "14b. Confirmar la anulación", "No se puede deshacer",
  "El sistema pide confirmar. Al anular se borran los archivos adjuntos, para poder subirlos en otra importación, y el motivo queda anotado. Además se libera el número de DUA, para poder usarlo de nuevo en el expediente correcto."),
 ("23-bandeja-anulada.png", "14c. Ver las anuladas", "Filtrar por Estado Anulada",
  "Las importaciones anuladas dejan de aparecer en la bandeja normal. Para verlas, filtre por estado Anulada."),
 (None, "Resumen", "Cabecera · Líneas · DUA y DELIMP · Costos · Documentos · Cierre · Anular",
  "En resumen: cree el expediente con la cabecera y las líneas, lea el DUA y el DELIMP para ahorrar digitación, agregue los costos del envío, adjunte los documentos y cierre la importación. Si se equivocó, anule el expediente antes de cerrarlo. Gracias por ver este video."),
]

def texto_centrado(d, y, txt, f, color, ancho=W-200):
    # corta en líneas que quepan
    palabras, lineas, actual = txt.split(), [], ""
    for p in palabras:
        t = (actual + " " + p).strip()
        if d.textlength(t, font=f) <= ancho: actual = t
        else: lineas.append(actual); actual = p
    lineas.append(actual)
    for l in lineas:
        d.text(((W - d.textlength(l, font=f)) / 2, y), l, font=f, fill=color); y += f.size + 10
    return y

def cuadro(img, titulo, sub, destino):
    lienzo = Image.new("RGB", (W, H), FONDO); d = ImageDraw.Draw(lienzo)
    d.rectangle([0, 0, W, 8], fill=AZUL)
    if img is None:
        y = texto_centrado(d, 360, titulo, fuente(110, True), (255, 255, 255))
        d.rectangle([W/2-120, y+20, W/2+120, y+28], fill=NARANJA)
        texto_centrado(d, y+60, sub, fuente(46), CLARO)
        d.text((60, H-70), "SeePOS", font=fuente(34, True), fill=NARANJA)
    else:
        d.text((60, 30), titulo, font=fuente(52, True), fill=(255, 255, 255))
        d.text((60, 100), sub, font=fuente(32), fill=NARANJA)
        im = Image.open(DIR / img).convert("RGB")
        escala = min((W - 120) / im.width, (H - 190) / im.height); im = im.resize((int(im.width * escala), int(im.height * escala)), Image.LANCZOS)
        x = (W - im.width) // 2; y = 160 + (H - 190 - im.height) // 2
        d.rectangle([x-4, y-4, x+im.width+4, y+im.height+4], fill=AZUL); lienzo.paste(im, (x, y))
        d.text((W-190, H-50), "SeePOS", font=fuente(30, True), fill=NARANJA)
    lienzo.save(destino)

def dur(f):
    return float(subprocess.check_output(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(f)]).decode().strip())

shutil.rmtree(TMP, ignore_errors=True); TMP.mkdir()
clips = []
for i, (img, tit, sub, narr) in enumerate(ESCENAS):
    png, aif, wav, mp4 = TMP/f"{i:02d}.png", TMP/f"{i:02d}.aiff", TMP/f"{i:02d}.wav", TMP/f"{i:02d}.mp4"
    cuadro(img, tit, sub, png)
    subprocess.run(["say", "-v", VOZ, "-r", "175", "-o", str(aif), narr], check=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(aif), "-af", "apad=pad_dur=0.8", "-ar", "44100", "-ac", "1", str(wav)], check=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-loop", "1", "-framerate", "25", "-i", str(png), "-i", str(wav),
                    "-c:v", "libx264", "-tune", "stillimage", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "128k", "-shortest", str(mp4)], check=True)
    clips.append(mp4); print(f"escena {i}: {dur(mp4):.1f}s")
lista = TMP / "lista.txt"; lista.write_text("".join(f"file '{c}'\n" for c in clips))
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", str(lista), "-c", "copy", str(OUT)], check=True)
print("Video:", OUT, f"{dur(OUT):.0f}s")
shutil.rmtree(TMP)
