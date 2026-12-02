namespace InsecomCotizador.Models;

// resultado del core (no es tabla, lo armo en el controlador para mostrarlo)
public class ResultadoCotizacion
{
    public List<LineaProducto> Productos { get; set; } = new();

    public decimal Costo { get; set; }
    public decimal MargenPct { get; set; }
    public decimal ValorMargen { get; set; }
    public decimal Subtotal { get; set; }
    public decimal IvaPct { get; set; }
    public decimal ValorIva { get; set; }
    public decimal Total { get; set; }
    public decimal ComisionPct { get; set; }
    public decimal Comision { get; set; }
    public int PlazoDias { get; set; }

    // desperdicio: lo que se pierde al cortar (se cobra) y lo que sobra de los paquetes (va a bodega)
    public decimal Desperdicio { get; set; }
    public decimal DesperdicioPct { get; set; }
    public decimal ValorSobrante { get; set; }

    // cosas que impiden aprobar (material sin stock ni proveedor, producto sin receta...)
    public List<string> Problemas { get; set; } = new();
}

// un producto de la cotizacion con el desglose de sus materiales
public class LineaProducto
{
    public int DetalleId { get; set; }
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal Costo { get; set; }
    public decimal PrecioUnitario { get; set; }
    public List<LineaMaterial> Materiales { get; set; } = new();
}

// de donde sale cada material: bodega, proveedor o los dos
public class LineaMaterial
{
    public int MaterialId { get; set; }
    public string Nombre { get; set; } = "";
    public string Unidad { get; set; } = "";
    public decimal Necesito { get; set; }        // lo que pide la receta
    public decimal MermaPct { get; set; }
    public decimal Merma { get; set; }           // lo que se pierde al cortar
    public decimal NecesitoTotal { get; set; }   // receta + merma
    public decimal DeBodega { get; set; }
    public decimal AComprar { get; set; }
    public decimal CostoBodega { get; set; }
    public string? Proveedor { get; set; }
    public decimal PrecioProveedor { get; set; }
    public int DiasEntrega { get; set; }
    public decimal CantidadPorPaquete { get; set; }
    public int Paquetes { get; set; }            // cuantos paquetes completos se compran
    public decimal Comprado { get; set; }        // paquetes x cantidad por paquete
    public decimal Sobrante { get; set; }        // lo que sobra del paquete y va a bodega
    public decimal CostoMerma { get; set; }
    public decimal Subtotal { get; set; }
}
