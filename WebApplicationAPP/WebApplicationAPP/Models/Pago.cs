using System;
using System.Collections.Generic;

namespace WebApplicationAPP.Models;

public partial class Pago
{
    public int IdPago { get; set; }

    public int IdCliente { get; set; }

    // Los cobros manuales pueden carecer de atención y quedan fuera de los totales personales del barbero.
    public int? IdAtencion { get; set; }

    public virtual Atencion? Atencion { get; set; }


    public decimal Monto { get; set; }

    public string Metodo { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    // El cierre retira el pago de la caja pendiente y lo conserva en el historial.
    public bool Cerrado { get; set; }
    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
