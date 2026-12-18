// Conmutador de tema. Bootstrap 5.3 lee data-bs-theme del elemento raiz.
// La eleccion se recuerda por navegador; si no hay ninguna, manda el sistema.

// Selecciona todo el contenido de un campo numerico al enfocarlo. Varias
// pantallas de alta (existencias, cantidades) arrancan esos campos en "0"
// real, no vacio; sin esto, el usuario tiene que borrar el cero a mano antes
// de escribir el valor de verdad. Delegado en document: sigue funcionando
// aunque Blazor reemplace el DOM, sin tener que reengancharlo por pantalla.
document.addEventListener('focusin', (evento) => {
    if (evento.target instanceof HTMLInputElement && evento.target.type === 'number') {
        evento.target.select();
    }
});

// Copia texto al portapapeles (claves fiscales, codigos largos de leer a mano).
// Devuelve si funciono para que quien llama decida si avisar del error.
export async function copiarTexto(texto) {
    try {
        await navigator.clipboard.writeText(texto);
        return true;
    } catch {
        return false;
    }
}

export function alternar() {
    const raiz = document.documentElement;
    const oscuro = raiz.getAttribute('data-bs-theme') !== 'dark';

    raiz.setAttribute('data-bs-theme', oscuro ? 'dark' : 'light');

    try {
        localStorage.setItem('seepos.tema', oscuro ? 'dark' : 'light');
    } catch {
        // Sin almacenamiento, el cambio dura lo que la pagina.
    }

    return oscuro;
}

export function esOscuro() {
    return document.documentElement.getAttribute('data-bs-theme') === 'dark';
}

export function esPantallaPequena() {
    return window.matchMedia('(max-width: 991.98px)').matches;
}

// Fecha y hora locales del equipo que usa el navegador (no del servidor).
export function obtenerFechaHoraEquipo() {
    return new Date().toISOString();
}

// Hora local de pared del equipo, sin pasarla a UTC.
export function descargarTexto(nombre, texto) {
    const blob = new Blob([texto], { type: "text/csv;charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const enlace = document.createElement("a");
    enlace.href = url;
    enlace.download = nombre;
    enlace.click();
    URL.revokeObjectURL(url);
}

export function obtenerMarcaEquipo() {
    const d = new Date();
    const p = (n) => String(n).padStart(2, "0");
    return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
}

// La clave interna nunca debe terminar en el buscador del menú si el navegador
// restaura o mueve el foco durante un cambio de renderizado.
export function limpiarBusquedaMenu() {
    const limpiar = () => {
        const buscador = document.getElementById('buscador-menu');
        if (!buscador || !buscador.value) return;

        // Si Blazor ya renderizó el botón, usar su propio evento mantiene también
        // vacío el estado C# (_busqueda), no solo el valor visual del input.
        const botonLimpiar = buscador.parentElement?.querySelector(
            'button[aria-label="Limpiar búsqueda"]');
        if (botonLimpiar) {
            botonLimpiar.click();
            return;
        }

        buscador.value = '';
        buscador.dispatchEvent(new InputEvent('input', {
            bubbles: true,
            inputType: 'insertText',
            data: null,
        }));
    };

    limpiar();
    // La restauración de foco/autorrelleno puede ocurrir justo después de la
    // actualización interactiva. Repetir tras el render impide que una clave
    // interna termine como texto del filtro del menú.
    window.setTimeout(limpiar, 50);
}

// Mantiene visible el encabezado que el usuario acaba de desplegar. El menú es
// el único contenedor que se mueve y solo lo hace si el elemento quedó fuera de
// su área visible; no altera el desplazamiento de la pantalla de trabajo.
export function desplazarMenuAVista(elementoOId) {
    const elemento = typeof elementoOId === 'string'
        ? document.getElementById(elementoOId)
        : elementoOId;
    const lista = elemento?.closest?.('.seepos-lista-menu');

    if (!elemento || !lista) {
        return;
    }

    const limite = lista.getBoundingClientRect();
    const item = elemento.getBoundingClientRect();
    const margen = 12;
    let destino = lista.scrollTop;

    if (item.bottom > limite.bottom - margen) {
        destino += item.bottom - limite.bottom + margen;
    } else if (item.top < limite.top + margen) {
        destino -= limite.top - item.top + margen;
    }

    if (destino !== lista.scrollTop) {
        // Sin animacion: un scroll "smooth" que queda a mitad de camino cuando
        // Blazor vuelve a parchear el DOM justo despues (p. ej. al alternar otra
        // rama enseguida) deja al navegador pintando un cuadro en blanco aunque
        // el DOM ya sea correcto - visto tanto en Chrome real como en Playwright.
        lista.scrollTo({ top: destino, behavior: 'instant' });
    }
}

// ---------------------------------------------------------------------------
// Mensajes (IServicioDialogos) sobre un formulario modal abierto.
//
// Havit solo admite un modal a la vez: HxModal.show() cierra el que estaba abierto
// (window.modalElement). Por eso un mensaje de error/validacion cerraba tambien el
// formulario y el usuario perdia lo que habia escrito (UAT F-13). Mientras el mensaje
// esta abierto se "esconde" el formulario de esa referencia para que Havit no lo cierre;
// al cerrarse el mensaje se devuelve la referencia, la trampa de foco y el bloqueo de scroll.
// ---------------------------------------------------------------------------
let modalBajoMensaje = null;

export function modalesAntesDeMensaje() {
    const abierto = window.modalElement;
    if (!abierto || !abierto.classList.contains('show')) {
        modalBajoMensaje = null;
        return;
    }
    modalBajoMensaje = abierto;
    window.modalElement = null;
    // Sin esto el foco del formulario se "roba" de vuelta e impide teclear/pulsar en el mensaje.
    window.bootstrap?.Modal.getInstance(abierto)?._focustrap?.deactivate();
}

export function modalesDespuesDeMensaje() {
    const abierto = modalBajoMensaje;
    modalBajoMensaje = null;
    if (!abierto || !abierto.isConnected || !abierto.classList.contains('show')) return;
    window.modalElement = abierto;
    window.bootstrap?.Modal.getInstance(abierto)?._focustrap?.activate();
    // Al cerrarse el mensaje, Bootstrap quito el bloqueo de scroll del body aunque el formulario sigue abierto.
    document.body.classList.add('modal-open');
}
