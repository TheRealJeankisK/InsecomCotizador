namespace InsecomCotizador.Models;

// formatos que se validan en los formularios (los usan los models con [RegularExpression])
// es const para poder ponerlos dentro de los atributos
public static class Formatos
{
    // minimo 3 caracteres y al menos una letra (no acepta "x" ni "12345")
    public const string Nombre = @"^(?=.*[A-Za-zÁÉÍÓÚÜÑáéíóúüñ]).{3,}$";

    // nombre de persona: solo letras, espacios, punto o guion
    public const string Persona = @"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ .'-]{3,}$";

    // telefono: numeros y espacios, puede empezar con +, de 7 a 15
    public const string Telefono = @"^[0-9+][0-9 ]{6,14}$";

    // correo con dominio real: algo@empresa.com
    public const string Correo = @"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$";

    // contacto del proveedor: telefono o correo
    public const string TelefonoOCorreo = @"^([0-9+][0-9 ]{6,14}|[^@\s]+@[^@\s]+\.[A-Za-z]{2,})$";
}

// listas cerradas: el form muestra estas opciones y el back revisa que venga una de ellas
public static class Listas
{
    public static readonly string[] Sectores =
        { "Petróleo", "Minería", "Energía y subestaciones", "Telecomunicaciones", "Infraestructura", "Manufactura", "Otro" };

    public static readonly string[] TiposProducto =
        { "Tablero NEMA 3R", "Tablero NEMA 12", "Gabinete NEMA 3R", "Centro de control de motores (MCC)",
          "Panel de control / PLC", "Tablero de distribución", "Junction box", "Otro" };

    public static readonly string[] Unidades = { "u", "m", "m2", "kg", "l", "par", "rollo" };

    // unidades que no se pueden partir (no existe medio breaker en bodega)
    public static readonly string[] UnidadesEnteras = { "u", "par", "rollo" };
}
