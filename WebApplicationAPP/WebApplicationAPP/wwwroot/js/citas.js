document.addEventListener("DOMContentLoaded", function () {

    // =====================================================

    // FECHA ACTUAL

    // =====================================================

    // Las fechas mínimas se calculan con el calendario de Costa Rica aunque el dispositivo esté en otra zona.

    const partesCR = new Intl.DateTimeFormat("en-US", {

        timeZone: "America/Costa_Rica",

        year: "numeric",

        month: "numeric",

        day: "numeric"

    }).formatToParts(new Date());

    function parteCR(tipo) {

        return Number(

            partesCR.find(p => p.type === tipo).value

        );

    }

    const hoy = new Date(

        parteCR("year"),

        parteCR("month") - 1,

        parteCR("day")

    );

    const hoyDia = hoy.getDate();

    const hoyMes = hoy.getMonth() + 1;

    const hoyAnio = hoy.getFullYear();

    // =====================================================

    // ELEMENTOS CREAR CITA

    // =====================================================

    const fechaHidden = document.getElementById("fecha");

    const horaFinal = document.getElementById("horaFinal");

    const btnHoy = document.getElementById("btnHoy");

    // =====================================================

    // ELEMENTOS HORARIOS

    // =====================================================

    const scheduleDia = document.querySelector('[data-name="scheduleDia"]');

    const scheduleMes = document.querySelector('[data-name="scheduleMes"]');

    const scheduleAnio = document.querySelector('[data-name="scheduleAnio"]');

    const fechaHorarios = document.getElementById("fechaHorarios");

    const btnHoyHorarios = document.getElementById("btnHoyHorarios");

    // =====================================================

    // ELEMENTOS EDITAR CITA

    // =====================================================

    const editDrawerContainer =

        document.getElementById("editDrawerContainer");

    const editIdBadge =

        document.getElementById("editIdBadge");

    const editInputIdCita =

        document.getElementById("editInputIdCita");

    const editInputIdCliente =

        document.getElementById("editInputIdCliente");

    const editNombreCliente =

        document.getElementById("editNombreCliente");

    const editAvatarCliente =

        document.getElementById("editAvatarCliente");

    const editFecha =

        document.getElementById("editFecha");

    const editHoraFinal =

        document.getElementById("editHoraFinal");

    const btnHoyEdit =

        document.getElementById("btnHoyEdit");

    // =====================================================

    // NOMBRES DE MESES

    // =====================================================

    const nombresMeses = [

        "",

        "Enero",

        "Febrero",

        "Marzo",

        "Abril",

        "Mayo",

        "Junio",

        "Julio",

        "Agosto",

        "Septiembre",

        "Octubre",

        "Noviembre",

        "Diciembre"

    ];

    // =====================================================

    // TODOS LOS SELECTORES

    // =====================================================

    const selectores = document.querySelectorAll(".custom-select");

    // =====================================================

    // CERRAR SELECTORES

    // =====================================================

    function cerrarTodos(excepto = null) {

        selectores.forEach(function (selector) {

            if (selector !== excepto) {

                selector.classList.remove("open");

            }

        });

    }

    // =====================================================

    // OBTENER SELECTOR

    // =====================================================

    function obtenerSelector(nombre) {

        return document.querySelector(

            `.custom-select[data-name="${nombre}"]`

        );

    }

    // =====================================================

    // OBTENER VALOR

    // =====================================================

    function obtenerValor(nombre) {

        const selector = obtenerSelector(nombre);

        return selector?.dataset.value || "";

    }

    // =====================================================

    // ESTABLECER VALOR

    // =====================================================

    function establecerValor(nombre, valor) {

        const selector = obtenerSelector(nombre);

        if (!selector) {

            return;

        }

        // Los atributos de las opciones pueden representar el mismo día como 7 o como 07.
        const strValor = String(valor);

        const opcion =

            selector.querySelector(

                `.custom-select-menu button[data-value="${strValor}"]`

            ) ||

            selector.querySelector(

                `.custom-select-menu button[data-value="${strValor.padStart(2, "0")}"]`

            );

        if (!opcion || opcion.disabled) {

            return;

        }

        selector.dataset.value = opcion.dataset.value;

        const texto =

            selector.querySelector(".custom-select-value");

        if (texto) {

            texto.textContent = opcion.textContent.trim();

        }

        selector.classList.add("has-value");

        selector

            .querySelectorAll(".custom-select-menu button")

            .forEach(function (boton) {

                boton.classList.toggle(

                    "selected",

                    boton === opcion

                );

            });

    }

    // =====================================================

    // LIMPIAR SELECTOR

    // =====================================================

    function limpiarSelector(nombre, texto) {

        const selector = obtenerSelector(nombre);

        if (!selector) {

            return;

        }

        selector.dataset.value = "";

        const valSpan =

            selector.querySelector(".custom-select-value");

        if (valSpan) {

            valSpan.textContent = texto;

        }

        selector.classList.remove("has-value");

        selector

            .querySelectorAll(".custom-select-menu button")

            .forEach(function (boton) {

                boton.classList.remove("selected");

            });

    }

    // =====================================================

    // CREAR CITA

    // =====================================================

    const selectorAnio = obtenerSelector("anio");

    if (selectorAnio) {

        const menu =

            selectorAnio.querySelector(".custom-select-menu");

        if (menu) {

            menu.innerHTML = "";

            for (

                let anio = hoyAnio;

                anio <= hoyAnio + 2;

                anio++

            ) {

                const boton =

                    document.createElement("button");

                boton.type = "button";

                boton.dataset.value = anio;

                boton.textContent = anio;

                menu.appendChild(boton);

            }

        }

    }

    // =====================================================

    // MESES CREAR CITA

    // =====================================================

    function actualizarMesesCita() {

        const anio =

            parseInt(obtenerValor("anio"));

        const selectorMes =

            obtenerSelector("mes");

        if (!selectorMes) {

            return;

        }

        const menu =

            selectorMes.querySelector(".custom-select-menu");

        // Al reconstruir las opciones se conserva el mes anterior solo si sigue disponible en el año elegido.
        const mesAnterior =

            parseInt(selectorMes.dataset.value);

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        if (!anio) {

            limpiarSelector("mes", "Mes");

            limpiarSelector("dia", "Día");

            return;

        }

        const primerMes =

            anio === hoyAnio

                ? hoyMes

                : 1;

        for (

            let mes = primerMes;

            mes <= 12;

            mes++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = mes;

            boton.textContent = nombresMeses[mes];

            menu.appendChild(boton);

        }

        if (

            mesAnterior &&

            mesAnterior >= primerMes &&

            mesAnterior <= 12

        ) {

            establecerValor("mes", mesAnterior);

        } else {

            limpiarSelector("mes", "Mes");

            limpiarSelector("dia", "Día");

        }

    }

    // =====================================================

    // DIAS CREAR CITA

    // =====================================================

    // La cantidad de días depende del mes y del año, incluidos los años bisiestos.
    function actualizarDiasCita() {

        const anio =

            parseInt(obtenerValor("anio"));

        const mes =

            parseInt(obtenerValor("mes"));

        const selectorDia =

            obtenerSelector("dia");

        if (!selectorDia) {

            return;

        }

        const menu =

            selectorDia.querySelector(".custom-select-menu");

        const diaAnterior =

            parseInt(selectorDia.dataset.value);

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        if (!anio || !mes) {

            limpiarSelector("dia", "Día");

            validarFechaCita();

            return;

        }

        const cantidadDias =

            new Date(anio, mes, 0).getDate();

        let primerDia =

            anio === hoyAnio && mes === hoyMes

                ? hoyDia

                : 1;

        for (

            let dia = primerDia;

            dia <= cantidadDias;

            dia++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = dia;

            boton.textContent =

                String(dia).padStart(2, "0");

            // No incluir domingos en la lista de fechas.
            const esDomingo = new Date(anio, mes - 1, dia).getDay() === 0;
            if (!esDomingo) {
                menu.appendChild(boton);
            }

        }

        if (

            diaAnterior &&

            diaAnterior >= primerDia &&

            diaAnterior <= cantidadDias

        ) {

            establecerValor("dia", diaAnterior);

        } else {

            limpiarSelector("dia", "Día");

        }

        validarFechaCita();

    }

    // =====================================================

    // VALIDAR FECHA CREAR

    // =====================================================

    // La fecha se envía al controlador como un solo valor ISO construido a partir de los tres selectores.
    function validarFechaCita() {

        if (!fechaHidden) {

            return;

        }

        const dia =

            parseInt(obtenerValor("dia"));

        const mes =

            parseInt(obtenerValor("mes"));

        const anio =

            parseInt(obtenerValor("anio"));

        if (!dia || !mes || !anio) {

            fechaHidden.value = "";

            return;

        }

        fechaHidden.value =

            `${anio}-${String(mes).padStart(2, "0")}-${String(dia).padStart(2, "0")}`;

    }

    // =====================================================

    // VALIDAR HORA CREAR

    // =====================================================

    function actualizarHora() {

        if (!horaFinal) {

            return;

        }

        const hora =

            obtenerValor("hora");

        const minuto =

            obtenerValor("minuto");

        if (!hora || !minuto) {

            horaFinal.value = "";

            return;

        }

        horaFinal.value =

            `${String(hora).padStart(2, "0")}:${String(minuto).padStart(2, "0")}`;

    }

    // =====================================================

    // BOTON HOY - CREAR

    // =====================================================

    if (btnHoy) {

        btnHoy.addEventListener("click", function () {

            establecerValor("anio", hoyAnio);

            actualizarMesesCita();

            establecerValor("mes", hoyMes);

            actualizarDiasCita();

            establecerValor("dia", hoyDia);

            validarFechaCita();

        });

    }

    // =====================================================

    // EDITAR CITA - AÑOS

    // =====================================================

    function crearAniosEdit(anioInicial) {

        const selector =

            obtenerSelector("editAnio");

        if (!selector) {

            return;

        }

        const menu =

            selector.querySelector(".custom-select-menu");

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        const minAnio =

            Math.min(

                hoyAnio,

                anioInicial || hoyAnio

            );

        for (

            let anio = minAnio;

            anio <= hoyAnio + 2;

            anio++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = anio;

            boton.textContent = anio;

            menu.appendChild(boton);

        }

    }

    // =====================================================

    // EDITAR CITA - MESES

    // =====================================================

    function actualizarMesesEdit() {

        const anio =

            parseInt(obtenerValor("editAnio"));

        const selector =

            obtenerSelector("editMes");

        if (!selector) {

            return;

        }

        const menu =

            selector.querySelector(".custom-select-menu");

        const mesAnterior =

            parseInt(selector.dataset.value);

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        if (!anio) {

            return;

        }

        let primerMes = 1;

        if (anio === hoyAnio) {

            primerMes = hoyMes;

            if (

                mesAnterior &&

                mesAnterior < hoyMes

            ) {

                primerMes = mesAnterior;

            }

        }

        for (

            let mes = primerMes;

            mes <= 12;

            mes++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = mes;

            boton.textContent = nombresMeses[mes];

            menu.appendChild(boton);

        }

        if (

            mesAnterior &&

            mesAnterior >= primerMes &&

            mesAnterior <= 12

        ) {

            establecerValor(

                "editMes",

                mesAnterior

            );

        } else {

            limpiarSelector(

                "editMes",

                "Mes"

            );

            limpiarSelector(

                "editDia",

                "Día"

            );

        }

    }

    // =====================================================

    // EDITAR CITA - DIAS

    // =====================================================

    // El editor recalcula los días al cambiar el año o el mes para evitar conservar una fecha imposible.
    function actualizarDiasEdit() {

        const anio =

            parseInt(obtenerValor("editAnio"));

        const mes =

            parseInt(obtenerValor("editMes"));

        const selector =

            obtenerSelector("editDia");

        if (!selector) {

            return;

        }

        const menu =

            selector.querySelector(".custom-select-menu");

        const diaAnterior =

            parseInt(selector.dataset.value);

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        if (!anio || !mes) {

            validarFechaEdit();

            return;

        }

        const cantidadDias =

            new Date(anio, mes, 0).getDate();

        let primerDia = 1;

        if (

            anio === hoyAnio &&

            mes === hoyMes

        ) {

            primerDia = hoyDia;

            if (

                diaAnterior &&

                diaAnterior < hoyDia

            ) {

                primerDia = diaAnterior;

            }

        }

        for (

            let dia = primerDia;

            dia <= cantidadDias;

            dia++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = dia;

            boton.textContent =

                String(dia).padStart(2, "0");

            // No incluir domingos en la lista de fechas.
            const esDomingo = new Date(anio, mes - 1, dia).getDay() === 0;
            if (!esDomingo) {
                menu.appendChild(boton);
            }

        }

        if (

            diaAnterior &&

            diaAnterior >= primerDia &&

            diaAnterior <= cantidadDias

        ) {

            establecerValor(

                "editDia",

                diaAnterior

            );

        } else {

            limpiarSelector(

                "editDia",

                "Día"

            );

        }

        validarFechaEdit();

    }

    // =====================================================

    // EDITAR CITA - FECHA

    // =====================================================

    function validarFechaEdit() {

        if (!editFecha) {

            return;

        }

        const dia =

            parseInt(obtenerValor("editDia"));

        const mes =

            parseInt(obtenerValor("editMes"));

        const anio =

            parseInt(obtenerValor("editAnio"));

        if (!dia || !mes || !anio) {

            editFecha.value = "";

            return;

        }

        editFecha.value =

            `${anio}-${String(mes).padStart(2, "0")}-${String(dia).padStart(2, "0")}`;

    }

    // =====================================================

    // EDITAR CITA - HORA

    // =====================================================

    function actualizarHoraEdit() {

        if (!editHoraFinal) {

            return;

        }

        const hora =

            obtenerValor("editHora");

        const minuto =

            obtenerValor("editMinuto");

        if (!hora || !minuto) {

            editHoraFinal.value = "";

            return;

        }

        editHoraFinal.value =

            `${String(hora).padStart(2, "0")}:${String(minuto).padStart(2, "0")}`;

    }

    // =====================================================

    // BOTON HOY - EDITAR

    // =====================================================

    if (btnHoyEdit) {

        btnHoyEdit.addEventListener("click", function () {

            establecerValor(

                "editAnio",

                hoyAnio

            );

            actualizarMesesEdit();

            establecerValor(

                "editMes",

                hoyMes

            );

            actualizarDiasEdit();

            establecerValor(

                "editDia",

                hoyDia

            );

            validarFechaEdit();

        });

    }

    // =====================================================

    // ABRIR EDITAR

    // =====================================================

    // Los botones de la tabla y de las tarjetas alimentan el mismo formulario de edición.
    document.addEventListener("click", function (event) {

        const botonEditar =

            event.target.closest(".btn-abrir-editar");

        if (!botonEditar) {

            return;

        }

        if (!editDrawerContainer) {

            return;

        }

        const id =

            botonEditar.dataset.id;

        const clienteId =

            botonEditar.dataset.clienteId;

        const clienteNombre =

            botonEditar.dataset.clienteNombre || "Sin cliente";

        const fecha =

            botonEditar.dataset.fecha;

        const hora =

            botonEditar.dataset.hora;

        const barbero =

            botonEditar.dataset.barbero;

        // ---------------------------------------------

        // DATOS BASICOS

        // ---------------------------------------------

        if (editInputIdCita) {

            editInputIdCita.value = id;

        }

        if (editInputIdCliente) {

            editInputIdCliente.value = clienteId;

        }

        if (editIdBadge) {

            editIdBadge.textContent = "#" + id;

        }

        if (editNombreCliente) {

            editNombreCliente.textContent =

                clienteNombre;

        }

        if (editAvatarCliente) {

            editAvatarCliente.textContent =

                clienteNombre.length > 0

                    ? clienteNombre.charAt(0).toUpperCase()

                    : "?";

        }

        // ---------------------------------------------

        // BARBERO

        // ---------------------------------------------

        editDrawerContainer

            .querySelectorAll('input[name="Barbero"]')

            .forEach(function (radio) {

                radio.checked =

                    radio.value === barbero;

            });

        // ---------------------------------------------

        // FECHA

        // ---------------------------------------------

        if (fecha) {

            const partesFecha =

                fecha.split("-");

            const anio =

                parseInt(partesFecha[0]);

            const mes =

                parseInt(partesFecha[1]);

            const dia =

                parseInt(partesFecha[2]);

            crearAniosEdit(anio);

            establecerValor(

                "editAnio",

                anio

            );

            actualizarMesesEdit();

            establecerValor(

                "editMes",

                mes

            );

            actualizarDiasEdit();

            establecerValor(

                "editDia",

                dia

            );

            validarFechaEdit();

        }

        // ---------------------------------------------

        // HORA

        // ---------------------------------------------

        if (hora) {

            const partesHora =

                hora.split(":");

            const horas =

                partesHora[0];

            const minutos =

                partesHora[1];

            establecerValor(

                "editHora",

                horas

            );

            establecerValor(

                "editMinuto",

                minutos

            );

            if (editHoraFinal) {

                editHoraFinal.value = hora;

            }

        }

        // ---------------------------------------------

        // ABRIR GAVETA

        // ---------------------------------------------

        editDrawerContainer.classList.remove("closed");

    });

    // =====================================================

    // CERRAR EDITAR

    // =====================================================

    document.addEventListener("click", function (event) {

        const botonCerrar =

            event.target.closest(".btn-cerrar-editar");

        if (!botonCerrar) {

            return;

        }

        if (!editDrawerContainer) {

            return;

        }

        // Cerrar gaveta

        editDrawerContainer.classList.add("closed");

        // Cerrar cualquier selector abierto dentro

        editDrawerContainer

            .querySelectorAll(".custom-select.open")

            .forEach(function (selector) {

                selector.classList.remove("open");

            });

    });

    // =====================================================

    // HORARIOS

    // =====================================================

    let scheduleDiaValor = hoyDia;

    let scheduleMesValor = hoyMes;

    let scheduleAnioValor = hoyAnio;

    // La consulta de horarios ofrece el año actual y los dos siguientes.
    function crearAniosHorarios() {

        if (!scheduleAnio) {

            return;

        }

        const menu =

            scheduleAnio.querySelector(

                ".custom-select-menu"

            );

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        for (

            let anio = hoyAnio;

            anio <= hoyAnio + 2;

            anio++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = anio;

            boton.textContent = anio;

            menu.appendChild(boton);

        }

        establecerValor(

            "scheduleAnio",

            scheduleAnioValor

        );

    }

    // =====================================================

    // HORARIOS - MESES

    // =====================================================

    function crearMesesHorarios() {

        if (!scheduleMes) {

            return;

        }

        const menu =

            scheduleMes.querySelector(

                ".custom-select-menu"

            );

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        const primerMes =

            scheduleAnioValor === hoyAnio

                ? hoyMes

                : 1;

        if (scheduleMesValor < primerMes) {

            scheduleMesValor = primerMes;

        }

        for (

            let mes = primerMes;

            mes <= 12;

            mes++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = mes;

            boton.textContent = nombresMeses[mes];

            menu.appendChild(boton);

        }

        establecerValor(

            "scheduleMes",

            scheduleMesValor

        );

    }

    // =====================================================

    // HORARIOS - DIAS

    // =====================================================

    function crearDiasHorarios() {

        if (!scheduleDia) {

            return;

        }

        const menu =

            scheduleDia.querySelector(

                ".custom-select-menu"

            );

        if (!menu) {

            return;

        }

        menu.innerHTML = "";

        const cantidadDias =

            new Date(

                scheduleAnioValor,

                scheduleMesValor,

                0

            ).getDate();

        const primerDia =

            scheduleAnioValor === hoyAnio &&

                scheduleMesValor === hoyMes

                ? hoyDia

                : 1;

        if (

            scheduleDiaValor < primerDia ||

            scheduleDiaValor > cantidadDias

        ) {

            scheduleDiaValor =

                primerDia;

        }

        for (

            let dia = primerDia;

            dia <= cantidadDias;

            dia++

        ) {

            const boton =

                document.createElement("button");

            boton.type = "button";

            boton.dataset.value = dia;

            boton.textContent =

                String(dia).padStart(2, "0");

            menu.appendChild(boton);

        }

        establecerValor(

            "scheduleDia",

            scheduleDiaValor

        );

        actualizarFechaHorarios();

    }

    // =====================================================

    // HORARIOS - FECHA

    // =====================================================

    function actualizarFechaHorarios() {

        if (!fechaHorarios) {

            return;

        }

        fechaHorarios.value =

            `${scheduleAnioValor}-${String(scheduleMesValor).padStart(2, "0")}-${String(scheduleDiaValor).padStart(2, "0")}`;

    }

    // =====================================================

    // HORARIOS - BOTON HOY

    // =====================================================

    if (btnHoyHorarios) {

        btnHoyHorarios.addEventListener(

            "click",

            function () {

                scheduleDiaValor = hoyDia;

                scheduleMesValor = hoyMes;

                scheduleAnioValor = hoyAnio;

                crearAniosHorarios();

                crearMesesHorarios();

                crearDiasHorarios();

                actualizarFechaHorarios();

            }

        );

    }

    // =====================================================

    // El manejador compartido distingue entre los selectores de horarios, edición y reserva.

    // =====================================================

    document.addEventListener(

        "click",

        function (event) {

            // ---------------------------------------------

            // OPCION

            // ---------------------------------------------

            const opcion =

                event.target.closest(

                    ".custom-select-menu button"

                );

            if (opcion) {

                event.preventDefault();

                event.stopPropagation();

                if (opcion.disabled) {

                    return;

                }

                const selector =

                    opcion.closest(".custom-select");

                if (!selector) {

                    return;

                }

                const nombre =

                    selector.dataset.name;

                const valor =

                    opcion.dataset.value;

                // -----------------------------------------

                // HORARIOS

                // -----------------------------------------

                if (nombre === "scheduleAnio") {

                    scheduleAnioValor =

                        parseInt(valor);

                    establecerValor(

                        "scheduleAnio",

                        scheduleAnioValor

                    );

                    crearMesesHorarios();

                    crearDiasHorarios();

                }

                else if (nombre === "scheduleMes") {

                    scheduleMesValor =

                        parseInt(valor);

                    establecerValor(

                        "scheduleMes",

                        scheduleMesValor

                    );

                    crearDiasHorarios();

                }

                else if (nombre === "scheduleDia") {

                    scheduleDiaValor =

                        parseInt(valor);

                    establecerValor(

                        "scheduleDia",

                        scheduleDiaValor

                    );

                    actualizarFechaHorarios();

                }

                // -----------------------------------------

                // EDITAR

                // -----------------------------------------

                else if (

                    nombre &&

                    nombre.startsWith("edit")

                ) {

                    establecerValor(

                        nombre,

                        valor

                    );

                    if (nombre === "editAnio") {

                        actualizarMesesEdit();

                        actualizarDiasEdit();

                    }

                    else if (

                        nombre === "editMes"

                    ) {

                        actualizarDiasEdit();

                    }

                    else if (

                        nombre === "editDia"

                    ) {

                        validarFechaEdit();

                    }

                    else if (

                        nombre === "editHora" ||

                        nombre === "editMinuto"

                    ) {

                        actualizarHoraEdit();

                    }

                }

                // -----------------------------------------

                // CREAR

                // -----------------------------------------

                else {

                    establecerValor(

                        nombre,

                        valor

                    );

                    if (nombre === "anio") {

                        actualizarMesesCita();

                        actualizarDiasCita();

                    }

                    else if (

                        nombre === "mes"

                    ) {

                        actualizarDiasCita();

                    }

                    else if (

                        nombre === "dia"

                    ) {

                        validarFechaCita();

                    }

                    else if (

                        nombre === "hora" ||

                        nombre === "minuto"

                    ) {

                        actualizarHora();

                    }

                }

                selector.classList.remove("open");

                return;

            }

            // ---------------------------------------------

            // TRIGGER

            // ---------------------------------------------

            const trigger =

                event.target.closest(

                    ".custom-select-trigger"

                );

            if (trigger) {

                event.preventDefault();

                event.stopPropagation();

                const selector =

                    trigger.closest(".custom-select");

                if (!selector) {

                    return;

                }

                const estabaAbierto =

                    selector.classList.contains("open");

                cerrarTodos();

                if (!estabaAbierto) {

                    selector.classList.add("open");

                }

                return;

            }

            // ---------------------------------------------

            // CLICK FUERA

            // ---------------------------------------------

            cerrarTodos();

        },

        true

    );

    // =====================================================

    // INICIALIZACION CREAR CITA

    // =====================================================

    if (fechaHidden) {

        actualizarMesesCita();

        actualizarDiasCita();

        if (

            btnHoy &&

            !fechaHidden.value

        ) {

            btnHoy.click();

        }

    }

    // =====================================================

    // INICIALIZACION HORARIOS

    // =====================================================

    if (

        scheduleDia &&

        scheduleMes &&

        scheduleAnio &&

        fechaHorarios

    ) {

        crearAniosHorarios();

        crearMesesHorarios();

        crearDiasHorarios();

        actualizarFechaHorarios();

    }

    // =====================================================

    // IMPORTANTE:

    // LA GAVETA DE EDITAR SIEMPRE INICIA CERRADA

    // =====================================================

    if (editDrawerContainer) {

        editDrawerContainer.classList.add("closed");

    }

    // =====================================================

    // CONSULTA DE HORARIOS SIN RECARGA (AJAX / FETCH)

    // =====================================================

    const formHorarios = document.querySelector(".schedule-form");

    const contenedorResultados = document.getElementById("contenedorResultadosHorario");

    if (formHorarios && contenedorResultados) {

        formHorarios.addEventListener("submit", async function (e) {

            e.preventDefault(); // <-- Magia: Esto evita que la página se recargue

            // 1. Mostrar estado de carga

            contenedorResultados.innerHTML = `

                <div class="loading-horarios">

                    <i class="bi bi-arrow-repeat"></i>

                    <span>Buscando disponibilidad...</span>

                </div>

            `;

            try {

                // 2. Empaquetar los datos del formulario (fecha)

                const formData = new FormData(formHorarios);

                const url = formHorarios.getAttribute("action");

                // Se solicita la vista con la fecha elegida para reutilizar el cálculo de disponibilidad del servidor.

                const respuesta = await fetch(url, {

                    method: 'POST',

                    body: formData

                });

                if (respuesta.ok) {

                    // La respuesta incluye la página completa.

                    const htmlText = await respuesta.text();

                    // El documento temporal permite localizar la sección sin reemplazar el formulario actual.

                    const parser = new DOMParser();

                    const doc = parser.parseFromString(htmlText, 'text/html');

                    // Se extraen solo los resultados de disponibilidad.

                    const nuevoResultado = doc.querySelector(".schedule-result");

                    // Se actualiza el contenedor que observa la paginación por barbero.

                    if (nuevoResultado) {

                        contenedorResultados.innerHTML = ""; // Limpiamos el "cargando"

                        contenedorResultados.appendChild(nuevoResultado);

                    } else {

                        contenedorResultados.innerHTML = `

                            <div style="padding: 20px; text-align:center; color: var(--gray-4); font-size: 11px;">

                                No se pudo procesar la información.

                            </div>`;

                    }

                } else {

                    contenedorResultados.innerHTML = `

                        <div style="padding: 20px; text-align:center; color: var(--red); font-size: 11px;">

                            Error de conexión con el servidor.

                        </div>`;

                }

            } catch (error) {

                console.error("Error en la consulta AJAX:", error);

                contenedorResultados.innerHTML = `

                    <div style="padding: 20px; text-align:center; color: var(--red); font-size: 11px;">

                        Error en la red. Intente de nuevo.

                    </div>`;

            }

        });

    }

    // El módulo de agenda se encarga de paginar el historial.

});


