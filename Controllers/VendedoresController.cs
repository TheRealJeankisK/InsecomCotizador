using InsecomCotizador.Data;
using InsecomCotizador.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InsecomCotizador.Controllers;

// crud de vendedores
public class VendedoresController : Controller
{
    private readonly AppDbContext _db;

    public VendedoresController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        // traigo sus cotizaciones para sumar la comision de las aprobadas
        return View(await _db.Vendedores.Include(v => v.Cotizaciones).OrderBy(v => v.Nombre).ToListAsync());
    }

    public IActionResult Crear() => View("Formulario", new Vendedor());

    public async Task<IActionResult> Editar(int id)
    {
        var vendedor = await _db.Vendedores.FindAsync(id);
        if (vendedor == null) return NotFound();
        return View("Formulario", vendedor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(Vendedor vendedor)
    {
        // correo repetido
        vendedor.Correo = vendedor.Correo?.Trim() ?? "";
        var correo = vendedor.Correo.ToLower();
        if (await _db.Vendedores.AnyAsync(v => v.Correo.ToLower() == correo && v.Id != vendedor.Id))
            ModelState.AddModelError(nameof(vendedor.Correo), "Ya existe un vendedor con ese correo.");

        if (!ModelState.IsValid)
            return View("Formulario", vendedor);

        if (vendedor.Id == 0)
            _db.Vendedores.Add(vendedor);
        else
            _db.Vendedores.Update(vendedor);

        await _db.SaveChangesAsync();
        TempData["Mensaje"] = "Vendedor guardado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var vendedor = await _db.Vendedores.FindAsync(id);
        if (vendedor == null) return NotFound();

        try
        {
            _db.Vendedores.Remove(vendedor);
            await _db.SaveChangesAsync();
            TempData["Mensaje"] = "Vendedor eliminado.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "No se puede eliminar: el vendedor tiene cotizaciones.";
        }
        return RedirectToAction(nameof(Index));
    }
}
