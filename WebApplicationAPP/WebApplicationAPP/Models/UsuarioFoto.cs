namespace WebApplicationAPP.Models;

// La foto se carga por separado para que los listados de usuarios no transporten los bytes de la imagen.
public sealed class UsuarioFoto
{
    public int IdUsuario { get; set; }
    public required byte[] Imagen { get; set; }
}
