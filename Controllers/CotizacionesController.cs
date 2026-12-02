using InsecomCotizador.Data;
using InsecomCotizador.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InsecomCotizador.Controllers;

// el core: arma la cotizacion, calcula el precio sugerido y al aprobar descuenta stock y saca la comision
public class CotizacionesController : Controller
{
    private readonly AppDbContext _db;

    public CotizacionesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var lista = await _db.Cotizaciones
            .Include(c => c.Cliente).Include(c => c.Vendedor).Include(c => c.Detalles)
            .OrderByDescending(c => c.Fecha).ToListAsync();
        return View(lista);
    }

    // paso 1: elegir cliente y vendedor
    public async Task<IActionResult> Crear()
    {
        await CargarCombos();
        return View(new Cotizacion());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Cotizacion cotizacion)
    {
        // valido en el back que existan (no confio en el dropdown)
        if (!await _db.Clientes.AnyAsync(c => c.Id == cotizacion.ClienteId))
            ModelState.AddModelError(nameof(Cotizacion.ClienteId), "El cliente no existe.");
        if (!await _db.Vendedores.AnyAsync(v => v.Id == cotizacion.VendedorId))
            ModelState.AddModelError(nameof(Cotizacion.VendedorId), "El vendedor no existe.");

        if (!ModelState.IsValid)
        {
            await CargarCombos();
            return View(cotizacion);
        }

        cotizacion.Fecha = DateTime.Now;
        cotizacion.Estado = EstadoCotizacion.Borrador;
        _db.Cotizaciones.Add(cotizacion);
        await _db.SaveChangesAsync();

        TempData["Mensaje"] = "Cotización creada. Ahora agrega los productos.";
        return RedirectToAction(nameof(Detalle), new { id = cotizacion.Id });
    }

    // paso 2: agregar productos y ver el calculo del core
    public async Task<IActionResult> Detalle(int id, string opcion = Opciones.Barata)
    {
        var cotizacion = await CargarCotizacion(id);
        if (cotizacion == null) return NotFound();

        // si es borrador calculo en vivo; si ya se aprobo muestro lo que se guardo
        if (cotizacion.Estado == EstadoCotizacion.Borrador)
        {
            // calculo las 2 opciones para compararlas lado a lado
            var barata = await Calcular(cotizacion, Opciones.Barata);
            var rapida = await Calcular(cotizacion, Opciones.Rapida);
            ViewBag.Barata = barata;
            ViewBag.Rapida = rapida;

            // el desglose muestra la opcion que se eligio arriba
            if (opcion == Opciones.Rapida)
                ViewBag.Resultado = rapida;
            else
                ViewBag.Resultado = barata;
        }

        ViewBag.Productos = new SelectList(
            await _db.Productos.Where(p => p.Receta.Any()).OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre");
        return View(cotizacion);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarProducto(int cotizacionId, int productoId, int cantidad)
    {
        var cotizacion = await _db.Cotizaciones.Include(c => c.Detalles).FirstOrDefaultAsync(c => c.Id == cotizacionId);
        if (cotizacion == null) return NotFound();

        if (cotizacion.Estado != EstadoCotizacion.Borrador)
        {
            TempData["Error"] = "Solo se pueden cambiar las cotizaciones en borrador.";
        }
        else if (!await _db.Productos.AnyAsync(p => p.Id == productoId))
        {
            TempData["Error"] = "Elige un producto.";
        }
        else if (cantidad < 1 || cantidad > 10000)
        {
            TempData["Error"] = "La cantidad debe estar entre 1 y 10000.";
        }
        else
        {
            // si el producto ya esta, sumo la cantidad en vez de repetir la fila
            var existente = cotizacion.Detalles.FirstOrDefault(d => d.ProductoId == productoId);
            if (existente != null)
                existente.Cantidad += cantidad;
            else
                cotizacion.Detalles.Add(new DetalleCotizacion { ProductoId = productoId, Cantidad = cantidad });

            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Detalle), new { id = cotizacionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuitarProducto(int id)
    {
        var detalle = await _db.DetallesCotizacion.Include(d => d.Cotizacion).FirstOrDefaultAsync(d => d.Id == id);
        if (detalle == null) return NotFound();

        if (detalle.Cotizacion!.Estado == EstadoCotizacion.Borrador)
        {
            _db.DetallesCotizacion.Remove(detalle);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Detalle), new { id = detalle.CotizacionId });
    }

    // paso 3: aprobar = guardo el resultado, descuento stock y queda la comision del vendedor
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int id, string opcion = Opciones.Barata)
    {
        // solo acepto las 2 opciones que existen
        if (opcion != Opciones.Rapida)
            opcion = Opciones.Barata;

        var cotizacion = await CargarCotizacion(id);
        if (cotizacion == null) return NotFound();

        if (cotizacion.Estado != EstadoCotizacion.Borrador)
        {
            TempData["Error"] = "Esta cotización ya no está en borrador.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        // vuelvo a calcular aqui (el stock pudo cambiar desde que se abrio la pagina)
        var r = await Calcular(cotizacion, opcion);
        if (r.Problemas.Any())
        {
            TempData["Error"] = "No se puede aprobar: " + string.Join(" ", r.Problemas);
            return RedirectToAction(nameof(Detalle), new { id, opcion });
        }

        // descuento de bodega lo que sale de bodega y sumo lo que sobro de los paquetes
        foreach (var linea in r.Productos)
        {
            foreach (var m in linea.Materiales)
            {
                if (m.DeBodega > 0 || m.Sobrante > 0)
                {
                    var material = await _db.Materiales.FindAsync(m.MaterialId);
                    material!.Stock -= m.DeBodega;
                    material.Stock += m.Sobrante;
                }
            }
        }

        // guardo el precio de cada producto para que no cambie si luego suben los costos
        foreach (var d in cotizacion.Detalles)
        {
            foreach (var linea in r.Productos)
            {
                if (linea.DetalleId == d.Id)
                    d.PrecioUnitario = linea.PrecioUnitario;
            }
        }

        cotizacion.Costo = r.Costo;
        cotizacion.Subtotal = r.Subtotal;
        cotizacion.Total = r.Total;
        cotizacion.Comision = r.Comision;
        cotizacion.PlazoDias = r.PlazoDias;
        cotizacion.Desperdicio = r.Desperdicio;
        cotizacion.Opcion = opcion;
        cotizacion.Estado = EstadoCotizacion.Aprobada;
        await _db.SaveChangesAsync();

        TempData["Mensaje"] = $"Cotización aprobada con la opción {Opciones.Nombre(opcion).ToLower()}. Se descontó el stock y la comisión de {cotizacion.Vendedor!.Nombre} es ${r.Comision:N2}.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id)
    {
        var cotizacion = await _db.Cotizaciones.FindAsync(id);
        if (cotizacion == null) return NotFound();

        if (cotizacion.Estado == EstadoCotizacion.Borrador)
        {
            cotizacion.Estado = EstadoCotizacion.Rechazada;
            await _db.SaveChangesAsync();
            TempData["Mensaje"] = "Cotización rechazada.";
        }
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var cotizacion = await _db.Cotizaciones.FindAsync(id);
        if (cotizacion == null) return NotFound();

        // una aprobada ya desconto stock, por eso no la dejo borrar
        if (cotizacion.Estado == EstadoCotizacion.Aprobada)
        {
            TempData["Error"] = "No se puede eliminar una cotización aprobada.";
        }
        else
        {
            _db.Cotizaciones.Remove(cotizacion);
            await _db.SaveChangesAsync();
            TempData["Mensaje"] = "Cotización eliminada.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ================= CORE =================
    // por cada producto -> por cada material de su receta -> le sumo la merma de corte
    // -> si hay stock uso bodega, si no el proveedor mas barato comprando paquetes completos (lo que sobra va a bodega)
    // luego costo + margen + iva y la comision del vendedor segun el rango
    // opcion: "barata" elige el proveedor que cobra menos, "rapida" el que entrega antes
    private async Task<ResultadoCotizacion> Calcular(Cotizacion cotizacion, string opcion)
    {
        var r = new ResultadoCotizacion { Opcion = opcion };

        var config = await _db.Configuraciones.FirstOrDefaultAsync();
        r.MargenPct = config?.Margen ?? 0;
        r.IvaPct = config?.IVA ?? 0;

        if (!cotizacion.Detalles.Any())
            r.Problemas.Add("La cotización no tiene productos.");

        // stock que me queda libre mientras recorro (si 2 productos usan el mismo material no lo cuento 2 veces)
        var disponible = new Dictionary<int, decimal>();

        foreach (var detalle in cotizacion.Detalles)
        {
            var producto = detalle.Producto!;
            var linea = new LineaProducto
            {
                DetalleId = detalle.Id, ProductoId = producto.Id, Nombre = producto.Nombre, Cantidad = detalle.Cantidad
            };

            if (!producto.Receta.Any())
                r.Problemas.Add($"{producto.Nombre} no tiene receta.");

            foreach (var item in producto.Receta)
            {
                var material = item.Material!;
                if (!disponible.ContainsKey(material.Id))
                    disponible[material.Id] = material.Stock;

                var lm = new LineaMaterial
                {
                    MaterialId = material.Id, Nombre = material.Nombre, Unidad = material.Unidad,
                    Necesito = item.CantidadPorUnidad * detalle.Cantidad,
                    CostoBodega = material.CostoUnitario,
                    MermaPct = material.MermaPct
                };

                // desperdicio por corte: al cortar lamina o cable siempre se pierde un poco
                lm.Merma = lm.Necesito * material.MermaPct / 100;
                lm.NecesitoTotal = lm.Necesito + lm.Merma;

                // lo que va por unidades no se parte (si salen 2.1 breakers uso 3)
                if (Listas.UnidadesEnteras.Contains(material.Unidad))
                {
                    lm.NecesitoTotal = Math.Ceiling(lm.NecesitoTotal);
                    lm.Merma = lm.NecesitoTotal - lm.Necesito;
                }

                if (disponible[material.Id] >= lm.NecesitoTotal)
                {
                    // alcanza la bodega
                    lm.DeBodega = lm.NecesitoTotal;
                }
                else
                {
                    // uso lo que haya y el resto se compra
                    lm.DeBodega = disponible[material.Id];
                    lm.AComprar = lm.NecesitoTotal - lm.DeBodega;

                    // comparo a todos los proveedores con lo que de verdad pago:
                    // venden paquetes completos (rollo de 100 m), asi que redondeo hacia arriba
                    PrecioProveedor? mejor = null;
                    decimal mejorCosto = 0;
                    int mejorPaquetes = 0;
                    foreach (var precio in material.Precios)
                    {
                        int paquetes = (int)Math.Ceiling(lm.AComprar / precio.CantidadPorPaquete);
                        decimal costoCompra = paquetes * precio.CantidadPorPaquete * precio.Precio;

                        // guardo cada proveedor para mostrar la comparacion en pantalla
                        lm.Opciones.Add(new OpcionProveedor
                        {
                            Proveedor = precio.Proveedor!.Nombre, Precio = precio.Precio, CantidadPorPaquete = precio.CantidadPorPaquete,
                            Paquetes = paquetes, CostoCompra = costoCompra, DiasEntrega = precio.DiasEntrega
                        });

                        // decido si este proveedor es mejor que el que llevo segun la opcion
                        bool esMejor;
                        if (mejor == null)
                            esMejor = true;
                        else if (opcion == Opciones.Rapida)
                            // gana el que entrega antes; si empatan en dias, el mas barato
                            esMejor = precio.DiasEntrega < mejor.DiasEntrega
                                      || (precio.DiasEntrega == mejor.DiasEntrega && costoCompra < mejorCosto);
                        else
                            // gana el que cobra menos; si empatan en costo, el que entrega antes
                            esMejor = costoCompra < mejorCosto
                                      || (costoCompra == mejorCosto && precio.DiasEntrega < mejor.DiasEntrega);

                        if (esMejor)
                        {
                            mejor = precio;
                            mejorCosto = costoCompra;
                            mejorPaquetes = paquetes;
                        }
                    }

                    if (mejor == null)
                    {
                        r.Problemas.Add($"No hay stock suficiente de {material.Nombre} y ningún proveedor lo vende.");
                    }
                    else
                    {
                        lm.Proveedor = mejor.Proveedor!.Nombre;

                        // marco en la comparacion cual quedo elegido
                        foreach (var o in lm.Opciones)
                        {
                            if (o.Proveedor == lm.Proveedor)
                                o.Elegido = true;
                        }

                        lm.PrecioProveedor = mejor.Precio;
                        lm.DiasEntrega = mejor.DiasEntrega;
                        lm.CantidadPorPaquete = mejor.CantidadPorPaquete;
                        lm.Paquetes = mejorPaquetes;
                        lm.Comprado = mejorPaquetes * mejor.CantidadPorPaquete;

                        // lo que sobra del paquete no se bota, se queda en bodega
                        lm.Sobrante = lm.Comprado - lm.AComprar;
                        r.ValorSobrante += lm.Sobrante * mejor.Precio;

                        // el plazo de la cotizacion es la entrega mas larga
                        if (mejor.DiasEntrega > r.PlazoDias)
                            r.PlazoDias = mejor.DiasEntrega;
                    }
                }

                // resto lo que use y sumo el sobrante (otro producto de esta cotizacion lo puede usar)
                disponible[material.Id] -= lm.DeBodega;
                disponible[material.Id] += lm.Sobrante;

                // se cobra lo que se usa (con la merma), el sobrante no porque queda en bodega
                lm.Subtotal = lm.DeBodega * lm.CostoBodega + lm.AComprar * lm.PrecioProveedor;

                // cuanto dinero es la merma (al costo promedio de este material)
                if (lm.NecesitoTotal > 0)
                    lm.CostoMerma = Math.Round(lm.Subtotal / lm.NecesitoTotal * lm.Merma, 2);
                r.Desperdicio += lm.CostoMerma;

                linea.Costo += lm.Subtotal;
                linea.Materiales.Add(lm);
            }

            // precio de 1 unidad con el margen
            linea.PrecioUnitario = Math.Round(linea.Costo * (1 + r.MargenPct / 100) / detalle.Cantidad, 2);
            r.Costo += linea.Costo;
            r.Productos.Add(linea);
        }

        // que parte del costo es desperdicio
        if (r.Costo > 0)
            r.DesperdicioPct = Math.Round(r.Desperdicio / r.Costo * 100, 1);

        r.ValorMargen = Math.Round(r.Costo * r.MargenPct / 100, 2);
        r.Subtotal = Math.Round(r.Costo + r.ValorMargen, 2);
        r.ValorIva = Math.Round(r.Subtotal * r.IvaPct / 100, 2);
        r.Total = r.Subtotal + r.ValorIva;

        // comision: busco en que rango cae el subtotal (como en el minicore)
        var reglas = await _db.ReglasComision.OrderBy(x => x.MontoMinimo).ToListAsync();
        foreach (var regla in reglas)
        {
            if (r.Subtotal >= regla.MontoMinimo && (regla.MontoMaximo == null || r.Subtotal < regla.MontoMaximo))
                r.ComisionPct = regla.Porcentaje;
        }
        r.Comision = Math.Round(r.Subtotal * r.ComisionPct / 100, 2);

        return r;
    }

    // la cotizacion con todo lo que necesita el core (cliente, vendedor, productos, recetas, materiales y precios)
    private Task<Cotizacion?> CargarCotizacion(int id)
    {
        return _db.Cotizaciones
            .Include(c => c.Cliente)
            .Include(c => c.Vendedor)
            .Include(c => c.Detalles).ThenInclude(d => d.Producto).ThenInclude(p => p!.Receta).ThenInclude(r => r.Material).ThenInclude(m => m!.Precios).ThenInclude(p => p.Proveedor)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    private async Task CargarCombos()
    {
        ViewBag.Clientes = new SelectList(await _db.Clientes.OrderBy(c => c.RazonSocial).ToListAsync(), "Id", "RazonSocial");
        ViewBag.Vendedores = new SelectList(await _db.Vendedores.OrderBy(v => v.Nombre).ToListAsync(), "Id", "Nombre");
    }
}
