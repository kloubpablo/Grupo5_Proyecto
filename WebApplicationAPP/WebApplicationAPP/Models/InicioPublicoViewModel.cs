
using WebApplicationAPP.Models;

namespace WebApplicationAPP.Models
{
    // La portada puede mostrar cada sección aunque aún falten datos de las demás.
    public class InicioPublicoViewModel
    {
        public List<Servicio> Servicios { get; set; } = new();

        public List<string> ImagenesGaleria { get; set; } = new();

        public Contacto? Contacto { get; set; }
    }
}
