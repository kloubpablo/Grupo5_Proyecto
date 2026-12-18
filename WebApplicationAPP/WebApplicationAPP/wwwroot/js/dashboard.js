
document.addEventListener("DOMContentLoaded", function () {

    // ==========================================
    // CONFIGURACION
    // ==========================================

    const INTERVALO_ACTUALIZACION = 60000;

    const botonActualizar = document.getElementById(
        "btnActualizarDashboard"
    );

    let actualizando = false;

    // ==========================================
    // ACTUALIZAR DASHBOARD
    // ==========================================

    // El botón y el temporizador comparten esta función para impedir dos recargas simultáneas.
    function actualizarDashboard() {

        if (actualizando) {
            return;
        }

        // Se evita actualizar una pestaña oculta.
        if (document.visibilityState !== "visible") {
            return;
        }

        actualizando = true;

        if (botonActualizar) {

            botonActualizar.disabled = true;

            botonActualizar.innerHTML = `
                <i class="bi bi-arrow-clockwise"></i>
                Actualizando...
            `;
        }

        // La recarga vuelve a calcular los indicadores con los permisos de la sesión actual.
        window.location.reload();
    }

    // ==========================================
    // BOTON ACTUALIZAR
    // ==========================================

    if (botonActualizar) {

        botonActualizar.addEventListener(
            "click",
            actualizarDashboard
        );

    }

    // ==========================================
    // ACTUALIZACION AUTOMATICA
    // ==========================================

    setInterval(function () {

        actualizarDashboard();

    }, INTERVALO_ACTUALIZACION);

});
