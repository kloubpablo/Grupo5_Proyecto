using WebApplicationAPP.Models;

namespace WebApplicationAPP.Repositories
{
    // UsuarioBusiness depende de este contrato para consultar duplicados y guardar cambios en las cuentas.
    public interface IUsuarioRepository
    {
        List<Usuario> Listar();

        Usuario Obtener(int id);

        void Insertar(Usuario u);

        void Actualizar(Usuario u);

        bool ExisteUsername(string username);

        bool ExisteCorreo(string correo);
    }
}
