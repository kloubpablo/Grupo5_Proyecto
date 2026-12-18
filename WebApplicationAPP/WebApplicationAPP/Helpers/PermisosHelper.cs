using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using WebApplicationAPP.Models;

namespace WebApplicationAPP.Helpers
{
    public static class PermisosHelper
    {
        // El rol activo aporta los privilegios asignados y la política determina cuáles son efectivos.
        // Las asignaciones antiguas ajenas al rol no generan acceso efectivo.
        public static HashSet<string> ObtenerPermisos(YampiBarbershopContext db, Usuario usuario)
        {
            var vacio = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (usuario == null || !usuario.Estado || usuario.ContraTemp) return vacio;

            var rol = db.Roles.AsNoTracking()
                .Include(r => r.IdPrivilegios)
                .FirstOrDefault(r => r.IdRol == usuario.IdRol && r.Estado);
            // El administrador se comprueba por separado en TienePermiso y en los consumidores de esta lista.
            if (rol == null || PoliticaPermisos.EsAdministrador(rol.Nombre)) return vacio;

            var asignados = new HashSet<string>(
                rol.IdPrivilegios.Select(p => p.Nombre), StringComparer.OrdinalIgnoreCase);
            return asignados.Where(p => PoliticaPermisos.PuedeAsignar(rol.Nombre, p) &&
                    PoliticaPermisos.DependenciasSatisfechas(asignados, p))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        // El llamador entrega el usuario actual. Aquí se vuelve a consultar su rol con los privilegios vigentes.
        public static bool TienePermiso(YampiBarbershopContext db, Usuario? usuario, string permiso)
        {
            if (usuario == null || string.IsNullOrWhiteSpace(permiso) ||
                !usuario.Estado || usuario.ContraTemp) return false;

            var rol = db.Roles.AsNoTracking()
                .Include(r => r.IdPrivilegios)
                .FirstOrDefault(r => r.IdRol == usuario.IdRol && r.Estado);
            if (rol == null) return false;
            if (PoliticaPermisos.EsAdministrador(rol.Nombre)) return true;
            if (!PoliticaPermisos.PuedeAsignar(rol.Nombre, permiso)) return false;
            var asignados = rol.IdPrivilegios.Select(p => p.Nombre)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            return PoliticaPermisos.EstaHabilitado(asignados, permiso);
        }

        // Esta sobrecarga solo evalúa el rol. Las operaciones que modifican datos deben comprobar también la cuenta.
        public static bool TienePermiso(YampiBarbershopContext db, string? nombreRol, string permiso)
        {
            if (string.IsNullOrWhiteSpace(nombreRol) || string.IsNullOrWhiteSpace(permiso))
                return false;

            var rol = db.Roles.AsNoTracking()
                .Include(r => r.IdPrivilegios)
                .FirstOrDefault(r => r.Nombre == nombreRol && r.Estado);
            if (rol == null) return false;
            if (PoliticaPermisos.EsAdministrador(rol.Nombre)) return true;
            if (!PoliticaPermisos.PuedeAsignar(rol.Nombre, permiso)) return false;

            var activos = rol.IdPrivilegios.Select(p => p.Nombre)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            return PoliticaPermisos.EstaHabilitado(activos, permiso);
        }
    }
}
