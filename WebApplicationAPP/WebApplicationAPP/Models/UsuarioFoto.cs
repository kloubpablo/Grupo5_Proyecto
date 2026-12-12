namespace WebApplicationAPP.Models;

public sealed class UsuarioFoto
{
    public int IdUsuario { get; set; }
    public required byte[] Imagen { get; set; }
}
