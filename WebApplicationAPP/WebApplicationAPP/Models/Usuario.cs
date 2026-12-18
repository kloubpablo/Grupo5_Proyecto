using System;
using System.Collections.Generic;

namespace WebApplicationAPP.Models;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    public string Nombre { get; set; } = null!;

    // El avatar usa las primeras dos palabras del nombre y muestra una U cuando el nombre está vacío.
    public string Iniciales => string.Concat(
        (string.IsNullOrWhiteSpace(Nombre) ? "Usuario" : Nombre)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(p => char.ToUpper(p[0])));

    public string Username { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public int IdRol { get; set; }

    public string CorreoElectronico { get; set; } = null!;

    // Una contraseña temporal obliga a completar el cambio antes de acceder a las funciones de la cuenta.
    public bool ContraTemp { get; set; }

    public bool Estado { get; set; }

    public virtual Role IdRolNavigation { get; set; } = null!;

}
