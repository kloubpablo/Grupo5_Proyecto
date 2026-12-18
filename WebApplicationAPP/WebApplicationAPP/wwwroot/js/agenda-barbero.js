/* Yampi | Registro presencial por pasos. Todas las validaciones se repiten en el servidor. */
document.addEventListener("DOMContentLoaded", () => {
  "use strict";
  const $ = id => document.getElementById(id);
  const form = $("formIngresoPresencial");
  if (!form) return;
  const nombre = $("nombreCliente"), telefono = $("telefonoCliente");
  const fecha = $("fechaIngreso"), barbero = $("ingresoBarbero");
  const hora = $("horaIngreso"), turnos = $("horariosIngresoVisual");
  const ampliar = $("ampliarHorariosIngreso"), mensaje = $("ingresoDisponibilidadMensaje");
  const error = $("ingresoError"), anterior = $("ingresoAnterior");
  const continuar = $("ingresoContinuar"), confirmar = $("ingresoConfirmar");
  const secciones = [...form.querySelectorAll("[data-paso]")];
  const indicadores = [...form.querySelectorAll("[data-paso-indicador]")];
  const domingo = form.dataset.domingo === "true";
  const limiteInicial = 12;
  let paso = 1, disponibles = [], mostrarTodos = false, peticion = 0;

  const mostrarError = msg => { error.textContent = msg || ""; error.hidden = !msg; };
  const aviso = (msg, fallo = false) => {
    if (!mensaje) return;
    mensaje.textContent = msg;
    mensaje.classList.toggle("is-error", fallo);
  };
  // El formulario puede traer un barbero fijo o permitir que el administrador lo elija.
  const barberId = () => barbero?.value || form.dataset.barberoId || "";
  const barberNombre = () => barbero?.selectedOptions?.[0]?.textContent?.trim() || "Tu barbero";
  const esTelefonoValido = () => {
    const raw = telefono.value.trim();
    return !raw || /^\d{8,15}$/.test(raw.replace(/[\s()+-]/g, ""));
  };
  const setResumen = () => {
    const content = {
      ingresoResumenCliente: nombre.value.trim() || "—",
      ingresoResumenTelefono: telefono.value.trim() || "No indicado",
      ingresoResumenBarbero: barberNombre(),
      ingresoResumenFecha: fecha.value || "—",
      ingresoResumenHora: hora.value || "—"
    };
    Object.entries(content).forEach(([id,val]) => { if ($(id)) $(id).textContent = val; });
  };
  // Cada paso actualiza el indicador accesible y muestra solo las acciones válidas para esa etapa.
  const actualizarPaso = nuevo => {
    paso = nuevo;
    secciones.forEach(s => {s.hidden = Number(s.dataset.paso) !== paso;});
    indicadores.forEach(i => {
      const n = Number(i.dataset.pasoIndicador);
      i.classList.toggle("is-active", n === paso);
      i.classList.toggle("is-complete", n < paso);
      if (n === paso) i.setAttribute("aria-current", "step"); else i.removeAttribute("aria-current");
    });
    anterior.hidden = paso === 1;
    continuar.hidden = paso === 4;
    confirmar.hidden = paso !== 4;
    confirmar.disabled = domingo || !hora.value;
    mostrarError("");
    // Se reconstruye el resumen al volver a la confirmación para reflejar cualquier cambio previo.
    if (paso === 4) setResumen();
    if (paso === 3) cargarDisponibilidad();
    form.querySelector(`[data-paso="${paso}"]`)?.scrollIntoView?.({block:"nearest",behavior:"auto"});
  };
  // La lista abreviada y la ampliada comparten la selección que se enviará al servidor.
  const dibujarTurnos = () => {
    if (!turnos) return;
    turnos.replaceChildren();
    disponibles.slice(0, mostrarTodos ? disponibles.length : limiteInicial).forEach(valor => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.textContent = valor;
      btn.setAttribute("aria-pressed", String(hora.value === valor));
      btn.addEventListener("click", () => {
        hora.value = valor;
        turnos.querySelectorAll("button").forEach(b => b.setAttribute("aria-pressed", String(b.textContent === valor)));
        aviso(`Horario seleccionado: ${valor}`);
        mostrarError("");
      });
      turnos.appendChild(btn);
    });
    ampliar.hidden = disponibles.length <= limiteInicial;
    if (!ampliar.hidden) ampliar.textContent = mostrarTodos ? "Mostrar menos" : `Ver ${disponibles.length - limiteInicial} turnos más`;
  };
  async function cargarDisponibilidad() {
    const actual = ++peticion;
    hora.value = ""; disponibles = []; mostrarTodos = false; dibujarTurnos();
    if (domingo) { aviso("La barbería está cerrada los domingos. Reserva otro día desde Citas.", true); return; }
    if (!barberId()) { aviso("Selecciona un barbero para ver los turnos.", true); return; }
    if (fecha.value !== form.dataset.hoy) { aviso("El ingreso presencial solo se registra hoy.", true); return; }
    if (!form.dataset.ocupadosUrl) { aviso("No se encontró la ruta de horarios.", true); return; }
    aviso("Consultando turnos disponibles...");
    try {
      const url = new URL(form.dataset.ocupadosUrl, document.baseURI);
      url.searchParams.set("fecha", fecha.value);
      url.searchParams.set("idBarbero", barberId());
      const response = await fetch(url, {credentials:"same-origin", cache:"no-store", headers:{Accept:"application/json"}});
      const data = await response.json().catch(() => ({}));
      // Una respuesta anterior puede llegar después de cambiar de barbero. Solo se aplica la consulta vigente.
      if (actual !== peticion) return;
      if (!response.ok) throw new Error(data.error || "No se pudo consultar la disponibilidad.");
      if (!Array.isArray(data.horariosPermitidos))
        throw new Error("La respuesta de horarios no es válida. Actualiza la página e inicia sesión si es necesario.");
      disponibles = data.horariosPermitidos;
      dibujarTurnos();
      aviso(data.mensaje || (disponibles.length ? `${disponibles.length} turnos libres para hoy.` : "No quedan turnos disponibles para hoy."), !disponibles.length);
    } catch (e) {
      if (actual !== peticion) return;
      dibujarTurnos();
      aviso(e.message || "No se pudo consultar la disponibilidad.", true);
    }
  }
  continuar?.addEventListener("click", () => {
    mostrarError("");
    if (domingo) {mostrarError("Hoy domingo la barbería está cerrada. Para otro día usa Citas.");return;}
    if (paso === 1) {
      if (nombre.value.trim().length < 2 || nombre.value.trim().length > 100) { mostrarError("Escribe el nombre completo del cliente (2 a 100 caracteres)."); nombre.focus(); return; }
      if (!esTelefonoValido()) {mostrarError("El teléfono debe tener entre 8 y 15 dígitos o dejarse vacío.");telefono.focus();return;}
    }
    if (paso === 2 && !barberId()) {mostrarError("Selecciona un barbero antes de continuar.");barbero?.focus();return;}
    if (paso === 3 && (!hora.value || !disponibles.includes(hora.value))) {mostrarError("Selecciona uno de los horarios libres.");return;}
    actualizarPaso(Math.min(4, paso+1));
  });
  anterior?.addEventListener("click", () => actualizarPaso(Math.max(1,paso-1)));
  ampliar?.addEventListener("click", () => {mostrarTodos = !mostrarTodos; dibujarTurnos();});
  barbero?.addEventListener("change", () => {hora.value=""; disponibles=[];dibujarTurnos();});
  // Antes de enviar se exige que la hora elegida siga en la última lista de turnos disponibles.
  form.addEventListener("submit", e => {
    if (paso !== 4 || domingo || !hora.value || !disponibles.includes(hora.value) || !barberId() || !esTelefonoValido() || nombre.value.trim().length < 2) {
      e.preventDefault(); mostrarError("Revisa los datos y selecciona un horario disponible.");return;
    }
    confirmar.disabled = true;
    confirmar.textContent = "Registrando...";
  });
  actualizarPaso(1);
});
