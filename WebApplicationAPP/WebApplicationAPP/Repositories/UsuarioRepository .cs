using WebApplicationAPP.Data;
using WebApplicationAPP.Models;

namespace WebApplicationAPP.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly YampiBarbershopContext _context;

        public UsuarioRepository(YampiBarbershopContext context)
        {
            _context = context;
        }

        public List<Usuario> Listar()
        {
            return _context.Usuarios.ToList();
        }

        // FirstOrDefault puede devolver null si la cuenta desapareció. El operador ! solo silencia la advertencia.
        public Usuario Obtener(int id)
        {
            return _context.Usuarios
           .FirstOrDefault(x => x.IdUsuario == id)!;
        }

        // Cada operación de escritura confirma los cambios pendientes del contexto antes de volver al llamador.
        public void Insertar(Usuario u)
        {
            _context.Usuarios.Add(u);

            _context.SaveChanges();
        }

        public void Actualizar(Usuario u)
        {
            _context.Usuarios.Update(u);

            _context.SaveChanges();
        }

        // Las comprobaciones de duplicados usan Any para consultar la existencia sin cargar la cuenta completa.
        public bool ExisteUsername(string username)
        {
            return _context.Usuarios
                .Any(x => x.Username == username);
        }

        public bool ExisteCorreo(string correo)
        {
            return _context.Usuarios
                .Any(x => x.CorreoElectronico == correo);
        }
    }
}