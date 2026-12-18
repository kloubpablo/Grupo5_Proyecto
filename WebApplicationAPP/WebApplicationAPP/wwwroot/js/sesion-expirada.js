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
    // Se mantiene una sola consulta activa aunque coincidan el temporizador y el regreso a la pestaña.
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
            // El servidor determina si la sesión sigue activa. El navegador solo programa la siguiente consulta.
            if (state.activa === false) {
                showExpired();
            } else if (state.activa === true && Number.isFinite(state.restanteMs)) {
                // Se acorta la espera al acercarse el vencimiento y se evita consultar continuamente el servidor.
                nextCheck = Math.max(250, Math.min(15000, state.restanteMs));
            }
        } catch {
            // Si falla la red se conserva la vista y se vuelve a comprobar el estado después.
        } finally {
            pending = false;
            if (!dialog.open) timer = window.setTimeout(checkExpiration, nextCheck);
        }
    };

    window.addEventListener('pageshow', event => {
        if (event.persisted) {
            // Al volver desde la caché del navegador, se bloquea la interacción hasta que el servidor valide la página.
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
