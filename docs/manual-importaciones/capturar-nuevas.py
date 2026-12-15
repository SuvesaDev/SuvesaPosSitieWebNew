#!/usr/bin/env python3
"""Capturas de las secciones nuevas del manual: leer el DUA al crear, importar PDF con OCR, leer el DELIMP
(tributos, flete y seguro) y anular una importación. Crea un expediente de PRUEBA y lo ANULA al final.

Uso:  SEEPOS_URL=http://localhost:5199 SEEPOS_USUARIO=... SEEPOS_CLAVE=... python3 capturar-nuevas.py
Antes:  python3 generar-ejemplos.py   (crea los PDF de ejemplo)
Solo para entornos de pruebas.
"""
import os, subprocess, sys, time
from pathlib import Path
from playwright.sync_api import sync_playwright

BASE = os.environ.get("SEEPOS_URL", "http://localhost:5199")
USUARIO = os.environ["SEEPOS_USUARIO"]; CLAVE = os.environ["SEEPOS_CLAVE"]
SUCURSAL = os.environ.get("SEEPOS_SUCURSAL", "UAT-SUC-1128A")
DIR = Path(__file__).resolve().parent; EJ = DIR / "ejemplos"
SUF = time.strftime("%m%d%H%M"); FACTURA = f"FE-B-{SUF}"; DUA = f"005-2026-{SUF}"


def campo(pg, etiqueta):
    return pg.locator(f"xpath=//label[starts-with(normalize-space(.),'{etiqueta}')]/following-sibling::*[self::input or self::select][1]").first


def pagina(pg, nombre, ancla, alto, antes=30, x=272, ancho=1168):
    """Captura la zona que empieza en el elemento con ese texto. Agranda la ventana lo necesario porque el
    contenido scrollea dentro de <main> (una captura de página completa no lo alcanza)."""
    pg.set_viewport_size({"width": 1440, "height": alto + 1000}); pg.wait_for_timeout(500)
    el = pg.get_by_text(ancla, exact=False).first
    el.scroll_into_view_if_needed(); pg.wait_for_timeout(300)
    box = el.bounding_box()
    y = max(0, box["y"] - antes)
    pg.screenshot(path=str(DIR / nombre), clip={"x": x, "y": y, "width": ancho, "height": alto})
    pg.set_viewport_size({"width": 1440, "height": 900}); pg.wait_for_timeout(300)


def sin_avisos(pg):
    """Cierra los avisos flotantes (toasts) para que no tapen la captura."""
    for _ in range(4):
        cierres = pg.locator(".toast button, .hx-messenger button, [role=alert] .btn-close")
        if cierres.count() == 0: break
        try: cierres.first.click(timeout=1000)
        except Exception: break
        pg.wait_for_timeout(300)


def agregar(pg, codigo, cant, costo):
    pg.get_by_role("button", name="Buscar artículo").click(); pg.wait_for_timeout(700)
    pg.locator("input[type=search]").fill(codigo); pg.wait_for_timeout(1800)
    pg.keyboard.press("ArrowDown"); pg.keyboard.press("Enter"); pg.wait_for_timeout(900)
    campo(pg, "Código proveedor").fill("PRV-" + codigo[-5:])
    campo(pg, "Unidades").fill(str(cant)); campo(pg, "Costo unitario moneda").fill(str(costo))
    pg.get_by_role("button", name="Agregar", exact=True).click(); pg.wait_for_timeout(600)


subprocess.run([sys.executable, str(DIR / "generar-ejemplos.py")], check=True, env={**os.environ, "DUA_NUMERO": DUA}, stdout=subprocess.DEVNULL)


