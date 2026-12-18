namespace WebApplicationAPP.Models;
// Cada barbero tiene su propia lista de horas libres para la fecha consultada.
public sealed class DisponibilidadDiaVM
{
    public int IdBarbero { get; set; }
    public string Barbero { get; set; } = "";
    public List<string> HorasDisponibles { get; set; } = new();
}
