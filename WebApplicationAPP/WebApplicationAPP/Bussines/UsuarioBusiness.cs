using WebApplicationAPP.Models;
using WebApplicationAPP.Repositories;

namespace WebApplicationAPP.Business
{
    public class UsuarioBusiness
    {
        private readonly IUsuarioRepository _repo;

        public UsuarioBusiness(IUsuarioRepository repo)
        {
            _repo = repo;
        }

        // Las consultas se delegan al repositorio. Las operaciones de escritura devuelven un mensaje al llamador.
        public List<Usuario> Listar()
        {
            return _repo.Listar();
        }

        public Usuario Obtener(int id)
        {
            return _repo.Obtener(id);
        }

        public string Insertar(Usuario u)
        {
            // Se informa primero si el nombre de usuario está ocupado para evitar una segunda consulta innecesaria.
            if (_repo.ExisteUsername(u.Username))
                return "El username ya existe";

            // El correo también debe ser único, aunque el nombre de usuario esté disponible.
            if (_repo.ExisteCorreo(u.CorreoElectronico))
                return "El correo ya existe";

            _repo.Insertar(u);

            return "OK";
        }

        public string Actualizar(Usuario u)
        {
            var existente = _repo.Obtener(u.IdUsuario);

            if (existente == null)
                return "No existe";

            // Se copian los campos editables sobre el registro actual para conservar su estado y la marca de contraseña temporal.
            existente.Nombre = u.Nombre;
            existente.Username = u.Username;
            existente.CorreoElectronico = u.CorreoElectronico;
            existente.PasswordHash = u.PasswordHash;
            existente.IdRol = u.IdRol;

            _repo.Actualizar(existente);

            return "OK";
        }
    }
}