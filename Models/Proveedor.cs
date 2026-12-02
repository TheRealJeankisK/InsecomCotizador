using System.ComponentModel.DataAnnotations;

namespace InsecomCotizador.Models;

// empresas que venden los materiales
public class Proveedor
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150)]
    [RegularExpression(Formatos.Nombre, ErrorMessage = "Debe tener al menos 3 caracteres y alguna letra.")]
    public string Nombre { get; set; } = "";

    [StringLength(150)]
    [RegularExpression(Formatos.TelefonoOCorreo, ErrorMessage = "Pon un teléfono (02 299 1234) o un correo (ventas@empresa.com).")]
    public string? Contacto { get; set; }

    public List<PrecioProveedor> Precios { get; set; } = new();
}