with sync_playwright() as p:
    b = p.chromium.launch(channel="chrome", headless=True)
    pg = b.new_context(viewport={"width": 1440, "height": 900}, locale="es-CR").new_page()
    pg.goto(BASE + "/cuenta/ingresar")
    pg.get_by_label("Usuario").fill(USUARIO); pg.get_by_label("Contraseña").fill(CLAVE)
    pg.get_by_role("button", name="Iniciar sesión").click(); pg.wait_for_url("**/cuenta/sucursal")
    pg.locator("select").select_option(label=SUCURSAL); pg.get_by_role("button", name="Continuar").click()
    pg.wait_for_load_state("networkidle")

    pg.goto(BASE + "/buys/importationsbox", wait_until="domcontentloaded"); pg.wait_for_selector("text=Buscar y abrir expedientes"); pg.wait_for_timeout(1200)
    pg.get_by_role("button", name="Nueva importación").click(); pg.wait_for_selector("text=Factura extranjera *"); pg.wait_for_timeout(1000)

    # 1) Leer el DUA al crear
    campo(pg, "Factura extranjera").fill(FACTURA)
    pg.locator("xpath=//label[normalize-space(.)='DUA']/following-sibling::input[@type='file']").set_input_files(str(EJ / "comprobante-dua-ejemplo.pdf"))
    pg.wait_for_selector("text=Se llenó:", timeout=30000); pg.wait_for_timeout(600)
    campo(pg, "Proveedor extranjero").select_option(label="UAT-PROV-1128B")
    campo(pg, "Bodega").select_option(label="UAT-BOD-1128B")
    campo(pg, "Emisor").select_option(index=1); campo(pg, "Serie mensaje receptor").select_option(index=1)
    campo(pg, "Embarque").fill("BL-EJEMPLO-02"); campo(pg, "Observaciones").fill("Importación de ejemplo con DELIMP")
    pg.evaluate("window.scrollTo(0,0)"); pg.wait_for_timeout(300)
    pg.screenshot(path=str(DIR / "16-leer-dua-nueva.png")); print("16 ok")

    # 2) Importar desde PDF escaneado (OCR)
    pg.get_by_role("button", name="Importar desde PDF").click(); pg.wait_for_timeout(1000)
    pg.locator("#archivo-factura-pdf").set_input_files(str(EJ / "factura-escaneada-ejemplo.pdf"))
    pg.wait_for_selector(".modal.show .alert, .modal.show table", timeout=90000); pg.wait_for_timeout(1500)
    modal = pg.locator(".modal.show")
    print("OCR:", "leído por OCR" if modal.get_by_text("se leyó con reconocimiento de texto").count() else "SIN OCR → " + modal.locator(".alert").first.inner_text()[:200])
    pg.screenshot(path=str(DIR / "17-importar-pdf-ocr.png"))
    modal.get_by_role("button", name="Cerrar", exact=True).first.click(); pg.wait_for_timeout(800)

    # 3) Artículos y crear el expediente (los tributos los traerá el DELIMP)
    agregar(pg, "UAT-ART-1128A", 100, 2.50); agregar(pg, "UAT-ART-1128B", 50, 4.00)
    pg.get_by_role("button", name="Crear expediente").click()
    try:
        pg.wait_for_selector("text=Costo nacionalizado", timeout=20000)
    except Exception:
        pg.screenshot(path="/private/tmp/claude-501/s/789132145814/scratchpad/fallo.png", full_page=True)
        print("FALLO al crear:", [t[:200] for t in pg.locator(".alert, .modal.show, .toast").all_inner_texts()])
        raise
    pg.wait_for_timeout(1000)
    print("Expediente:", pg.url)

    # 4) Leer el DELIMP: propuesta, flete y seguro
    pg.locator("#archivo-dua").set_input_files(str(EJ / "delimp-ejemplo.pdf"))
    pg.wait_for_selector("text=Flete y seguro del DELIMP", timeout=30000); pg.wait_for_timeout(800)
    pagina(pg, "18-delimp-propuesta.png", "Leer tributos desde el DELIMP", 700)
    pg.get_by_role("button", name="Agregar como costo").first.click(); pg.wait_for_timeout(2500)   # flete
    pg.get_by_role("button", name="Agregar como costo").first.click(); pg.wait_for_timeout(2500)   # seguro
    pagina(pg, "19-flete-seguro.png", "Flete y seguro del DELIMP", 280)
    pg.locator("button", has_text="Aplicar").first.click(); pg.wait_for_timeout(3000)
    for _ in range(2):  # cuadro de aviso, si lo hubo
        if pg.locator(".modal.show").count(): pg.keyboard.press("Escape"); pg.wait_for_timeout(500)
    sin_avisos(pg); pg.get_by_text("Importación #").first.scroll_into_view_if_needed(); pg.wait_for_timeout(600)
    pg.screenshot(path=str(DIR / "20-resumen-delimp.png")); print("20 ok")

    # 5) Anular el expediente de ejemplo
    sin_avisos(pg); pagina(pg, "21-anular.png", "Anular esta importación", 200)
    pg.get_by_placeholder("Motivo de la anulación").fill("Expediente de ejemplo del manual, creado por error")
    pg.keyboard.press("Tab"); pg.wait_for_timeout(500)   # el campo se confirma al salir de él
    sin_avisos(pg); pagina(pg, "21-anular.png", "Anular esta importación", 200)
    pg.get_by_role("button", name="Anular importación").click(); pg.wait_for_selector(".modal.show", timeout=10000); pg.wait_for_timeout(600)
    pg.screenshot(path=str(DIR / "22-confirmar-anular.png"))
    pg.get_by_role("button", name="Si, continuar").click(); pg.wait_for_url("**/buys/importationsbox", timeout=20000); pg.wait_for_timeout(1500)
    pg.wait_for_selector("text=Buscar y abrir expedientes")
    campo(pg, "Factura extranjera").fill(FACTURA); campo(pg, "Estado").select_option(label="Anulada")
    pg.get_by_role("button", name="Buscar").click(); pg.wait_for_timeout(2500)
    pg.screenshot(path=str(DIR / "23-bandeja-anulada.png")); print("23 ok")
    b.close()
print("Listo")
