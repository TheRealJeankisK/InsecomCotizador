using System.ComponentModel.DataAnnotations;

namespace InsecomCotizador.Models;

// empresa que pide la cotizacion
public class Cliente
{
    public int Id { get; set; }

    [Required(ErrorMessage = "La razón social es obligatoria.")]
    [StringLength(150)]
    [Display(Name = "Razón social")]
    [RegularExpression(Formatos.Nombre, ErrorMessage = "Debe tener al menos 3 caracteres y alguna letra.")]
    public string RazonSocial { get; set; } = "";

    // ruc de ecuador (13 digitos)
    [Required(ErrorMessage = "El RUC es obligatorio.")]
    [RegularExpression(@"^\d{13}$", ErrorMessage = "El RUC debe tener 13 dígitos.")]
    public string RUC { get; set; } = "";

    [Required(ErrorMessage = "El sector es obligatorio.")]
    [StringLength(50)]
    public string Sector { get; set; } = "";

    [StringLength(100)]
    [RegularExpression(Formatos.Persona, ErrorMessage = "Solo letras y espacios (mínimo 3). Ej.: Ing. Carlos Vega")]
    public string? Contacto { get; set; }

    [StringLength(20)]
    [Display(Name = "Teléfono")]
    [RegularExpression(Formatos.Telefono, ErrorMessage = "Solo números y espacios, de 7 a 15. Ej.: 02 299 1234 o 0991234567")]
    public string? Telefono { get; set; }

    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [StringLength(150)]
    [RegularExpression(Formatos.Correo, ErrorMessage = "El correo debe ser como nombre@empresa.com")]
    public string? Correo { get; set; }

    public List<Cotizacion> Cotizaciones { get; set; } = new();
}
