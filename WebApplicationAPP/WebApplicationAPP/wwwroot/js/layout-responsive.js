/* Yampi: menu por espacio real. No clona enlaces ni modifica permisos. */
(() => {
  'use strict';
  document.addEventListener('DOMContentLoaded', () => {
    const nav = document.getElementById('nav');
    const brand = nav?.querySelector('.yampi-nav-brand');
    const primary = document.getElementById('yampiPrimaryNav');
    const actions = nav?.querySelector('.yampi-priority-actions');
    const moreWrap = document.getElementById('yampiMoreWrap');
    const moreToggle = document.getElementById('yampiMenuToggle');
    const moreMenu = document.getElementById('yampiMenu');
    const backdrop = document.getElementById('yampiNavBackdrop');
    const isPhone = () => window.matchMedia('(max-width: 767px)').matches;
    const profileToggle = document.getElementById('yampiProfileToggle');
    const profileMenu = document.getElementById('yampiProfileMenu');
    const fotoPerfil = document.getElementById('yampiFotoPerfil');
    if (fotoPerfil) {
      // Las iniciales permanecen debajo de la foto si la cuenta no tiene imagen.
      fotoPerfil.addEventListener('load', () => { fotoPerfil.hidden = false; });
      fotoPerfil.addEventListener('error', () => { fotoPerfil.hidden = true; });
      // En Mi perfil se reutiliza la vista previa de perfil.js.
      if (!document.getElementById('perfilPagina')) {
        fotoPerfil.src = fotoPerfil.dataset.fotoUrl;
      }
    }
    const controlsToggle = document.getElementById('yampiControlsToggle');
    const controlsMenu = document.getElementById('yampiControlsMenu');
    if (!nav || !brand || !primary || !actions || !moreWrap || !moreToggle || !moreMenu) return;

    // Los elementos llegan del servidor filtrados por rol. Mover, nunca clonar.
    const items = Array.from(primary.children);
    let pending = false;
    const setOpen = (button, panel, open) => {
      if (!button || !panel) return;
      panel.hidden = !open;
      button.setAttribute('aria-expanded', String(open));
    };
    const setMobileOverlay = open => {
      if (backdrop) backdrop.hidden = !open;
      document.body.classList.toggle('yampi-mobile-nav-open', Boolean(open && isPhone()));
    };
    const closeMore = () => {
      setOpen(moreToggle, moreMenu, false);
      setMobileOverlay(false);
    };
    const closeProfile = () => setOpen(profileToggle, profileMenu, false);
    const closeControls = () => setOpen(controlsToggle, controlsMenu, false);
    const closeAll = () => { closeControls(); closeMore(); closeProfile(); };
    const value = s => parseFloat(s) || 0;
    const widthWithMargins = element => {
      const style = getComputedStyle(element);
      return element.getBoundingClientRect().width + value(style.marginLeft) + value(style.marginRight);
    };
    const primaryWidth = () => {
      const gap = value(getComputedStyle(primary).columnGap);
      const children = Array.from(primary.children);
      return children.reduce((sum, child) => sum + widthWithMargins(child), 0)
        + Math.max(0, children.length - 1) * gap;
    };
    const availableWidth = () => {
      const style = getComputedStyle(nav);
      const contentWidth = nav.clientWidth - value(style.paddingLeft) - value(style.paddingRight);
      const gap = value(style.columnGap);
      // margin-left:auto de acciones es espacio flexible, NO ancho reservado.
      return Math.max(0, contentWidth - brand.getBoundingClientRect().width - actions.getBoundingClientRect().width - gap * 2 - 6);
    };

    function relayout() {
      closeAll();
      // Se restablece el orden original antes de medir para recuperar enlaces cuando vuelve a haber espacio.
      moreWrap.hidden = true;
      items.forEach(item => primary.appendChild(item));

      // En teléfonos se trasladan todos los accesos al panel lateral.
      // El servidor ya filtró las opciones según el rol y los permisos.
      if (isPhone()) {
        items.forEach(item => moreMenu.appendChild(item));
        moreWrap.hidden = false;
        return;
      }

      // En escritorio se mueven los últimos enlaces hasta que los restantes caben en la barra.
      if (primaryWidth() <= availableWidth()) return;
      moreWrap.hidden = false; // Ahora el calculo ya reserva espacio para la hamburguesa.
      for (let i = items.length - 1; i >= 0 && primaryWidth() > availableWidth(); i--) {
        moreMenu.prepend(items[i]);
      }
      if (!moreMenu.children.length) moreWrap.hidden = true;
    }
    // Los cambios de tamaño sucesivos se agrupan en una medición por fotograma.
    const schedule = () => {
      if (pending) return;
      pending = true;
      requestAnimationFrame(() => { pending = false; relayout(); });
    };

    moreToggle.addEventListener('click', e => {
      e.stopPropagation();
      const open = moreMenu.hidden;
      closeAll();
      setOpen(moreToggle, moreMenu, open);
      if (isPhone()) setMobileOverlay(open);
    });
    backdrop?.addEventListener('click', closeAll);
    profileToggle?.addEventListener('click', e => {
      e.stopPropagation();
      const open = profileMenu.hidden;
      closeAll();
      setOpen(profileToggle, profileMenu, open);
    });
    controlsToggle?.addEventListener('click', e => {
      e.stopPropagation();
      const open = controlsMenu.hidden;
      closeControls();
      closeProfile();
      // No cerrar hamburguesa si este submenu esta dentro de ella.
      if (!controlsToggle.closest('#yampiMenu')) closeMore();
      setOpen(controlsToggle, controlsMenu, open);
    });
    document.addEventListener('click', e => {
      if (!(e.target instanceof Element)) return;
      if (!e.target.closest('.yampi-more-wrap')) closeMore();
      if (!e.target.closest('.yampi-profile-slot')) closeProfile();
      if (!e.target.closest('.yampi-controls-item')) closeControls();
    });
    document.addEventListener('keydown', e => {
      if (e.key !== 'Escape') return;
      const focus = !controlsMenu?.hidden ? controlsToggle
        : !moreMenu.hidden ? moreToggle
        : !profileMenu?.hidden ? profileToggle : null;
      closeAll();
      focus?.focus();
    });
    moreMenu.addEventListener('click', e => {
      if (e.target.closest('a')) closeAll();
    });
    window.addEventListener('resize', schedule, {passive:true});
    window.addEventListener('pageshow', schedule);
    if (document.fonts?.ready) document.fonts.ready.then(schedule);
    if (typeof ResizeObserver !== 'undefined') {
      const observer = new ResizeObserver(schedule);
      observer.observe(nav);
    }
    relayout();
  });
})();