/* ===============================================================
   CITAS: espacio de trabajo, fechas y turnos. Integrado en citas.js.
   =============================================================== */
/* Yampi Barber Shop · Citas V3
   Presentacion modular sobre la vista MVC existente: no altera rutas, name, id,
   permisos, antiforgery ni reglas de reserva. La ultima validacion es del servidor.
*/
document.addEventListener('DOMContentLoaded', () => {
  'use strict';
  const root = document.querySelector('.citas-page');
  if (!root || root.dataset.ycReady) return;
  root.dataset.ycReady = '1';
  const $ = (s, el = root) => el.querySelector(s);
  const $$ = (s, el = root) => Array.from(el.querySelectorAll(s));
  const make = (tag, cls = '', text = '') => {
    const el = document.createElement(tag);
    if (cls) el.className = cls;
    if (text) el.textContent = text;
    return el;
  };
  const icon = name => { const e = make('i', `bi bi-${name}`); e.setAttribute('aria-hidden', 'true'); return e; };
  const dateCR = () => {
    const data = new Intl.DateTimeFormat('en-US', { timeZone: 'America/Costa_Rica',
      year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).formatToParts(new Date());
    const get = k => data.find(x => x.type === k).value;
    return { iso: `${get('year')}-${get('month')}-${get('day')}`, mins: +get('hour') * 60 + +get('minute') };
  };
  const months = ['Enero','Febrero','Marzo','Abril','Mayo','Junio','Julio','Agosto','Septiembre','Octubre','Noviembre','Diciembre'];
  const parts = iso => /^\d{4}-\d{2}-\d{2}$/.test(iso || '') ? iso.split('-').map(Number) : null;
  const toISO = (y,m,d) => `${y}-${String(m).padStart(2,'0')}-${String(d).padStart(2,'0')}`;
  const validDate = (y,m,d) => {
    const dt = new Date(Date.UTC(y,m-1,d));
    return dt.getUTCFullYear()===y && dt.getUTCMonth()===m-1 && dt.getUTCDate()===d;
  };
  const sunday = iso => { const p=parts(iso); return p && new Date(Date.UTC(p[0],p[1]-1,p[2])).getUTCDay()===0; };
  const addDay = (iso, offset=1) => {
    const [y,m,d]=parts(iso); return new Date(Date.UTC(y,m-1,d+offset)).toISOString().slice(0,10);
  };
  // A partir del último inicio del día se busca la siguiente fecha hábil, omitiendo los domingos.
  // La hora de referencia es la de la barbería en Costa Rica.
  const firstBookableDate = () => {
    const now = dateCR();
    let iso = now.mins >= 20*60+30 ? addDay(now.iso) : now.iso;
    while (sunday(iso)) iso = addDay(iso);
    return iso;
  };
  const configureToday = (button, picker) => {
    if (!button || !picker) return;
    const refresh = () => {
      const current = dateCR().iso;
      const next = firstBookableDate();
      const isToday = current === next;
      button.textContent = isToday ? 'Hoy' : 'Próximo día hábil';
      button.setAttribute('aria-label',isToday ? 'Seleccionar hoy' : 'Seleccionar el próximo día hábil');
      button.title = isToday ? 'Seleccionar la fecha de hoy' : 'Hoy no hay más turnos o la barbería está cerrada';
    };
    button.addEventListener('click', () => { refresh(); picker.setDate(firstBookableDate()); });
    refresh();
  };
  const minutes = h => { const [a,b]=String(h).split(':').map(Number); return a*60+b; };
  const times = Array.from({length:28}, (_,i)=>`${String(7+Math.floor(i/2)).padStart(2,'0')}:${i%2?'30':'00'}`);
  const currentState = { tab:'agenda', filters:{}, pages:{}, selectedDate:dateCR().iso };

  /* Reorganizar nodos originales en vez de copiar formularios: todo su JS y sus
     tokens antiforgery permanecen unidos al mismo elemento de formulario. */
  const header = $('.page-header');
  const stats = $('.stats-grid');
  const top = $('.top-sections-grid');
  const create = $('.create-card');
  const schedule = $('.schedule-card');
  const agendaAdmin = $('.agenda-card:not(.cliente-agenda)');
  const agendaClient = $('.cliente-agenda');
  const history = $('.history-card');
  const edit = $('#editDrawerContainer');
  const alerts = $$(':scope > .alert-custom');
  // Notificaciones independientes del layout: no empujan el contenido.
  const toastHost = make('div', 'yc-toast-stack');
  toastHost.id = 'yampi-citas-toasts';
  toastHost.setAttribute('aria-label', 'Notificaciones de citas');
  document.body.append(toastHost);
  function notify(message, type = 'error') {
    if (!message || !String(message).trim()) return;
    const toast = make('div', `yc-toast yc-toast-${type}`);
    toast.setAttribute('role', type === 'error' ? 'alert' : 'status');
    const glyph = icon(type === 'error' ? 'exclamation-circle' : 'check-circle');
    glyph.classList.add('yc-toast-icon');
    const content = make('div', 'yc-toast-content');
    content.append(make('strong', '', type === 'error' ? 'No se pudo completar' : 'Operación realizada'), make('span', '', String(message)));
    const close = make('button', 'yc-toast-close');
    close.type = 'button'; close.setAttribute('aria-label', 'Cerrar notificación');
    close.append(icon('x-lg'));
    const dismiss = () => {
      if (toast.dataset.closing) return;
      toast.dataset.closing = '1'; toast.classList.add('yc-toast-exit');
      setTimeout(() => toast.remove(), 260);
    };
    close.addEventListener('click', dismiss);
    toast.append(glyph, content, close);
    // Evitar que múltiples avisos cubran el contenido.
    while (toastHost.children.length >= 3) toastHost.firstElementChild.remove();
    toastHost.append(toast);
    setTimeout(dismiss, type === 'error' ? 6800 : 4400);
  }
  const shell = make('div','yc-shell');
  const nav = make('nav','yc-sidebar'); nav.setAttribute('aria-label','Menú secundario de citas');
  const navTitle=make('div','yc-sidebar-heading','CITAS'); nav.append(navTitle);
  const stage=make('div','yc-stage');
  const panels = {};
  const section = (key, heading, desc) => {
    const p=make('section','yc-panel'); p.dataset.ycPanel=key; p.hidden=true;
    const h=make('header','yc-panel-head');
    const name=make('div'); name.append(make('h2','',heading),make('p','',desc));
    h.append(name); p.append(h); stage.append(p); panels[key]=p;
    return p;
  };
  const menu = [];
  if (agendaAdmin || agendaClient) menu.push({key:'agenda', label:'Agenda', ico:'calendar-week'});
  if (create) menu.push({key:'crear',label:'Nueva cita',ico:'plus-circle'});
  if (schedule) menu.push({key:'horarios',label:'Horarios',ico:'clock'});
  if (history) menu.push({key:'historial',label:'Historial',ico:'clock-history'});
  for (const item of menu) {
    const button=make('button','yc-navitem'); button.type='button';button.dataset.ycGo=item.key;
    button.append(icon(item.ico), make('span','',item.label)); nav.append(button);
  }
  const mobileNav=make('nav','yc-mobile-nav'); mobileNav.setAttribute('aria-label','Opciones de citas');
  for (const item of menu) {
    const b=make('button','yc-mobile-item'); b.type='button';b.dataset.ycGo=item.key;
    b.append(icon(item.ico),make('span','',item.label)); mobileNav.append(b);
  }
  root.classList.add('yc-v3');
  root.classList.toggle('yc-has-agenda',Boolean(agendaAdmin||agendaClient));
  root.classList.toggle('yc-client-view',Boolean(agendaClient&&!agendaAdmin));
  if(header) root.insertBefore(header,root.firstElementChild);
  // Los mensajes TempData se presentan una vez como toast flotante.
  alerts.forEach(a => {
    const transient = /^(Operacion realizada|Operación realizada|No se pudo completar la operacion|No se pudo completar la operación)$/i
      .test(a.querySelector('strong')?.textContent?.trim() || '');
    if (!transient) { root.append(a); return; }
    const message = a.querySelector('span')?.textContent?.trim() || a.textContent.trim();
    notify(message, a.classList.contains('alert-error-custom') ? 'error' : 'success');
    a.remove();
  });
  root.append(shell,mobileNav);shell.append(nav,stage);
  // El menu de citas permanece fijo incluso en secciones cortas y al llegar al footer.
  // Se deja espacio en el footer mediante citas.css para no tapar su contenido.
  const agendaPanel=section('agenda','Agenda','Citas programadas y acciones del día');
  const createPanel=section('crear','Nueva cita','Completa los datos y elige un turno libre');
  const schedulePanel=section('horarios','Horarios','Disponibilidad por fecha y barbero');
  const historyPanel=section('historial','Historial','Consulta tus citas anteriores');
  const editPanel=section('editar','Editar cita','Actualiza la reserva autorizada');
  if(stats) { const details=make('details','yc-summary');const sum=make('summary','','Resumen de citas');
    details.append(sum,stats);agendaPanel.append(details); }
  if(agendaAdmin) agendaPanel.append(agendaAdmin);
  if(agendaClient) agendaPanel.append(agendaClient);
  if(create) createPanel.append(create);
  if(schedule) schedulePanel.append(schedule);
  if(history) historyPanel.append(history);
  if(edit) editPanel.append(edit);
  top?.remove();
  // Cambiamos solo los textos descriptivos, no los formularios ni campos.
  if (create) { const h=$('.create-card .card-header',createPanel); if(h) h.classList.add('yc-original-card-head'); }
  const backdrop=make('button','yc-backdrop');backdrop.type='button';backdrop.setAttribute('aria-label','Cerrar formulario');root.append(backdrop);

  // El cambio de sección reutiliza los formularios existentes para conservar sus valores y eventos.
  function switchTab(key, {focus=false}={}) {
    if (!panels[key]) return;
    if ((key==='crear'&&!create)||(key==='horarios'&&!schedule)||(key==='historial'&&!history)||(key==='agenda'&&!agendaAdmin&&!agendaClient)) return;
    currentState.tab=key;
    const mobileSheet=window.matchMedia('(max-width: 767px)').matches && Boolean(agendaAdmin||agendaClient) && (key==='crear'||key==='editar');
    for(const [k,v] of Object.entries(panels)) v.hidden=k!==key && !(mobileSheet && k==='agenda');
    $$('[data-yc-go]').forEach(b=>{const sel=b.dataset.ycGo===key || (key==='editar'&&b.dataset.ycGo==='agenda'); b.classList.toggle('is-active',sel); b.setAttribute('aria-current',sel?'page':'false');});
    root.classList.toggle('yc-mobile-sheet',mobileSheet);
    document.body.classList.toggle('yc-lock-page',mobileSheet);
    // La gaveta siempre empieza por su título, no por el último scroll usado.
    if ((key==='crear'||key==='editar') && window.matchMedia('(max-width:767px)').matches) {
      panels[key].querySelector('.yc-sheet-scroll')?.scrollTo({top:0,left:0,behavior:'instant'});
    }
    if (focus) panels[key].querySelector('h2')?.focus?.();
    if (window.matchMedia('(min-width: 768px)').matches) window.scrollTo({top:0,left:0,behavior:'instant'});
  }
  $$('[data-yc-go]').forEach(b=>b.addEventListener('click',()=>switchTab(b.dataset.ycGo)));
  function closeForm(){switchTab((agendaAdmin||agendaClient)?'agenda':(schedule?'horarios':(history?'historial':'crear')));}
  backdrop.addEventListener('click',closeForm);
  document.addEventListener('keydown',e=>{if(e.key==='Escape' && !e.target.closest('.yc-date-options,.yc-history-menu') && (currentState.tab==='crear'||currentState.tab==='editar')) closeForm();});
  if (create || edit) {
    const close=make('button','yc-close-form');close.type='button';close.append(icon('x-lg'),make('span','','Cerrar'));
    createPanel.querySelector('.yc-panel-head')?.append(close.cloneNode(true));
    editPanel.querySelector('.yc-panel-head')?.append(close);
    $$('.yc-close-form').forEach(b=>b.addEventListener('click',closeForm));
  }

  /* Formularios: dos columnas en escritorio, campos a la izquierda, fecha/hora
     a la derecha. La fecha se guarda en los mismos hidden originales. */
  function splitForm(formId) {
    const form=document.getElementById(formId);if(!form)return;
    const dateGrid=form.querySelector('.datetime-grid');const footer=form.querySelector('.form-footer');
    if(!dateGrid||!footer)return;
    const wrapper=make('div','yc-form-columns');const fields=make('div','yc-form-main');
    const right=make('aside','yc-form-schedule');right.setAttribute('aria-label','Seleccionar fecha y horario');
    const dateSection=dateGrid.closest('.form-section');
    const children=Array.from(form.children);
    children.forEach(child=>{if(child===footer||child===dateSection)return;fields.append(child);});
    const sectionTitle=dateSection?.querySelector('.section-title');if(sectionTitle) sectionTitle.remove();
    dateGrid.classList.add('yc-datetime');right.append(dateGrid, footer);
    dateSection?.remove();wrapper.append(fields,right);form.prepend(wrapper);
    return {form, dateGrid,right};
  }
  const createLayout=splitForm('formCrearCita');
  const editLayout=splitForm('formEditarCita');
  const createForm=createLayout?.form;
  const editForm=editLayout?.form;

  /* En teléfono cada gaveta tiene tres zonas reales: encabezado, cuerpo
     desplazable y acciones fijas. Reutilizamos los botones originales del
     formulario; su atributo form conserva el POST y antiforgery de MVC. */
  const sheetLayouts = [
    {panel:createPanel, layout:createLayout},
    {panel:editPanel, layout:editLayout}
  ].filter(x=>x.layout);
  for (const item of sheetLayouts) {
    const body=make('div','yc-sheet-scroll');
    const dock=make('div','yc-sheet-actions');
    const children=Array.from(item.panel.children).filter(el=>!el.classList.contains('yc-panel-head'));
    children.forEach(el=>body.append(el));
    item.panel.append(body,dock);
    item.body=body;item.dock=dock;
    const footer=item.layout.right.querySelector('.form-footer');
    item.footer=footer;
    // El botón Submit sigue ligado al formulario aunque se traslade al pie fijo.
    footer?.querySelectorAll('button[type="submit"],input[type="submit"]').forEach(button=>{
      button.setAttribute('form',item.layout.form.id);
    });
  }
  function positionSheetActions(){
    const mobile=window.matchMedia('(max-width:767px)').matches;
    for (const item of sheetLayouts) {
      if (!item.footer) continue;
      const target=mobile ? item.dock : item.layout.right;
      if (item.footer.parentElement!==target) target.append(item.footer);
    }
  }
  positionSheetActions();

  /* Fecha con controles nativos independientes. Para preservar citas.js, se
     sincronizan tambien los selectores originales (ocultos visualmente). */
  // Un solo calendario lógico para Crear, Editar y consultar Horarios.
  // En formularios de reserva no se ofrecen meses, días ni turnos vencidos.
  // La Agenda sí conserva fechas anteriores: es un filtro, no una reserva.
  function datePicker({hiddenId, host, isEdit=false, forAgenda=false}) {
    const hidden = document.getElementById(hiddenId);
    if (!host) return null;
    const box = make('div','yc-date-triplet');
    const selects = {};
    const selectUi = [];
    const today = dateCR().iso;
    const earliest = firstBookableDate;
    const syncDisplays = () => selectUi.forEach(x => x.sync());
    for (const [key,label] of [['dia','Día'],['mes','Mes'],['anio','Año']]) {
      const field = make('label','yc-date-piece');
      const caption = make('span','',label);
      const s = make('select'); s.dataset.ycDate=key; s.setAttribute('aria-label',label);
      field.append(caption,s); box.append(field); selects[key]=s;
    }
    const msg = make('small','yc-date-message');msg.setAttribute('role','status');
    host.prepend(box,msg);
    function replaceOptions(select, values, preferred) {
      select.replaceChildren();
      for (const [value, label] of values) select.add(new Option(label,String(value)));
      const wanted = String(preferred);
      select.value = values.some(([v])=>String(v)===wanted) ? wanted : String(values[0]?.[0] ?? '');
    }
    // Se reconstruye primero el año, luego el mes y por último los días válidos para esa combinación.
    function rebuild(requested) {
      const actualToday = dateCR().iso;
      const min = forAgenda ? '' : earliest();
      const parsed = parts(requested) || parts(forAgenda ? actualToday : min);
      let [year,month,day] = parsed;
      const thisYear = Number(actualToday.slice(0,4));
      const minYear = Number(min.slice(0,4));
      const lastYear = thisYear + 2;
      const begin = forAgenda ? Math.min(thisYear-4,year) : minYear;
      const years = Array.from({length:Math.max(1,lastYear-begin+1)},(_,i)=>[begin+i,String(begin+i)]);
      replaceOptions(selects.anio,years,year); year=+selects.anio.value;
      const allowedMonths = months.map((name,i)=>[i+1,name]).filter(([m]) => {
        if (forAgenda) return true;
        const lastDay = new Date(Date.UTC(year,m,0)).getUTCDate();
        return toISO(year,m,lastDay)>=min;
      });
      replaceOptions(selects.mes,allowedMonths,month);month=+selects.mes.value;
      const lastDay=new Date(Date.UTC(year,month,0)).getUTCDate();
      const days=Array.from({length:lastDay},(_,i)=>i+1).filter(d=>{
        if (forAgenda) return true;
        const iso=toISO(year,month,d);
        return iso>=min && !sunday(iso);
      }).map(d=>[d,String(d).padStart(2,'0')]);
      replaceOptions(selects.dia,days,day); day=+selects.dia.value;
      const iso=toISO(year,month,day);
      msg.textContent = !forAgenda && sunday(actualToday)
        ? 'Hoy domingo la barbería está cerrada. Se muestra el próximo día hábil.'
        : '';
      msg.classList.toggle('yc-date-closed', Boolean(msg.textContent));
      box.classList.remove('yc-date-invalid');
      if (hidden) hidden.value=iso;
      syncDisplays();
      return iso;
    }
    // La carga inicial puede sincronizar los campos en silencio para evitar una consulta de turnos duplicada.
    function setDate(iso,silent=false) {
      const actual = rebuild(iso);
      if (hidden && !silent) hidden.dispatchEvent(new Event('change',{bubbles:true}));
      return actual===iso;
    }
    for (const [key,select] of Object.entries(selects)) {
      select.addEventListener('change',()=>{
        const year=+selects.anio.value || +dateCR().iso.slice(0,4);
        const month=+selects.mes.value || 1;
        const day=+selects.dia.value || 1;
        setDate(toISO(year,month,day));
      });
    }
    setDate(isEdit ? (hidden?.value || earliest()) : (forAgenda ? today : earliest()),true);

    // Cada lista personalizada conserva el selector original como fuente de los valores de fecha.
    const desktop=window.matchMedia('(min-width: 768px)');
    for (const select of Object.values(selects)) {
      const field=select.parentElement;
      const trigger=make('button','yc-date-trigger');trigger.type='button';
      trigger.setAttribute('aria-haspopup','listbox');trigger.setAttribute('aria-expanded','false');
      const value=make('span','yc-date-trigger-value');
      trigger.append(value,icon('chevron-down'));
      const list=make('div','yc-date-options');list.hidden=true;
      list.setAttribute('role','listbox');list.setAttribute('aria-label',select.getAttribute('aria-label'));
      field.append(trigger,list);
      function sync(){
        // Evitar controles vacíos: un cambio de mes/año puede reconstruir las opciones.
        const selected = select.selectedOptions[0] || select.options[0];
        value.textContent = selected?.textContent?.trim() || 'Seleccionar';
        trigger.setAttribute('aria-label', `${select.getAttribute('aria-label')}: ${value.textContent}`);
        trigger.dataset.ycField = select.dataset.ycDate;
      }
      function close(restore=false) {list.hidden=true;trigger.setAttribute('aria-expanded','false');if(restore)trigger.focus();}
      function open() {
        document.querySelectorAll('.yc-date-options:not([hidden])').forEach(other=>{
          other.hidden=true;other.previousElementSibling?.setAttribute('aria-expanded','false');
        });
        list.replaceChildren();
        for(const option of select.options){
          const b=make('button','yc-date-option',option.textContent);b.type='button';b.setAttribute('role','option');
          b.setAttribute('aria-selected',String(option.value===select.value));b.tabIndex=-1;
          if(option.value===select.value)b.classList.add('is-selected');
          b.addEventListener('click',()=>{select.value=option.value;select.dispatchEvent(new Event('change',{bubbles:true}));close(true);});
          list.append(b);
        }
        list.hidden=false;trigger.setAttribute('aria-expanded','true');
        (list.querySelector('[aria-selected="true"]') || list.querySelector('button'))?.focus({preventScroll:true});
      }
      trigger.addEventListener('click',()=>list.hidden?open():close());
      list.addEventListener('keydown',event=>{
        const options=Array.from(list.querySelectorAll('button'));
        const n=options.indexOf(document.activeElement);
        if(event.key==='Escape'){event.preventDefault();close(true);}
        else if(event.key==='Tab')close();
        else if(event.key==='ArrowDown'||event.key==='ArrowUp'){
          event.preventDefault();options[(n+(event.key==='ArrowDown'?1:-1)+options.length)%options.length]?.focus({preventScroll:true});
        }else if(event.key==='Home'||event.key==='End'){
          event.preventDefault();options[event.key==='Home'?0:options.length-1]?.focus({preventScroll:true});
        }
      });
      document.addEventListener('pointerdown',event=>{if(!field.contains(event.target))close();});
      select.addEventListener('change',sync);
      function accessibility() {
        // El botón controla la navegación con teclado. Se retira el selector interno del orden de tabulación
        // para que los lectores de pantalla anuncien un solo control por campo.
        select.tabIndex=-1; select.setAttribute('aria-hidden','true');
        trigger.tabIndex=0;close();
      }
      desktop.addEventListener?.('change',accessibility);
      accessibility();selectUi.push({sync});
    }
    syncDisplays();
    return {box,hidden,setDate,selects,get value(){return hidden?.value||today;}};
  }

  const pickers={};
  // Crear y editar mantienen estados independientes aunque compartan los controles del calendario.
  function mountFormDate(layout, formId, hiddenId, isEdit) {
    if(!layout)return;
    const target=layout.dateGrid.querySelector('.date-selector-box');if(!target)return;
    const legacy=target.querySelector('.custom-date-selectors');if(legacy){legacy.classList.add('yc-date-legacy');legacy.setAttribute('aria-hidden','true');legacy.inert=true;}
    const todayBtn=target.querySelector('.today-btn');if(todayBtn){todayBtn.classList.add('yc-old-today');todayBtn.hidden=true;}
    const holder=make('div','yc-date-holder');target.querySelector('.field-label')?.after(holder);
    const key=isEdit?'edit':'create';
    const picker=datePicker({hiddenId,host:holder,isEdit});pickers[key]=picker;
    const today=make('button','yc-today-btn','Hoy');today.type='button';
    configureToday(today,picker);holder.append(today);
    const timeBox=layout.dateGrid.querySelector('.time-selector-box');
    if(timeBox) {
      let widget=timeBox.querySelector('.yampi-turnos');
      if(!widget){widget=make('div','yampi-turnos');const grid=make('div','yampi-turnos-grid');
        widget.append(grid);timeBox.querySelector('.field-label')?.after(widget);}
      widget.classList.add('yc-slots-widget');
      let grid=widget.querySelector('.yampi-turnos-grid');if(!grid){grid=make('div','yampi-turnos-grid');widget.append(grid);}
      let status=widget.querySelector('.yampi-turnos-estado');if(!status){status=make('div','yampi-turnos-estado');status.setAttribute('role','status');widget.append(status);}
      let next=widget.querySelector('.yampi-proximo-turno');if(!next){next=make('button','yampi-proximo-turno','Próxima disponible');next.type='button'; widget.prepend(next);}
      const old=timeBox.querySelector('.custom-time-selectors');if(old){old.classList.add('yc-time-legacy');old.inert=true;old.setAttribute('aria-hidden','true');}
      return {form:layout.form,picker,hiddenDate:document.getElementById(hiddenId),hiddenTime:document.getElementById(isEdit?'editHoraFinal':'horaFinal'), widget,grid,status,next,isEdit,busy:false,seq:0,slots:null};
    }
  }
  const booking=[mountFormDate(createLayout,'formCrearCita','fecha',false), mountFormDate(editLayout,'formEditarCita','editFecha',true)].filter(Boolean);

  // Resumen de la reserva en el espacio libre del formulario: información
  // auténtica de los campos existentes, nunca datos de ejemplo.
  for (const c of booking) {
    const left = c.form.querySelector('.yc-form-main');
    if (!left) continue;
    const summary = make('section', 'yc-booking-summary');
    summary.setAttribute('aria-label', 'Resumen de la cita');
    const heading = make('div', 'yc-booking-summary-heading');
    const headingIcon = icon('clipboard-check');
    heading.append(headingIcon, make('div'));
    heading.lastElementChild.append(make('h3', '', 'Resumen de la cita'), make('p', '', 'Se completa automáticamente con tus selecciones.'));
    const rows = make('dl', 'yc-booking-summary-list');
    const values = {};
    for (const [key, label, fallback] of [
      ['cliente','Cliente','Por seleccionar'], ['barbero','Barbero','Por seleccionar'],
      ['fecha','Fecha','Por seleccionar'], ['hora','Hora','Por seleccionar']
    ]) {
      const row = make('div', 'yc-booking-summary-row');
      const term = make('dt', '', label);
      const val = make('dd', '', fallback);
      row.append(term,val); rows.append(row); values[key]=val;
    }
    const footer = make('div', 'yc-booking-summary-footer');
    const pill = make('span', 'yc-booking-summary-state', 'Completa los datos para continuar');
    footer.append(icon('info-circle'), pill);
    // El mismo resumen sigue dentro del formulario original.
    // PC: al pie de los campos de cliente/barbero (columna izquierda).
    // Movil: se reposiciona tras Fecha y Horarios; nunca se duplica.
    summary.append(heading, rows, footer);
    left.append(summary);
    c.summary = {
      refresh() {
        let client = c.isEdit ? document.getElementById('editNombreCliente')?.textContent?.trim() : null;
        const selected = document.getElementById('clienteSeleccionado');
        if (!c.isEdit && c.form.querySelector('#seccionBuscarCliente')) {
          client = !selected?.hidden ? document.getElementById('clienteNombreSeleccionado')?.textContent?.trim() : '';
        } else if (!c.isEdit) client = 'Mi cuenta';
        const checked = c.form.querySelector('input[name="idBarbero"]:checked,input[name="IdBarbero"]:checked');
        const barber = checked?.closest('.barber-option')?.querySelector('.barber-details strong')?.textContent?.trim()
          || checked?.closest('label')?.textContent?.trim() || '';
        const date = c.hiddenDate?.value || '';
        const time = c.hiddenTime?.value || '';
        const p = parts(date);
        let dateLabel = '';
        if (p && validDate(...p)) {
          const value = new Date(Date.UTC(p[0],p[1]-1,p[2]));
          dateLabel = new Intl.DateTimeFormat('es-CR', { timeZone:'UTC', weekday:'long',day:'numeric',month:'long',year:'numeric' }).format(value);
        }
        values.cliente.textContent = client || 'Por seleccionar';
        values.barbero.textContent = barber || 'Por seleccionar';
        values.fecha.textContent = dateLabel || 'Por seleccionar';
        values.hora.textContent = time || 'Por seleccionar';
        const ready = Boolean(client && barber && date && time && fits(date,time));
        pill.textContent = ready ? 'Lista para confirmar' : 'Completa los datos para continuar';
        footer.classList.toggle('is-complete', ready);
      }
    };
    c.summary.refresh();
    c.form.addEventListener('change', () => c.summary.refresh());
    c.form.addEventListener('click', () => requestAnimationFrame(() => c.summary.refresh()));
    const selected = c.form.querySelector('#clienteSeleccionado');
    if (!c.isEdit && selected) {
      const observer = new MutationObserver(() => {
        c.summary.refresh();
        // Al cambiar de cliente se recalcula la disponibilidad porque sus otras citas también
        // pueden impedir que use el turno elegido con este barbero.
        const newId=c.form.querySelector('#clienteSeleccionadoId')?.value || '';
        if(c.lastClientId!==newId){c.lastClientId=newId;updateSlots(c,{preserveTime:true});}
      });
      observer.observe(selected, { subtree:true, childList:true, characterData:true, attributes:true, attributeFilter:['hidden'] });
    }
  }

  // Solo en telefono el resumen debe quedar al final de ambos paneles.
  // Al cambiar el ancho volvemos a mover el MISMO nodo; no se duplican listeners.
  function positionBookingSummaries() {
    const mobile = window.matchMedia('(max-width:767px)').matches;
    for (const c of booking) {
      const summary = c.form.querySelector('.yc-booking-summary');
      const target = c.form.querySelector(mobile ? '.yc-form-columns' : '.yc-form-main');
      if (summary && target && summary.parentElement !== target) target.append(summary);
    }
  }
  positionBookingSummaries();

  async function readBusy(c, date, barber) {
    const endpoint=c.widget.dataset.endpoint || root.dataset.yampiHorariosUrl || '/Citas/HorariosOcupados';
    const uri=new URL(endpoint,location.href);uri.search=new URLSearchParams({idBarbero:barber,fecha:date}).toString();
    if(c.isEdit){const id=$('#editInputIdCita')?.value;if(id)uri.searchParams.set('excluirId',id);}
    // El personal puede indicar al cliente seleccionado. En el portal del cliente, el servidor
    // identifica al propietario mediante la sesión.
    if(!c.isEdit){const client=c.form.querySelector('#clienteSeleccionadoId')?.value;
      if(client)uri.searchParams.set('idCliente',client);}
    const response=await fetch(uri.toString(),{credentials:'same-origin',cache:'no-store'});
    if(!response.ok)throw new Error('No se pudo consultar la disponibilidad. Intenta de nuevo.');
    const body=await response.json();if(!Array.isArray(body.horasOcupadas))throw new Error('Respuesta de horarios no válida.');
    return body.horasOcupadas.map(x=>String(x).slice(0,5));
  }
  function barberId(c){return c.form.querySelector('input[name="idBarbero"]:checked,input[name="IdBarbero"]:checked')?.value||'';}
  function fits(date,time){const t=dateCR();return date>=t.iso && !sunday(date) && (date>t.iso || minutes(time)>t.mins);}
  function bookingError(c,msg) {
    const prior = c.form.querySelector('.yc-booking-error');
    if (prior) prior.remove();
    if (msg) notify(msg,'error');
  }
  function paint(c) {
    const date=c.hiddenDate?.value, barber=barberId(c),busy=c.slots;
    c.grid.replaceChildren();let free=0;
    for (const t of times) {
      // Se omiten los turnos pasados y se marcan por separado los que ya están ocupados.
      if (date && (date<dateCR().iso || (date===dateCR().iso && minutes(t)<=dateCR().mins))) continue;
      const b=make('button','yampi-turno',t);b.type='button';b.dataset.hora=t;
      const occupied=Array.isArray(busy)&&busy.some(x=>Math.abs(minutes(x)-minutes(t))<30);
      const enabled=!!barber&&!c.busy&&Array.isArray(busy)&&fits(date,t)&&!occupied;
      b.disabled=!enabled;b.classList.toggle('is-occupied',occupied);b.classList.toggle('is-invalid',!enabled&&!occupied);
      b.classList.toggle('is-selected',c.hiddenTime?.value===t);
      b.setAttribute('aria-pressed',String(c.hiddenTime?.value===t));
      b.setAttribute('aria-label',`${t}: ${occupied?'ocupado':enabled?'disponible':'no disponible'}`);
      if(enabled)free++;
      c.grid.append(b);
    }
    if(!barber)c.status.textContent='Selecciona un barbero para consultar los horarios.';
    else if(!date||date<dateCR().iso||sunday(date))c.status.textContent='Selecciona un día hábil desde hoy.';
    else if(c.busy)c.status.textContent='Consultando turnos disponibles…';
    else c.status.textContent=`${free} turnos disponibles para el día seleccionado.`;
    c.widget.setAttribute('aria-busy',String(c.busy));
    c.summary?.refresh();
  }
  // El número de consulta impide que una respuesta tardía sobrescriba la fecha o el barbero actual.
  async function updateSlots(c,{preserveTime=false}={}) {
    const date=c.hiddenDate.value,barber=barberId(c),token=++c.seq;
    const previous=preserveTime ? c.hiddenTime?.value : '';
    if(c.hiddenTime)c.hiddenTime.value='';c.slots=null;
    if(!barber||!date||date<dateCR().iso||sunday(date)){c.busy=false;paint(c);return;}
    c.busy=true;paint(c);
    try{const slots=await readBusy(c,date,barber);if(token!==c.seq)return;c.slots=slots;
      // Mantener el horario precargado desde Horarios si el cliente elegido
      // no tiene otra cita activa en ese turno.
      if(previous && fits(date,previous) && !slots.includes(previous))
        c.hiddenTime.value=previous;}
    catch(error){if(token!==c.seq)return;bookingError(c,error.message);}
    finally{if(token===c.seq){c.busy=false;paint(c);}}
  }
  async function nextAvailable(c) {
    const barber=barberId(c);if(!barber){bookingError(c,'Selecciona primero un barbero.');return;}
    if(c.busy)return;c.busy=true;c.next.disabled=true;c.status.textContent='Buscando próxima cita disponible…';
    const token=++c.seq;
    try{
      let date=dateCR().iso;let found=null;
      // Se recorren hasta noventa días en orden y se detiene la búsqueda al encontrar el primer turno libre.
      for(let i=0;i<90;i++,date=addDay(date)){
        if(sunday(date))continue;
        const busy=await readBusy(c,date,barber);
        const time=times.find(t=>fits(date,t)&&!busy.some(x=>Math.abs(minutes(x)-minutes(t))<30));
        if(time){found={date,time,busy};break;}
      }
      if(token!==c.seq)return;
      if(!found){bookingError(c,'No hay un turno libre en los próximos 90 días.');return;}
      c.picker.setDate(found.date,true);c.hiddenTime.value=found.time;c.slots=found.busy;
      bookingError(c,'');paint(c);
      c.status.textContent=`Próxima disponible: ${found.date}, ${found.time}.`;
    }catch(e){bookingError(c,e.message||'Falló la consulta de horarios.');}
    finally{if(token===c.seq){c.busy=false;c.next.disabled=false;paint(c);}}
  }
  for(const c of booking){
    c.grid.addEventListener('click',e=>{const b=e.target.closest('button[data-hora]');if(!b||b.disabled)return;
      c.hiddenTime.value=b.dataset.hora;bookingError(c,'');paint(c);});
    c.next.addEventListener('click',()=>nextAvailable(c));
    c.hiddenDate.addEventListener('change',()=>updateSlots(c));
    c.form.addEventListener('change',e=>{if(e.target.matches('input[name="idBarbero"],input[name="IdBarbero"]'))updateSlots(c);});
    c.form.addEventListener('submit',async e=>{
      e.preventDefault();e.stopImmediatePropagation();
      if(c.busy)return;
      const date=c.hiddenDate.value,time=c.hiddenTime.value,barber=barberId(c);
      if(!barber||!date||!time){bookingError(c,'Selecciona barbero, fecha y un turno disponible.');return;}
      if(!fits(date,time)){bookingError(c,'Elige un horario futuro de lunes a sábado.');return;}
      if(!c.isEdit && c.form.querySelector('#seccionBuscarCliente') && !c.form.querySelector('#clienteSeleccionadoId')?.value){bookingError(c,'Selecciona un cliente antes de reservar.');return;}
      const submit=c.form.querySelector('button[type="submit"]') || document.querySelector(`button[form="${c.form.id}"][type="submit"]`);if(submit)submit.disabled=true;
      try{
        // Otra reserva pudo ocupar el turno desde la última consulta. El servidor vuelve a comprobarlo al guardar.
        const b=await readBusy(c,date,barber);
        if(b.some(x=>Math.abs(minutes(x)-minutes(time))<30)){bookingError(c,'Ese turno ya fue ocupado. Selecciona otro.');c.hiddenTime.value='';c.slots=b;paint(c);return;}
        // El envío directo evita volver a entrar en este mismo manejador de validación.
        bookingError(c,'');HTMLFormElement.prototype.submit.call(c.form);
      }catch(error){bookingError(c,error.message||'No fue posible verificar la disponibilidad.');}
      finally{if(submit)submit.disabled=false;}
    },true);
    if(!c.isEdit)updateSlots(c);
  }
  // El botón Editar del sistema original llena los hidden y radios en el mismo clic.
  document.addEventListener('click',e=>{
    const b=e.target.closest('.btn-abrir-editar');if(!b||!editForm)return;
    queueMicrotask(()=>{
      const radio=editForm.querySelector(`input[name="IdBarbero"][value="${CSS.escape(b.dataset.barberoId||'')}"]`);
      if(radio)radio.checked=true;
      const c=booking.find(x=>x.isEdit);
      if(c){c.picker.setDate(b.dataset.fecha || dateCR().iso,true); c.hiddenTime.value=b.dataset.hora?.slice(0,5)||'';
        updateSlots(c).then(()=>{if(c.hiddenTime && c.slots && !c.slots.includes(b.dataset.hora?.slice(0,5))) {c.hiddenTime.value=b.dataset.hora?.slice(0,5)||''; paint(c);}});}
      edit.classList.remove('closed');switchTab('editar');
    });
  });
  document.addEventListener('click',e=>{if(e.target.closest('.btn-cerrar-editar'))queueMicrotask(closeForm);});

  // Al reservar desde Horarios se precarga el formulario de creación y se vuelven a consultar los turnos.
  if(schedule && createForm) {
    const results=schedule.querySelector('#contenedorResultadosHorario');
    results?.addEventListener('click', async event => {
      const b=event.target.closest('button.yc-hora-reservar');
      if(!b || b.disabled) return;
      const barber=b.dataset.citaBarbero, date=b.dataset.citaFecha, time=b.dataset.citaHora;
      const c=booking.find(x=>!x.isEdit);
      const radio=Array.from(createForm.querySelectorAll('input[name="idBarbero"]'))
        .find(x=>x.value===barber);
      if(!c || !radio || !date || !time) {
        notify('No fue posible seleccionar ese horario.','error');return;
      }
      radio.checked=true;
      c.picker.setDate(date,true);
      switchTab('crear');
      await updateSlots(c);
      if(!c.slots || c.slots.includes(time) || !fits(date,time)) {
        notify('El horario ya no está disponible para esta reserva. Elige otro turno.','error');
        return;
      }
      c.hiddenTime.value=time;
      paint(c);
      // En movil, la gaveta empieza por sus datos y conserva Guardar fijo abajo.
      if(window.matchMedia('(max-width:767px)').matches)
        createPanel.querySelector('.yc-sheet-scroll')?.scrollTo({top:0,left:0,behavior:'instant'});
    });
  }

  /* Selector separado día/mes/año también en pantalla de Horarios. */
  if(schedule){
    const dateHost=schedule.querySelector('.schedule-date');
    const scheduleLegacy=dateHost?.querySelector('.schedule-custom-date');
    if(scheduleLegacy){scheduleLegacy.classList.add('yc-date-legacy');scheduleLegacy.inert=true;scheduleLegacy.setAttribute('aria-hidden','true');}
    const oldToday=dateHost?.querySelector('.today-btn');if(oldToday)oldToday.hidden=true;
    if(dateHost){const holder=make('div','yc-schedule-date-holder');dateHost.querySelector('label')?.after(holder);
      pickers.schedule=datePicker({hiddenId:'fechaHorarios',host:holder});
      const actions=make('div','yc-schedule-actions');
      const todayBtn=make('button','yc-today-btn','Hoy');todayBtn.type='button';
      configureToday(todayBtn,pickers.schedule);actions.append(todayBtn);
      const consult=schedule.querySelector('.schedule-form > button[type="submit"]');
      if (consult) actions.append(consult);
      holder.append(actions);
    }
  }

  /* Paginación para la AGENDA sin scroll dentro de la tabla. No modifica la BD.
     Filtrado por día en cliente sin permiso de ver a otros; sobre los datos del servidor. */
  // Primero se aplican los filtros. El ancho disponible determina cuántos resultados caben en la página.
  function pager(host, getRows, {sizeDesktop=8,sizeMobile=4,filter=null,label='registros',rowSync=null}={}) {
    if(!host)return null;
    const controls=make('nav','yc-pager');
    controls.setAttribute('aria-label',`Paginación de ${label}`);
    const info=make('span','yc-pager-info');
    const actions=make('div','yc-pager-buttons');
    const prev=make('button','','‹');prev.type='button';prev.setAttribute('aria-label','Página anterior');
    const numbers=make('div','yc-pager-pages');
    const next=make('button','','›');next.type='button';next.setAttribute('aria-label','Página siguiente');
    actions.append(prev,numbers,next);controls.append(info,actions);host.append(controls);
    let current=1;
    const refresh=()=>{
      const rows=getRows();const eligible=rows.filter(x=>!filter||filter(x));
      const per=window.matchMedia('(max-width:767px)').matches?sizeMobile:sizeDesktop;
      const total=Math.max(1,Math.ceil(eligible.length/per));current=Math.min(Math.max(current,1),total);
      rows.forEach(el=>{el.hidden=true;el.style.display='none';});
      eligible.slice((current-1)*per,current*per).forEach(el=>{el.hidden=false;el.style.removeProperty('display');});
      info.textContent=eligible.length?`Mostrando ${(current-1)*per+1}–${Math.min(current*per,eligible.length)} de ${eligible.length} ${label}`:`No hay ${label} para estos filtros`;
      const visible=Math.min(total,window.matchMedia('(max-width:767px)').matches?3:5);
      const first=Math.max(1,Math.min(current-Math.floor(visible/2),total-visible+1));
      numbers.replaceChildren();
      for(let n=first;n<first+visible;n++){
        const b=make('button','',String(n));b.type='button';b.setAttribute('aria-label',`Página ${n}`);
        if(n===current)b.setAttribute('aria-current','page');
        b.addEventListener('click',()=>{current=n;refresh();});numbers.append(b);
      }
      prev.disabled=current<=1;next.disabled=current>=total;
      if(rowSync)rowSync(current,per,eligible);
    };
    prev.addEventListener('click',()=>{current--;refresh();});
    next.addEventListener('click',()=>{current++;refresh();});
    window.addEventListener('resize',refresh);
    return {refresh,reset:()=>{current=1;refresh();}};
  }
  const agendaControls=make('div','yc-controls');
  const dateFilter=make('div','yc-agenda-date');
  // La agenda admite fechas pasadas y domingos porque también permite consultar el historial.
  // Al abrirla en domingo se propone el siguiente día hábil.
  const agendaInitialDate = sunday(dateCR().iso) ? firstBookableDate() : dateCR().iso;
  let activeDate=agendaInitialDate;
  const dateLabel=make('label','yc-agenda-label','Fecha de agenda');
  const allDates=make('label','yc-all-dates');const check=make('input');check.type='checkbox';check.checked=Boolean(agendaClient&&!agendaAdmin);
  allDates.append(icon('calendar2-check'),check,make('span','','Todas las fechas'));
  allDates.setAttribute('title','Mostrar todas las fechas de la agenda');
  dateFilter.append(dateLabel);agendaControls.append(dateFilter,allDates);
  const search=make('input','yc-search');search.type='search';
  search.placeholder=agendaClient && !agendaAdmin ? 'Buscar por barbero en mis citas…' : 'Buscar cliente o barbero…';
  search.setAttribute('aria-label',agendaClient && !agendaAdmin ? 'Buscar en mis citas' : 'Buscar citas');
  agendaControls.append(search,allDates);
  if (agendaAdmin||agendaClient) {
    agendaPanel.insertBefore(agendaControls,agendaPanel.querySelector('.yc-summary')||agendaAdmin||agendaClient);
    const agendaDate=datePicker({hiddenId:'ycVirtualFecha',host:dateFilter,forAgenda:true});
    // Reservas: domingos prohibidos. Agenda: se pueden consultar si el usuario los elige.
    // Solo se evita empezar en un dia cerrado.
    agendaDate?.setDate(agendaInitialDate,true);
    // DatePicker puede trabajar como filtro sin input hidden real.
    if(agendaDate){const s=agendaDate.selects;const update=()=>{activeDate=toISO(+s.anio.value,+s.mes.value,+s.dia.value);adminPager?.reset();mobilePager?.reset();clientPager?.reset();};
      Object.values(s).forEach(el=>el.addEventListener('change',update));}
  }
  const filterAgenda=(el)=>{
    if(!el.textContent.toLocaleLowerCase('es').includes(search.value.trim().toLocaleLowerCase('es')))return false;
    if(check.checked)return true;
    const dateFromBtn=el.querySelector('.btn-abrir-editar')?.dataset.fecha;
    const displayDate=el.querySelector('.date-cell,.cita-fecha,.cita-card-date, h3')?.textContent || el.textContent;
    const dateMatch=dateFromBtn || ((displayDate.match(/(\d{2})\/(\d{2})\/(\d{4})/)||[]).slice(1).reverse().join('-'));
    return dateMatch===activeDate;
  };
  let adminPager=null,clientPager=null,mobilePager=null;
  const tableRows=$$('.agenda-table tbody tr',agendaPanel);
  const mobileRows=$$('.cita-carousel-card',agendaPanel);
  // Acciones del movil: nombre visible, además del icono y el aria-label original.
  $$('.agenda-mobile .cita-card-footer .table-action',agendaPanel).forEach(button=>{
    if (button.querySelector('.yc-action-label')) return;
    const fallback = button.matches('.action-attend') ? 'Recibir' :
      button.matches('.action-edit') ? 'Editar' :
      button.matches('.action-block') ? 'Bloquear' :
      button.matches('.action-cancel') ? 'Cancelar' : '';
    const text = fallback || button.getAttribute('aria-label') || button.title;
    if (text) button.append(make('span','yc-action-label',text));
  });
  if (agendaAdmin && tableRows.length) {
    const tableHost=$('.agenda-table-wrapper',agendaPanel)||agendaAdmin;
    adminPager=pager(tableHost,()=>tableRows,{filter:filterAgenda,label:'citas',sizeDesktop:8,sizeMobile:5});
    const mobileHost=$('.agenda-mobile',agendaPanel);
    if(mobileHost && mobileRows.length)mobilePager=pager(mobileHost,()=>mobileRows,{filter:filterAgenda,label:'citas',sizeDesktop:8,sizeMobile:4});
  }
  if(agendaClient){const nodes=$$('.cliente-cita-card',agendaClient);
    clientPager=pager($('.cliente-citas-grid',agendaClient)||agendaClient,()=>nodes,{filter:filterAgenda,label:'citas',sizeDesktop:8,sizeMobile:4});}
  check.addEventListener('change',()=>{adminPager?.reset();mobilePager?.reset();clientPager?.reset();});
  search.addEventListener('input',()=>{adminPager?.reset();mobilePager?.reset();clientPager?.reset();});
  adminPager?.refresh();mobilePager?.refresh();clientPager?.refresh();

  /* Historial: el paginador nuevo controla todos los registros visibles; se
     deshabilita visualmente el paginador legado, no se eliminan sus datos. */
  if(history){
    const actions=make('div','yc-history-controls');
    const q=make('input','yc-search');q.type='search';q.placeholder='Buscar en historial…';q.setAttribute('aria-label','Buscar en historial');
    const state=make('select','yc-history-state');state.setAttribute('aria-label','Filtrar estado');
    [['','Todos los estados'],['Finalizada','Finalizadas'],['Cancelada','Canceladas'],['Bloqueada','Bloqueadas']].forEach(([val,text])=>state.add(new Option(text,val)));
    actions.append(q,state);history.querySelector('.card-header')?.after(actions);
    const rows=$$('.historial-cita-row',history);const legacy=$('#historialPaginacion',history);
    if(legacy)legacy.hidden=true;
    const hPager=pager($('.history-list',history)||history,()=>rows,{filter:el=>el.textContent.toLowerCase().includes(q.value.trim().toLowerCase())&&(!state.value||el.textContent.includes(state.value)),label:'registros',sizeDesktop:10,sizeMobile:5});
    q.addEventListener('input',()=>hPager?.reset());state.addEventListener('change',()=>hPager?.reset());hPager?.refresh();
  }

  /* Consulta por barbero: paginación tras cada actualización de AJAX. */
  if(schedule){
    const target=$('#contenedorResultadosHorario',schedule);
    if(target){
      let activeGroups=[];let schedulePager;
      function mountSchedulePage(){
        const groups=Array.from(target.querySelectorAll('.disponibilidad-grupo'));
        if(!groups.length || groups.length===activeGroups.length && groups.every((g,i)=>g===activeGroups[i]))return;
        activeGroups=groups;
        target.querySelector('.yc-pager')?.remove();
        schedulePager=pager(target,()=>activeGroups,{sizeDesktop:4,sizeMobile:2,label:'barberos'});
        schedulePager.refresh();
      }
      // Cuando AJAX sustituye los resultados, el paginador debe apuntar a los nuevos grupos de barberos.
      const observer=new MutationObserver(records=>{
        if(records.some(r=>Array.from(r.addedNodes).some(node=>node.nodeType===1 &&
          (node.matches?.('.schedule-result')||node.querySelector?.('.schedule-result')))))mountSchedulePage();
      });
      observer.observe(target,{childList:true,subtree:false});mountSchedulePage();
    }
  }
  /* Confirmación integrada en Yampi: conserva el POST y antiforgery.
     Si JS no carga, los onsubmit originales siguen usando confirm() nativo. */
  const confirmation = make('div','yc-confirm-backdrop');
  confirmation.hidden=true;
  const dialog=make('section','yc-confirm-dialog');dialog.setAttribute('role','dialog');
  dialog.setAttribute('aria-modal','true');dialog.setAttribute('aria-labelledby','yc-confirm-title');
  dialog.setAttribute('aria-describedby','yc-confirm-description');
  const cIcon=icon('calendar-x');cIcon.classList.add('yc-confirm-symbol');
  const cTitle=make('h3','','¿Cancelar esta cita?');cTitle.id='yc-confirm-title';
  const cDescription=make('p','','La cita dejará de estar activa. Esta acción no se puede deshacer.');cDescription.id='yc-confirm-description';
  const cActions=make('div','yc-confirm-actions');
  const cNo=make('button','yc-confirm-no','Volver');cNo.type='button';
  const cYes=make('button','yc-confirm-yes','Sí, cancelar');cYes.type='button';
  cActions.append(cNo,cYes);dialog.append(cIcon,cTitle,cDescription,cActions);confirmation.append(dialog);
  document.body.append(confirmation);
  let pendingForm=null;let beforeDialog=null;
  function closeConfirmation(){
    confirmation.hidden=true;document.body.classList.remove('yc-confirm-open');
    pendingForm=null;beforeDialog?.focus?.({preventScroll:true});
  }
  function openConfirmation(form){
    pendingForm=form;beforeDialog=document.activeElement;
    const isBlock=/\/Bloquear(?:\?|$)/i.test(form.action);
    cIcon.className='bi yc-confirm-symbol bi-'+(isBlock?'lock':'calendar-x');
    cTitle.textContent=isBlock?'¿Bloquear esta cita?':'¿Cancelar esta cita?';
    cDescription.textContent=isBlock?
      'El horario quedará bloqueado y no podrá reservarse.':
      'La cita pasará a Cancelada y su horario quedará libre para otra reserva.';
    cYes.textContent=isBlock?'Sí, bloquear':'Sí, cancelar';
    confirmation.hidden=false;document.body.classList.add('yc-confirm-open');cNo.focus({preventScroll:true});
  }
  for (const form of $$('form.citas-inline-form[onsubmit*="confirm("]')) {
    // Se sustituye SOLO cuando el modal propio está preparado.
    form.onsubmit=null;form.removeAttribute('onsubmit');
    form.addEventListener('submit',event=>{
      // La marca permite que el segundo envío, ya confirmado, pase sin abrir el diálogo otra vez.
      if (form.dataset.ycConfirmed==='1') return;
      event.preventDefault();event.stopImmediatePropagation();openConfirmation(form);
    },true);
  }
  cNo.addEventListener('click',closeConfirmation);
  cYes.addEventListener('click',()=>{
    const form=pendingForm;if(!form)return;
    confirmation.hidden=true;document.body.classList.remove('yc-confirm-open');
    pendingForm=null;form.dataset.ycConfirmed='1';
    // requestSubmit conserva las validaciones del formulario y su token antifalsificación.
    form.requestSubmit();
  });
  confirmation.addEventListener('click',event=>{if(event.target===confirmation)closeConfirmation();});
  document.addEventListener('keydown',event=>{
    if(confirmation.hidden)return;
    if(event.key==='Escape'){event.preventDefault();closeConfirmation();}
    if(event.key==='Tab'){
      const current=document.activeElement;
      if(event.shiftKey && current===cNo){event.preventDefault();cYes.focus();}
      else if(!event.shiftKey && current===cYes){event.preventDefault();cNo.focus();}
    }
  });

  window.addEventListener('resize',()=>{
    positionSheetActions();
    positionBookingSummaries();
    const sheet=window.matchMedia('(max-width: 767px)').matches && Boolean(agendaAdmin||agendaClient) && (currentState.tab==='crear'||currentState.tab==='editar');
    document.body.classList.toggle('yc-lock-page',sheet);
    root.classList.toggle('yc-mobile-sheet',sheet);
    if(panels.agenda)panels.agenda.hidden=!sheet && currentState.tab!=='agenda';
  });
  switchTab(menu[0]?.key||'agenda');
  if(edit && $('#editInputIdCita')?.value && document.location.search.includes('editarId=')){edit.classList.remove('closed');switchTab('editar');}
});


/* ===============================================================
   CITAS: correcciones de interfaz consolidadas (no cargar scripts extra).
   =============================================================== */
/* YAMPI BARBER SHOP | Ajustes para Citas V3
 * No modifica formularios, endpoints, permisos ni validaciones del servidor.
 * Cargar DESPUES de yampi-citas-v3.js.
 */
(() => {
  'use strict';

  function iniciar() {
    const root = document.querySelector('.citas-page.yc-v3');
    if (!root || root.dataset.ycAjustesListos === '1') return;
    root.dataset.ycAjustesListos = '1';

    // 0. En V3 la fecha se inserta antes de la etiqueta. Dejarla encima, como corresponde.
    const grupoFecha = root.querySelector('.yc-agenda-date');
    const etiquetaFecha = grupoFecha?.querySelector('.yc-agenda-label');
    const fechas = grupoFecha?.querySelector('.yc-date-triplet');
    if (etiquetaFecha && fechas) grupoFecha.insertBefore(etiquetaFecha, fechas);

    // 2. Evitar que un mensaje de error anterior quede dentro del editor al volver a abrirlo.
    root.addEventListener('click', (event) => {
      if (event.target.closest('.btn-abrir-editar')) {
        const error = root.querySelector('#formEditarCita .yc-booking-error');
        if (error) { error.textContent = ''; error.hidden = true; }
      }
      // En telefono, navegar desde el menu inferior tambien devuelve al inicio.
      if (event.target.closest('.yc-mobile-nav [data-yc-go]')) {
        requestAnimationFrame(() => {
          const panel = root.querySelector('.yc-panel[data-yc-panel]:not([hidden])');
          if (panel && panel.getBoundingClientRect().top < 0) panel.scrollTop = 0;
          window.scrollTo({ top: 0, left: 0, behavior: 'instant' });
        });
      }
    });

    // El selector original conserva el estado del filtro. La lista flotante refleja sus opciones
    // y comunica los cambios al mismo manejador que actualiza el historial.
    const selector = root.querySelector('.yc-history-controls select.yc-history-state');
    if (selector && !root.querySelector('.yc-history-dropdown')) {
      const wrap = document.createElement('div');
      wrap.className = 'yc-history-dropdown';
      const disparador = document.createElement('button');
      disparador.type = 'button';
      disparador.className = 'yc-history-trigger';
      disparador.setAttribute('aria-haspopup', 'listbox');
      disparador.setAttribute('aria-expanded', 'false');
      const valor = document.createElement('span');
      const flecha = document.createElement('i');
      flecha.className = 'bi bi-chevron-down';
      flecha.setAttribute('aria-hidden', 'true');
      disparador.append(valor, flecha);
      const lista = document.createElement('div');
      lista.className = 'yc-history-menu';
      lista.setAttribute('role', 'listbox');
      lista.setAttribute('aria-label', 'Estado de las citas del historial');
      lista.hidden = true;
      const opciones = [...selector.options].map(o => {
        const boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'yc-history-option';
        boton.textContent = o.textContent;
        boton.dataset.valor = o.value;
        boton.setAttribute('role', 'option');
        boton.tabIndex = -1;
        boton.addEventListener('click', () => seleccionar(o.value));
        lista.append(boton);
        return boton;
      });
      function actualizar() {
        valor.textContent = selector.selectedOptions[0]?.textContent || 'Todos los estados';
        opciones.forEach(b => {
          const seleccionado = b.dataset.valor === selector.value;
          b.setAttribute('aria-selected', String(seleccionado));
          b.classList.toggle('is-selected', seleccionado);
        });
      }
      function cerrar(foco = false) {
        lista.hidden = true;
        disparador.setAttribute('aria-expanded', 'false');
        if (foco) disparador.focus();
      }
      function abrir() {
        lista.hidden = false;
        disparador.setAttribute('aria-expanded', 'true');
        (opciones.find(b => b.dataset.valor === selector.value) || opciones[0])?.focus();
      }
      function seleccionar(v) {
        selector.value = v;
        selector.dispatchEvent(new Event('change', { bubbles: true }));
        actualizar();
        cerrar(true);
      }
      disparador.addEventListener('click', () => lista.hidden ? abrir() : cerrar());
      lista.addEventListener('keydown', event => {
        const indice = opciones.indexOf(document.activeElement);
        if (event.key === 'Escape' || event.key === 'Tab') {
          if (event.key === 'Escape') event.preventDefault();
          cerrar(event.key === 'Escape');
        } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
          event.preventDefault();
          const delta = event.key === 'ArrowDown' ? 1 : -1;
          opciones[(indice + delta + opciones.length) % opciones.length].focus();
        } else if (event.key === 'Home') {
          event.preventDefault(); opciones[0].focus();
        } else if (event.key === 'End') {
          event.preventDefault(); opciones[opciones.length - 1].focus();
        }
      });
      document.addEventListener('pointerdown', event => {
        if (!wrap.contains(event.target)) cerrar();
      });
      selector.classList.add('yc-history-state-native');
      selector.setAttribute('tabindex', '-1');
      selector.setAttribute('aria-hidden', 'true');
      selector.after(wrap);
      wrap.append(disparador, lista);
      actualizar();
    }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', iniciar, { once: true });
  } else {
    iniciar();
  }
})();
