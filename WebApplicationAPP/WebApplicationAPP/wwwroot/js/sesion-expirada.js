(() => {
    'use strict';

    const dialog = document.getElementById('sesionExpirada');
    if (!dialog) return;

    dialog.addEventListener('cancel', event => event.preventDefault());
    const showExpired = () => {
        if (!dialog.open) dialog.showModal();
    };

    if (dialog.dataset.expired === 'true') {
        showExpired();
        return;
    }

    let pending = false;
    let timer;
    const checkExpiration = async () => {
        if (pending || dialog.open) return;
        pending = true;
        window.clearTimeout(timer);
        let nextCheck = 5000;
        try {
            const response = await fetch(dialog.dataset.statusUrl, {
                credentials: 'same-origin',
                cache: 'no-store',
                headers: { Accept: 'application/json' }
            });
            if (!response.ok) return;
            const state = await response.json();
            // Solo el servidor decide si la sesion sigue autenticada.
            if (state.activa === false) {
                showExpired();
            } else if (state.activa === true && Number.isFinite(state.restanteMs)) {
                nextCheck = Math.max(250, Math.min(15000, state.restanteMs));
            }
        } catch {
            // Una falla de red no demuestra que la sesion haya expirado.
        } finally {
            pending = false;
            if (!dialog.open) timer = window.setTimeout(checkExpiration, nextCheck);
        }
    };

    window.addEventListener('pageshow', event => {
        if (event.persisted) {
            // Al volver con Atras, validar de nuevo la pagina en el servidor.
            document.documentElement.inert = true;
            window.location.reload();
            return;
        }
        checkExpiration();
    });
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') checkExpiration();
    });
    checkExpiration();
})();