/* Tarjetas de datos para todas las tablas renderizadas dentro del layout principal.
   Las cabeceras originales siguen siendo semanticas y se conservan para escritorio. */
(() => {
  'use strict';
  function prepararTablas() {
    const main = document.getElementById('main');
    if (!main) return;
    main.querySelectorAll('table').forEach(table => {
      // Citas ya ofrece sus propias tarjetas para teléfonos.
      if (table.matches('.agenda-table') || table.closest('.yc-mobile-only')) return;
      const headings = Array.from(table.querySelectorAll(':scope > thead > tr:last-child > th'));
      if (!headings.length) return;
      const labels = headings.map((th,i) => th.textContent.trim().replace(/\s+/g,' ') || `Dato ${i+1}`);
      table.classList.add('yampi-mobile-cards');
      table.querySelectorAll(':scope > tbody > tr').forEach(row => {
        const cells = Array.from(row.children).filter(c => c.matches('td,th'));
        let indice = 0;
        cells.forEach(td => {
          // Las celdas combinadas ocupan varias columnas y desplazan el encabezado que corresponde a la siguiente.
          const colspan = Number(td.getAttribute('colspan') || 1);
          if (colspan > 1) td.dataset.yampiFull = 'true';
          else if (td.dataset.yampiLabel !== (labels[indice] || `Dato ${indice+1}`)) {
            td.dataset.yampiLabel = labels[indice] || `Dato ${indice+1}`;
          }
          indice += colspan;
        });
      });
    });
  }
  let pending=false;
  const agendar=()=>{if(pending)return;pending=true;requestAnimationFrame(()=>{pending=false;prepararTablas();});};
  const comenzar=()=>{
    prepararTablas();
    const main=document.getElementById('main');
    if (main && window.MutationObserver) {
      // También se preparan las filas añadidas por los formularios AJAX después de la carga inicial.
      const observer = new MutationObserver(agendar);
      observer.observe(main,{childList:true,subtree:true});
    }
  };
  if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',comenzar,{once:true});
  else comenzar();
})();

