#!/usr/bin/env python3
"""Toma las capturas del manual de Importaciones recorriendo el flujo real en un entorno de PRUEBAS.

Uso:  SEEPOS_URL=http://localhost:5199 SEEPOS_USUARIO=... SEEPOS_CLAVE=... python3 capturar.py
Crea y CIERRA una importación de ejemplo (mueve existencias y costo de artículos UAT): no usar en producción.
"""
import os, sys, time
from pathlib import Path
from playwright.sync_api import sync_playwright

BASE = os.environ.get("SEEPOS_URL", "http://localhost:5199")
USUARIO = os.environ["SEEPOS_USUARIO"]; CLAVE = os.environ["SEEPOS_CLAVE"]
SUCURSAL = os.environ.get("SEEPOS_SUCURSAL", "UAT-SUC-1128A")
DIR = Path(__file__).resolve().parent
SUFIJO = time.strftime("%m%d%H%M")
FACTURA = f"FE-{SUFIJO}"; DUA = f"DUA-{SUFIJO}"


def campo(pg, etiqueta):
    return pg.locator(f"xpath=//label[starts-with(normalize-space(.),'{etiqueta}')]/following-sibling::*[self::input or self::select][1]").first


def pdf(nombre, texto):
    c = f"BT /F1 18 Tf 50 750 Td ({texto}) Tj ET".encode()
    o = [b"<</Type/Catalog/Pages 2 0 R>>", b"<</Type/Pages/Kids[3 0 R]/Count 1>>",
         b"<</Type/Page/Parent 2 0 R/MediaBox[0 0 612 792]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>",
         b"<</Length %d>>\nstream\n" % len(c) + c + b"\nendstream", b"<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>"]
    out = b"%PDF-1.4\n"; offs = []
    for i, x in enumerate(o, 1):
        offs.append(len(out)); out += b"%d 0 obj\n" % i + x + b"\nendobj\n"
    xr = len(out); out += b"xref\n0 %d\n0000000000 65535 f \n" % (len(o) + 1)
    for f in offs: out += b"%010d 00000 n \n" % f
    out += b"trailer<</Size %d/Root 1 0 R>>\nstartxref\n%d\n%%%%EOF" % (len(o) + 1, xr)
    ruta = DIR / "ejemplos" / nombre; ruta.parent.mkdir(exist_ok=True); ruta.write_bytes(out); return ruta


def seccion(pg, nombre, ancla, alto=None, antes=24):
    """Captura desde el elemento con ese texto hacia abajo (página completa recortada)."""
    el = pg.get_by_text(ancla, exact=False).first
    el.scroll_into_view_if_needed(); pg.wait_for_timeout(300)
    box = el.bounding_box()
    y = max(0, box["y"] - antes)
    pg.screenshot(path=str(DIR / nombre), clip={"x": 272, "y": y, "width": 1168, "height": alto or 560})


def agregar(pg, codigo, cant, costo, ley, iva, shot=None):
    pg.get_by_role("button", name="Buscar artículo").click(); pg.wait_for_timeout(700)
    pg.locator("input[type=search]").fill(codigo); pg.wait_for_timeout(1800)
    if shot == "buscador": pg.screenshot(path=str(DIR / "04-buscador.png"))
    pg.keyboard.press("ArrowDown"); pg.keyboard.press("Enter"); pg.wait_for_timeout(900)
    campo(pg, "Código proveedor").fill("PRV-" + codigo[-5:])
    campo(pg, "Unidades").fill(str(cant)); campo(pg, "Costo unitario moneda").fill(str(costo))
    campo(pg, "Ley 6946 unitaria").fill(str(ley)); campo(pg, "IVA aduanal unitario").fill(str(iva))
    if shot == "buscador":
        pg.get_by_text("Código proveedor").first.scroll_into_view_if_needed()
        pg.screenshot(path=str(DIR / "05-linea.png"))
    pg.get_by_role("button", name="Agregar", exact=True).click(); pg.wait_for_timeout(600)


def adjuntar(pg, tipo, ruta):
    pg.locator("select").filter(has_text="Factura extranjera PDF").select_option(label=tipo)
    pg.locator("input[type=file]").set_input_files(str(ruta)); pg.wait_for_timeout(500)
    pg.get_by_role("button", name="Adjuntar").click(); pg.wait_for_timeout(2000)


