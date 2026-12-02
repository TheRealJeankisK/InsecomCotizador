namespace InsecomCotizador.Models;

// resultado de la pagina de reportes (no es tabla, lo armo en ReportesController)
public class Reportes
{
    // resumen general
    public int Aprobadas { get; set; }
    public int Rechazadas { get; set; }
    public int Borradores { get; set; }
    public decimal TasaAprobacion { get; set; }     // aprobadas / (aprobadas + rechazadas)
    public decimal TotalVendido { get; set; }       // suma del subtotal (sin iva) de las aprobadas
    public decimal TotalDesperdicio { get; set; }   // merma guardada en las aprobadas
    public decimal DesperdicioPct { get; set; }     // merma / costo de las aprobadas
    public int AprobadasBaratas { get; set; }
    public int AprobadasRapidas { get; set; }

    public List<FilaVendedor> Vendedores { get; set; } = new();
    public List<FilaMerma> Mermas { get; set; } = new();
    public List<FilaProducto> Productos { get; set; } = new();
    public List<FilaProveedor> Proveedores { get; set; } = new();
    public List<FilaSector> Sectores { get; set; } = new();
}

// ranking de vendedores
public class FilaVendedor
{
    public string Nombre { get; set; } = "";
    public int Aprobadas { get; set; }
    public int Rechazadas { get; set; }
    public int Borradores { get; set; }
    public decimal Vendido { get; set; }
    public decimal Comision { get; set; }
    public decimal TasaExito { get; set; }
}

// cuanto material se pierde por corte en lo que ya se aprobo
public class FilaMerma
{
    public string Material { get; set; } = "";
    public string Unidad { get; set; } = "";
    public decimal MermaPct { get; set; }
    public decimal Cantidad { get; set; }
    public decimal Valor { get; set; }
}

// productos vendidos y cuanto desperdician por unidad
public class FilaProducto
{
    public string Nombre { get; set; } = "";
    public int Unidades { get; set; }
    public decimal Ingresos { get; set; }
    public decimal MermaPorUnidad { get; set; }     // dinero que se pierde por corte al fabricar 1
}

// comparativa de proveedores con sus precios
public class FilaProveedor
{
    public string Nombre { get; set; } = "";
    public int Materiales { get; set; }             // cuantos materiales vende
    public int VecesMasBarato { get; set; }         // en cuantos es el de menor precio
    public int VecesMasRapido { get; set; }         // en cuantos es el que entrega antes
    public decimal DiasPromedio { get; set; }
    public decimal SobrecostoPromedio { get; set; } // % promedio sobre el costo de bodega
}

// ventas por sector del cliente
public class FilaSector
{
    public string Sector { get; set; } = "";
    public int Aprobadas { get; set; }
    public decimal Vendido { get; set; }
}
