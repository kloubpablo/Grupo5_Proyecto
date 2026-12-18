namespace WebApplicationAPP.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        // La vista omite el bloque de diagnóstico cuando falta el identificador de la solicitud.
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}