with sync_playwright() as p:
    b = p.chromium.launch(channel="chrome", headless=True)
    pg = b.new_context(viewport={"width": 1440, "height": 900}, locale="es-CR").new_page()
    pg.goto(BASE + "/cuenta/ingresar")
    pg.get_by_label("Usuario").fill(USUARIO); pg.get_by_label("Contraseña").fill(CLAVE)
    pg.get_by_role("button", name="Iniciar sesión").click(); pg.wait_for_url("**/cuenta/sucursal")
    pg.locator("select").select_option(label=SUCURSAL); pg.get_by_role("button", name="Continuar").click()
    pg.wait_for_load_state("networkidle")

    pg.goto(BASE + "/buys/importationsbox", wait_until="domcontentloaded"); pg.wait_for_selector("text=Buscar y abrir expedientes"); pg.wait_for_timeout(1500)
    pg.get_by_role("button", name="Buscar").click(); pg.wait_for_timeout(2500)
    pg.screenshot(path=str(DIR / "01-bandeja.png"))

    pg.get_by_role("button", name="Nueva importación").click(); pg.wait_for_selector("text=Factura extranjera *"); pg.wait_for_timeout(1200)
    pg.screenshot(path=str(DIR / "02-nueva.png"))

    campo(pg, "Factura extranjera").fill(FACTURA); campo(pg, "DUA").fill(DUA); campo(pg, "Embarque").fill("BL-EJEMPLO-01")
    campo(pg, "Proveedor extranjero").select_option(label="UAT-PROV-1128B")
    campo(pg, "Bodega").select_option(label="UAT-BOD-1128B")
    campo(pg, "Emisor").select_option(index=1); campo(pg, "Serie mensaje receptor").select_option(index=1)
    campo(pg, "Tipo cambio DUA").fill("446.62"); campo(pg, "Observaciones").fill("Importación de ejemplo para el manual")
    pg.screenshot(path=str(DIR / "03-cabecera.png"))

    agregar(pg, "UAT-ART-1128A", 100, 2.50, 0.10, 0.30, shot="buscador")
    agregar(pg, "UAT-ART-1128B", 50, 4.00, 0.20, 0.50)
    seccion(pg, "06-lineas.png", "Artículos de la factura extranjera", 330)

    pg.get_by_role("button", name="Importar desde PDF").click(); pg.wait_for_timeout(1000)
    pg.screenshot(path=str(DIR / "07-importar-pdf.png"))
    pg.keyboard.press("Escape"); pg.wait_for_timeout(500)
    if pg.get_by_role("button", name="Cerrar", exact=True).count(): pg.get_by_role("button", name="Cerrar", exact=True).first.click()

    pg.get_by_role("button", name="Crear expediente").click(); pg.wait_for_selector("text=Costo nacionalizado", timeout=20000); pg.wait_for_timeout(1000)
    id_imp = pg.url.rstrip("/").split("/")[-1]; print("Importación creada:", id_imp)
    pg.evaluate("window.scrollTo(0,0)"); pg.screenshot(path=str(DIR / "08-expediente.png"))

    campo(pg, "Descripción").fill("Flete marítimo"); campo(pg, "Monto capitalizable").fill("25000")
    seccion(pg, "09-costo-lleno.png", "Costos logísticos capitalizables", 330)
    pg.get_by_role("button", name="Agregar costo").click(); pg.wait_for_timeout(2000)
    pg.evaluate("window.scrollTo(0,0)"); pg.screenshot(path=str(DIR / "10-prorrateo.png"))

    adjuntar(pg, "Factura extranjera PDF", pdf(f"factura-{SUFIJO}.pdf", f"Factura extranjera {FACTURA} (ejemplo)"))
    adjuntar(pg, "DUA", pdf(f"dua-{SUFIJO}.pdf", f"DUA {DUA} (ejemplo)"))
    seccion(pg, "11-documentos.png", "Documentos y evidencia", 520)
    seccion(pg, "12-cierre.png", "Fecha de recepción física", 150)

    pg.get_by_role("button", name="Cerrar y registrar inventario").click(); pg.wait_for_timeout(3000)
    pg.evaluate("window.scrollTo(0,0)"); pg.screenshot(path=str(DIR / "13-cerrada.png"))

    pg.goto(BASE + "/buys/importationsbox", wait_until="domcontentloaded"); pg.wait_for_selector("text=Buscar y abrir expedientes"); pg.wait_for_timeout(1500)
    campo(pg, "Factura extranjera").fill(FACTURA); pg.get_by_role("button", name="Buscar").click(); pg.wait_for_timeout(2500)
    pg.screenshot(path=str(DIR / "14-bandeja-filtrada.png"))
    b.close()
print("Listo")
