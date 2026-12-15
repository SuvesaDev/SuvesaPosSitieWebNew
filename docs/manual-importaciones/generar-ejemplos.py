#!/usr/bin/env python3
"""Genera los PDF de ejemplo de las secciones de DUA/DELIMP y OCR (datos inventados, sin personas ni empresas reales).

- comprobante-dua-ejemplo.pdf : comprobante de mercancía nacionalizada (con texto)
- delimp-ejemplo.pdf          : DELIMP con tributos por línea (con texto, montos con espacio como separador de miles)
- factura-escaneada-ejemplo.pdf: factura del proveedor extranjero como IMAGEN (sin texto) para probar el OCR
Los montos cuadran con el expediente de ejemplo: UAT-ART-1128A 100 × US$2.50 y UAT-ART-1128B 50 × US$4.00.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

DIR = Path(__file__).resolve().parent / "ejemplos"; DIR.mkdir(exist_ok=True)
import os
TC = 446.62
DUA = os.environ.get("DUA_NUMERO", "005-2026-100245")   # número de DUA del comprobante (el DUA no se puede repetir entre expedientes)
LINEAS = [  # codigo proveedor, descripcion, unidades, precio unitario US$
    ("SF11", "Feline Antigen Rapid Test", 100, 2.50),
    ("SF84", "Canine Antibody Combo Test", 50, 4.00),
]
FLETE_TOTAL = 60.00


def n(v, miles=" "):  # 17238.64 -> '17 238.64'
    s = f"{v:,.2f}"; return s.replace(",", miles)


def pdf_texto(nombre, lineas):
    """PDF de una página con una línea de texto por renglón (Helvetica, WinAnsi para acentos)."""
    cont = "BT /F1 10 Tf 40 800 Td 12 TL\n" + "\n".join("(" + l.replace("\\", "\\\\").replace("(", "\\(").replace(")", "\\)") + ") '" for l in lineas) + "\nET"
    c = cont.encode("cp1252")
    o = [b"<</Type/Catalog/Pages 2 0 R>>", b"<</Type/Pages/Kids[3 0 R]/Count 1>>",
         b"<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>",
         b"<</Length %d>>\nstream\n" % len(c) + c + b"\nendstream",
         b"<</Type/Font/Subtype/Type1/BaseFont/Helvetica/Encoding/WinAnsiEncoding>>"]
    out = b"%PDF-1.4\n"; offs = []
    for i, x in enumerate(o, 1):
        offs.append(len(out)); out += b"%d 0 obj\n" % i + x + b"\nendobj\n"
    xr = len(out); out += b"xref\n0 %d\n0000000000 65535 f \n" % (len(o) + 1)
    for f in offs: out += b"%010d 00000 n \n" % f
    out += b"trailer<</Size %d/Root 1 0 R>>\nstartxref\n%d\n%%%%EOF" % (len(o) + 1, xr)
    (DIR / nombre).write_bytes(out)


# ── cálculos del DELIMP ──────────────────────────────────────────────────────
factura_total = sum(u * p for _, _, u, p in LINEAS)
filas = []
for cod, desc, u, p in LINEAS:
    fac = u * p
    flete = round(FLETE_TOTAL * fac / factura_total, 2)
    seguro = round((fac + flete) * 1.10 * 0.013, 2)
    cif = round(fac + flete + seguro, 2)
    ley = round(cif * TC * 0.01, 2)
    iva = round((cif * TC + ley) * 0.13, 2)
    filas.append(dict(cod=cod, desc=desc, u=u, fac=fac, flete=flete, seguro=seguro, cif=cif, ley=ley, iva=iva))
flete_t = round(sum(f["flete"] for f in filas), 2); seguro_t = round(sum(f["seguro"] for f in filas), 2)
cif_t = round(factura_total + flete_t + seguro_t, 2)
ley_t = round(sum(f["ley"] for f in filas), 2); iva_t = round(sum(f["iva"] for f in filas), 2)
procomer, timbres = 1200.00, [2.00, 50.00, 20.00]
total_trib = round(iva_t + ley_t + procomer + sum(timbres), 2)

L = ["DELIMP 2T-DX.14.03 UBD", "DECLARACION DE IMPORTACION", "(c)Agencia Aduanal Ejemplo S.A.",
     "No.Declaración: 2026-100245 No. Aceptación", "Solicitud Servicio 0100245 Fecha AceptaciónUSUARIO", "4/12/2026 09:15:36",
     f"Referencia:Tipo de Cambio: {TC}", "Aduana: SANTAMARIA", "IMPORTADOR: IMPORTADORA DE EJEMPLO SOCIEDAD",
     "IMPUESTOS", "Tributo Monto Exonerado Monto a Pagar",
     f"REGIMEN/MODALIDADIMPORTACION / NORMAL Ventas 0.00 {n(iva_t)}", f"Ley 6946 0.00 {n(ley_t)}",
     "BULTOS: 3.00", f"kg. FACTURA: {n(factura_total)}", f"PROCOMER 0.00 {n(procomer)}",
     f"TIMBRES 0.00 {n(timbres[0])}", f"FLETE: {n(flete_t)}", f"TIMBRES 0.00 {n(timbres[1])}", f"TIMBRES 0.00 {n(timbres[2])}",
     "------------ ------------", f"SEGURO: {n(seguro_t)}", f"FIS. {n(sum(f['u'] for f in filas))}",
     f"TOTAL: 0.00 {n(total_trib)}", f"TOTAL: {n(cif_t)}", "UBICACION MERCANCIA:", "PROVEEDORES: DOCUMENTOS:", "PROVEEDOR DE EJEMPLO CO. LTD."]
for i, f in enumerate(filas, 1):
    L += [f"LINEA: {i} REFERENCIA:REACTIVOS PARTIDA: 382219000020",
          f"DESCRIPCION:REACTIVOS MICROBIANOS PARA DIAGNOSTICO EN MEDICINA VETERINARIA ({f['desc'].upper()}",
          "Tributo %Imp %Exo Monto Exon. Monto Pagar",
          f"BULTOS: 3 PKG FACTURA: {n(f['fac'])}", f"Ventas 13.00000 0.000 0.00 {n(f['iva'])}", f"Ley 6946 1.000000.00 {n(f['ley'])}",
          f"FLETE: {n(f['flete'])}", f"SEGURO: {n(f['seguro'])}", f"UNDS FIS. {n(f['u'])}", f"TOTAL: {n(f['cif'])}",
          "MOVIMIENTO :2026 - 100245", "DOCUMENTOS: 0013 FACTURA-EJEMPLO Factura Comercial"]
L += ["Observaciones:"]
pdf_texto("delimp-ejemplo.pdf", L)

pdf_texto("comprobante-dua-ejemplo.pdf", [
    "Fecha: 04/12/2026", "Hora: 02:07:43 PM", f"DUA tramitado: {DUA}", "*" + DUA.replace("-", "") + "*",
    "Declarante: 111111111 - AGENTE ADUANAL DE EJEMPLO", "Estado del DUA: Autorizacion de Levante", "Modalidad:", "NORMAL",
    "Fecha Ingr. Sistema: 12/4/2026", "Tot. Bultos: 3.0000",
    f"Cif en Poliza $: {cif_t:,.2f} Tipo de Cambio: {TC} Cif en Poliza Col: {cif_t*TC:,.2f}",
    f"{total_trib/TC:,.2f} Total Moneda Nac: {total_trib:.2f} Nro. Viaje: 0",
    "Observaciones:", "RD100245.INCOTERMS FCA.FLETE TOMADO DE GUIA.", "Lineas e Inventario del DUA", "A278 2026 100245", "A278 2026 100245"])

# Factura escaneada: una imagen sin capa de texto.
img = Image.new("RGB", (1700, 900), "white"); d = ImageDraw.Draw(img)
fn = ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", 34); fb = ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", 44, index=1)
d.text((80, 60), "PROVEEDOR DE EJEMPLO CO., LTD.", font=fb, fill="black"); d.text((80, 130), "INVOICE FE-EJEMPLO-01   Date: 2026-12-01", font=fn, fill="black")
d.text((80, 230), "No.  Description                           Qty   Unit        Price        Amount", font=fn, fill="black")
y = 300
for cod, desc, u, p in LINEAS:
    d.text((80, y), f"{cod}  {desc}  {u} PCS US${p:.2f} US${u*p:,.2f}", font=fn, fill="black"); y += 70
d.text((80, y + 40), f"TOTAL US${factura_total:,.2f}", font=fb, fill="black")
img.save(DIR / "factura-escaneada-ejemplo.pdf", resolution=200)
print(f"CIF US${cif_t} flete {flete_t} seguro {seguro_t} ley {ley_t} iva {iva_t} total tributos {total_trib}")
