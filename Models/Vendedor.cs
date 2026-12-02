using System.ComponentModel.DataAnnotations;

namespace InsecomCotizador.Models;

// personas del area comercial que hacen las cotizaciones
public class Vendedor
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    [RegularExpression(Formatos.Persona, ErrorMessage = "Solo letras y espacios (mínimo 3). Ej.: María Torres")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [StringLength(150)]
    [RegularExpression(Formatos.Correo, ErrorMessage = "El correo debe ser como nombre@empresa.com")]
    public string Correo { get; set; } = "";

    public List<Cotizacion> Cotizaciones { get; set; } = new();
}
