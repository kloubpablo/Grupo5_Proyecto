using Microsoft.EntityFrameworkCore;
using WebApplicationAPP.Models;

namespace WebApplicationAPP.Services;

// Una sola fuente de reglas para reservas online y clientes presenciales.
// Los turnos se identifican por barbero, fecha y hora de inicio. El último comienza a las 20:30.
public static class AgendaBarberoService
{
    public const int MinutosPorTurno = 30;
    public static readonly TimeOnly Apertura = new(7, 0);
    public static readonly TimeOnly UltimoInicio = new(20, 30);

    public static DateTime AhoraCostaRica()
    {
        // Se prueban los identificadores de zona horaria de IANA y de Windows para usar la fecha local del negocio.
        TimeZoneInfo zona;
        try { zona = TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica"); }
        catch (TimeZoneNotFoundException)
        {
            zona = TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
        }
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona);
    }

    public static bool EsHorarioValido(DateOnly fecha, TimeOnly hora, bool ingresoPresencial = false)
    {
        var ahora = AhoraCostaRica();
        var hoy = DateOnly.FromDateTime(ahora);
        // Primero se descartan los domingos, las fechas pasadas y las horas fuera de la cuadrícula de media hora.
        if (fecha == default || fecha < hoy || fecha.DayOfWeek == DayOfWeek.Sunday)
            return false;
        if (hora < Apertura || hora > UltimoInicio || hora.Second != 0 ||
            (hora.Minute != 0 && hora.Minute != 30))
            return false;

        var inicio = fecha.ToDateTime(hora);
        // La llegada presencial puede usar el turno en curso. Una reserva en línea debe empezar en el futuro.
        return fecha != hoy || (ingresoPresencial
            ? inicio.AddMinutes(MinutosPorTurno) > ahora
            : inicio > ahora);
    }

    // Solo se ofrecen cuentas de barbero activas que ya completaron el cambio de contraseña.
    public static Usuario? BuscarBarbero(YampiBarbershopContext db, int idBarbero) =>
        db.Usuarios.Include(u => u.IdRolNavigation)
          .FirstOrDefault(u => u.IdUsuario == idBarbero && u.Estado && !u.ContraTemp &&
              u.IdRolNavigation.Estado && u.IdRolNavigation.Nombre == "Barbero");

    // Al reprogramar se excluye la propia cita. Una cita bloqueada mantiene ocupado el turno.
    // El nombre sirve de respaldo únicamente para registros antiguos que carecen de ID de barbero.
    public static bool Ocupado(YampiBarbershopContext db, int idBarbero,
        string nombreBarbero, DateOnly fecha, TimeOnly hora, int? excluirCita = null)
    {
        return db.Citas.Any(c => c.Fecha == fecha && c.Hora == hora &&
            (c.Estado == "Activa" || c.Estado == "Bloqueada") &&
            (!excluirCita.HasValue || c.IdCita != excluirCita.Value) &&
            (c.IdBarbero == idBarbero ||
                (c.IdBarbero == null && c.Barbero == nombreBarbero)));
    }

    // El administrador puede gestionar cualquier registro. El barbero necesita una asignación explícita a su cuenta.
    public static bool PuedeGestionar(Usuario usuario, int? idBarbero) =>
        usuario.IdRolNavigation.Nombre == "Administrador" ||
        (usuario.IdRolNavigation.Nombre == "Barbero" && idBarbero.HasValue &&
         usuario.IdUsuario == idBarbero.Value);

    public static bool EsAdministrador(Usuario u) => u.IdRolNavigation.Nombre == "Administrador";
}
