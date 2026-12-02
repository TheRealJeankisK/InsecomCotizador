using InsecomCotizador.Data;
using InsecomCotizador.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InsecomCotizador.Controllers;

// reportes y comparativas de todo el sistema (todo con foreach e if, como el core)
public class ReportesController : Controller
{
    private readonly AppDbContext _db;

    public ReportesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var rep = new Reportes();

        // todas las cotizaciones con lo que necesito para los reportes
        var cotizaciones = await _db.Cotizaciones
            .Include(c => c.Cliente)
            .Include(c => c.Detalles).ThenInclude(d => d.Producto).ThenInclude(p => p!.Receta).ThenInclude(r => r.Material)
            .ToListAsync();

        // ===== 1. resumen general =====
        decimal costoAprobadas = 0;
        foreach (var c in cotizaciones)
        {
            if (c.Estado == EstadoCotizacion.Aprobada)
            {
                rep.Aprobadas++;
                rep.TotalVendido += c.Subtotal;
                rep.TotalDesperdicio += c.Desperdicio;
                costoAprobadas += c.Costo;

                if (c.Opcion == Opciones.Rapida)
                    rep.AprobadasRapidas++;
                else
                    rep.AprobadasBaratas++;
            }
            else if (c.Estado == EstadoCotizacion.Rechazada)
            {
                rep.Rechazadas++;
            }
            else if (c.Estado == EstadoCotizacion.Borrador)
            {
                rep.Borradores++;
            }
        }

        // tasa de aprobacion: de las que ya se decidieron, cuantas se aprobaron
        if (rep.Aprobadas + rep.Rechazadas > 0)
            rep.TasaAprobacion = Math.Round(rep.Aprobadas * 100m / (rep.Aprobadas + rep.Rechazadas), 1);
        if (costoAprobadas > 0)
            rep.DesperdicioPct = Math.Round(rep.TotalDesperdicio / costoAprobadas * 100, 1);

        // ===== 2. ranking de vendedores =====
        var vendedores = await _db.Vendedores.OrderBy(v => v.Nombre).ToListAsync();
        foreach (var v in vendedores)
        {
            var fila = new FilaVendedor { Nombre = v.Nombre };

            foreach (var c in cotizaciones)
            {
                if (c.VendedorId != v.Id)
                    continue;  // no es de este vendedor

                if (c.Estado == EstadoCotizacion.Aprobada)
                {
                    fila.Aprobadas++;
                    fila.Vendido += c.Subtotal;
                    fila.Comision += c.Comision;
                }
                else if (c.Estado == EstadoCotizacion.Rechazada)
                {
                    fila.Rechazadas++;
                }
                else
                {
                    fila.Borradores++;
                }
            }

            if (fila.Aprobadas + fila.Rechazadas > 0)
                fila.TasaExito = Math.Round(fila.Aprobadas * 100m / (fila.Aprobadas + fila.Rechazadas), 1);

            rep.Vendedores.Add(fila);
        }
        rep.Vendedores = rep.Vendedores.OrderByDescending(f => f.Vendido).ToList();

        // ===== 3. merma por material y 4. productos vendidos =====
        // solo cuento lo aprobado; la merma se estima con la receta y el % de merma de cada material
        var mermas = new Dictionary<int, FilaMerma>();
        var productos = new Dictionary<int, FilaProducto>();

        foreach (var c in cotizaciones)
        {
            if (c.Estado != EstadoCotizacion.Aprobada)
                continue;

            foreach (var d in c.Detalles)
            {
                var producto = d.Producto!;

                // la primera vez que aparece el producto calculo cuanto se pierde al fabricar 1
                if (!productos.ContainsKey(producto.Id))
                {
                    var nuevo = new FilaProducto { Nombre = producto.Nombre };
                    foreach (var item in producto.Receta)
                    {
                        var material = item.Material!;
                        nuevo.MermaPorUnidad += item.CantidadPorUnidad * material.MermaPct / 100 * material.CostoUnitario;
                    }
                    nuevo.MermaPorUnidad = Math.Round(nuevo.MermaPorUnidad, 2);
                    productos[producto.Id] = nuevo;
                }
                productos[producto.Id].Unidades += d.Cantidad;
                productos[producto.Id].Ingresos += d.PrecioUnitario * d.Cantidad;

                // por cada material de la receta sumo lo que se perdio al cortar
                foreach (var item in producto.Receta)
                {
                    var material = item.Material!;
                    if (material.MermaPct == 0)
                        continue;  // este material no se corta

                    decimal cantidad = item.CantidadPorUnidad * d.Cantidad * material.MermaPct / 100;

                    if (!mermas.ContainsKey(material.Id))
                        mermas[material.Id] = new FilaMerma { Material = material.Nombre, Unidad = material.Unidad, MermaPct = material.MermaPct };

                    mermas[material.Id].Cantidad += cantidad;
                    mermas[material.Id].Valor += cantidad * material.CostoUnitario;
                }
            }
        }
        rep.Mermas = mermas.Values.OrderByDescending(m => m.Valor).ToList();
        rep.Productos = productos.Values.OrderByDescending(p => p.Ingresos).ToList();

        // ===== 5. comparativa de proveedores =====
        var proveedores = await _db.Proveedores.OrderBy(p => p.Nombre).ToListAsync();
        var materiales = await _db.Materiales.Include(m => m.Precios).ToListAsync();

        foreach (var prov in proveedores)
        {
            var fila = new FilaProveedor { Nombre = prov.Nombre };
            int sumaDias = 0;
            decimal sumaSobrecosto = 0;

            foreach (var material in materiales)
            {
                // en este material busco el mas barato, el mas rapido y el precio de este proveedor
                PrecioProveedor? barato = null;
                PrecioProveedor? rapido = null;
                PrecioProveedor? suyo = null;
                foreach (var precio in material.Precios)
                {
                    if (barato == null || precio.Precio < barato.Precio)
                        barato = precio;
                    if (rapido == null || precio.DiasEntrega < rapido.DiasEntrega)
                        rapido = precio;
                    if (precio.ProveedorId == prov.Id)
                        suyo = precio;
                }

                if (suyo == null)
                    continue;  // este proveedor no vende este material

                fila.Materiales++;
                sumaDias += suyo.DiasEntrega;

                // cuanto mas caro (o barato) es que lo que tengo en bodega
                if (material.CostoUnitario > 0)
                    sumaSobrecosto += (suyo.Precio - material.CostoUnitario) / material.CostoUnitario * 100;

                if (suyo == barato)
                    fila.VecesMasBarato++;
                if (suyo == rapido)
                    fila.VecesMasRapido++;
            }

            if (fila.Materiales > 0)
            {
                fila.DiasPromedio = Math.Round((decimal)sumaDias / fila.Materiales, 1);
                fila.SobrecostoPromedio = Math.Round(sumaSobrecosto / fila.Materiales, 1);
            }
            rep.Proveedores.Add(fila);
        }
        rep.Proveedores = rep.Proveedores.OrderByDescending(p => p.VecesMasBarato).ToList();

        // ===== 6. ventas por sector del cliente =====
        var sectores = new Dictionary<string, FilaSector>();
        foreach (var c in cotizaciones)
        {
            if (c.Estado != EstadoCotizacion.Aprobada)
                continue;

            var sector = c.Cliente!.Sector;
            if (!sectores.ContainsKey(sector))
                sectores[sector] = new FilaSector { Sector = sector };

            sectores[sector].Aprobadas++;
            sectores[sector].Vendido += c.Subtotal;
        }
        rep.Sectores = sectores.Values.OrderByDescending(s => s.Vendido).ToList();

        return View(rep);
    }
}
