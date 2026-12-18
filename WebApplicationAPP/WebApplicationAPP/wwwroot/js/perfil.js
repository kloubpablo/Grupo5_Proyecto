
document.addEventListener("DOMContentLoaded", function () {

    const pagina = document.getElementById("perfilPagina");
    const formulario = document.getElementById("perfilFormulario");
    const avatarButton = document.getElementById("perfilAvatarButton");
    const avatarImagen = document.getElementById("perfilAvatarImagen");
    const fotoCabecera = document.getElementById("yampiFotoPerfil");
    const avatarIniciales = document.getElementById("perfilIniciales");
    const fotoInput = document.getElementById("perfilFotoInput");
    const btnCambiarFoto = document.getElementById("perfilCambiarFoto");
    const btnEliminarFoto = document.getElementById("perfilEliminarFoto");
    const fotoEstado = document.getElementById("perfilFotoEstado");

    let vistaPreviaUrl;

    function mostrarEstado(mensaje = "", error = false) {
        fotoEstado.textContent = mensaje;
        fotoEstado.hidden = !mensaje;
        fotoEstado.classList.toggle("error", error);
        fotoEstado.classList.toggle("success", Boolean(mensaje) && !error);
    }

    function bloquearControles(bloqueado) {
        avatarButton.disabled = bloqueado;
        btnCambiarFoto.disabled = bloqueado;
        btnEliminarFoto.disabled = bloqueado;
        fotoInput.disabled = bloqueado;
    }

    // La misma URL temporal permite actualizar las imágenes del perfil y de la barra de navegación.
    function mostrarFoto(imagen) {
        const urlAnterior = vistaPreviaUrl;
        vistaPreviaUrl = imagen ? URL.createObjectURL(imagen) : undefined;
        if (vistaPreviaUrl) {
            avatarImagen.src = vistaPreviaUrl;
            if (fotoCabecera) fotoCabecera.src = vistaPreviaUrl;
        } else {
            avatarImagen.removeAttribute("src");
            if (fotoCabecera) {
                fotoCabecera.hidden = true;
                fotoCabecera.removeAttribute("src");
            }
        }
        if (urlAnterior) URL.revokeObjectURL(urlAnterior);

        avatarImagen.hidden = !imagen;
        avatarIniciales.hidden = Boolean(imagen);
        btnEliminarFoto.hidden = !imagen;
    }

    // El servidor devuelve una imagen para la consulta y una respuesta sin contenido cuando falta la foto o termina un cambio.
    async function solicitarFoto(url, cuerpo, mensajeError) {
        let respuesta;
        try {
            respuesta = await fetch(url, {
                method: cuerpo ? "POST" : "GET",
                body: cuerpo,
                cache: "no-store",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
        } catch {
            throw new Error(mensajeError);
        }

        if (respuesta.status === 204) return null;
        if (!cuerpo && respuesta.ok && respuesta.headers.get("Content-Type") === "image/jpeg") {
            return respuesta.blob();
        }
        if (respuesta.status === 401 || respuesta.status === 403) {
            throw new Error("Inicia sesión de nuevo para administrar tu foto.");
        }
        if (!respuesta.ok && respuesta.headers.get("Content-Type")?.includes("application/json")) {
            const error = await respuesta.json().catch(() => null);
            if (error?.mensaje) throw new Error(error.mensaje);
        }
        throw new Error(mensajeError);
    }

    // Los cambios de foto se envían por separado con el token del formulario de perfil.
    function crearFormularioFoto() {
        const datos = new FormData();
        const token = formulario.querySelector('input[name="__RequestVerificationToken"]');
        datos.append(token.name, token.value);
        return datos;
    }

    async function cargarFoto() {
        bloquearControles(true);
        try {
            const imagen = await solicitarFoto(pagina.dataset.fotoUrl, null, "No se pudo cargar la foto de perfil.");
            mostrarFoto(imagen);
        } catch (error) {
            mostrarEstado(error.message, true);
        } finally {
            bloquearControles(false);
        }
    }

    function abrirSelectorFoto() {
        fotoInput.click();
    }

    avatarButton.addEventListener("click", abrirSelectorFoto);
    btnCambiarFoto.addEventListener("click", abrirSelectorFoto);
    avatarImagen.addEventListener("error", () => {
        mostrarFoto(null);
        mostrarEstado("No se pudo mostrar la foto de perfil.", true);
    });

    async function prepararFoto(archivo) {
        const url = URL.createObjectURL(archivo);
        try {
            const original = new Image();
            original.src = url;
            await original.decode();

            // Se recorta un cuadrado centrado y se escala a las dimensiones JPEG que espera el servidor.
            const canvas = document.createElement("canvas");
            canvas.width = canvas.height = 320;
            const lado = Math.min(original.naturalWidth, original.naturalHeight);
            const origenX = (original.naturalWidth - lado) / 2;
            const origenY = (original.naturalHeight - lado) / 2;

            canvas.getContext("2d").drawImage(
                original, origenX, origenY, lado, lado, 0, 0, canvas.width, canvas.height
            );

            return await new Promise((resolve, reject) => {
                canvas.toBlob(imagen => {
                    if (imagen) resolve(imagen);
                    else reject(new Error("No se pudo preparar la foto."));
                }, "image/jpeg", 0.82);
            });
        } catch {
            throw new Error("No se pudo procesar la imagen.");
        } finally {
            URL.revokeObjectURL(url);
        }
    }

    fotoInput.addEventListener("change", async () => {
        const archivo = fotoInput.files[0];
        fotoInput.value = "";
        if (!archivo) return;

        if (!["image/jpeg", "image/png", "image/webp"].includes(archivo.type)) {
            mostrarEstado("Selecciona una imagen JPG, PNG o WebP.", true);
            return;
        }
        if (archivo.size > 2 * 1024 * 1024) {
            mostrarEstado("La imagen no puede superar los 2 MB.", true);
            return;
        }

        bloquearControles(true);
        mostrarEstado();
        try {
            const imagen = await prepararFoto(archivo);
            const datos = crearFormularioFoto();
            datos.append("foto", imagen, "perfil.jpg");
            // La vista previa se actualiza después de que el servidor confirme el guardado.
            await solicitarFoto(pagina.dataset.guardarFotoUrl, datos, "No se pudo guardar la foto de perfil.");
            mostrarFoto(imagen);
            mostrarEstado("Foto guardada en tu cuenta.");
        } catch (error) {
            mostrarEstado(error.message, true);
        } finally {
            bloquearControles(false);
        }
    });

    btnEliminarFoto.addEventListener("click", async () => {
        if (!confirm("¿Deseas eliminar tu foto de perfil?")) return;

        bloquearControles(true);
        mostrarEstado();
        try {
            await solicitarFoto(
                pagina.dataset.eliminarFotoUrl, crearFormularioFoto(), "No se pudo eliminar la foto de perfil."
            );
            mostrarFoto(null);
            mostrarEstado("Foto de perfil eliminada.");
        } catch (error) {
            mostrarEstado(error.message, true);
        } finally {
            bloquearControles(false);
        }
    });

    // ==========================================
    // GAVETA DE CONTRASEÑA
    // ==========================================

    const togglePassword = document.getElementById(
        "perfilTogglePassword"
    );

    const passwordDrawer = document.getElementById(
        "perfilPasswordDrawer"
    );

    const toggleTexto = document.getElementById(
        "perfilPasswordToggleText"
    );

    const inputPassword = document.getElementById(
        "perfilPassword"
    );

    const inputConfirmar = document.getElementById(
        "perfilConfirmarPassword"
    );

    const passwordError = document.getElementById(
        "perfilPasswordError"
    );

    function abrirGaveta() {

        passwordDrawer.classList.add("open");

        passwordDrawer.setAttribute(
            "aria-hidden",
            "false"
        );

        togglePassword.classList.add("active");

        togglePassword.setAttribute(
            "aria-expanded",
            "true"
        );

        toggleTexto.textContent = "Cancelar cambio";

        inputPassword.disabled = false;
        inputConfirmar.disabled = false;

        inputPassword.focus();
    }

    function cerrarGaveta() {

        passwordDrawer.classList.remove("open");

        passwordDrawer.setAttribute(
            "aria-hidden",
            "true"
        );

        togglePassword.classList.remove("active");

        togglePassword.setAttribute(
            "aria-expanded",
            "false"
        );

        toggleTexto.textContent = "Cambiar contraseña";

        // Se vacían los campos al cerrar la sección para que un cambio de perfil
        // no envíe una contraseña que el usuario descartó.

        inputPassword.value = "";
        inputConfirmar.value = "";

        inputPassword.disabled = true;
        inputConfirmar.disabled = true;

        passwordError.hidden = true;

        // Restaurar campos ocultos
        inputPassword.type = "password";
        inputConfirmar.type = "password";
    }

    togglePassword.addEventListener("click", function () {

        if (passwordDrawer.classList.contains("open")) {
            cerrarGaveta();
        } else {
            abrirGaveta();
        }
    });

    // ==========================================
    // MOSTRAR U OCULTAR CONTRASEÑA
    // ==========================================

    document.querySelectorAll(
        ".perfil-show-password"
    ).forEach(function (boton) {

        boton.addEventListener("click", function () {

            const objetivo = document.getElementById(
                this.dataset.target
            );

            if (!objetivo) return;

            const visible = objetivo.type === "text";

            objetivo.type = visible
                ? "password"
                : "text";

            const icono = this.querySelector("i");

            icono.className = visible
                ? "bi bi-eye"
                : "bi bi-eye-slash";

            this.setAttribute(
                "aria-label",
                visible
                    ? "Mostrar contraseña"
                    : "Ocultar contraseña"
            );
        });
    });

    // ==========================================
    // VALIDAR CONTRASEÑA ANTES DE GUARDAR
    // ==========================================

    formulario.addEventListener("submit", function (evento) {

        if (!passwordDrawer.classList.contains("open")) {
            return;
        }

        const password = inputPassword.value;
        const confirmar = inputConfirmar.value;

        passwordError.hidden = true;

        // Si ambos campos están vacíos se conservan las credenciales actuales.

        if (!password && !confirmar) {
            return;
        }

        if (!password || password.length < 8) {

            evento.preventDefault();

            passwordError.textContent =
                "La contraseña debe tener al menos 8 caracteres.";

            passwordError.hidden = false;
            inputPassword.focus();

            return;
        }

        if (password !== confirmar) {

            evento.preventDefault();

            passwordError.textContent =
                "Las contraseñas no coinciden.";

            passwordError.hidden = false;
            inputConfirmar.focus();
        }
    });

    // ==========================================
    // INICIALIZAR
    // ==========================================

    void cargarFoto();

});
