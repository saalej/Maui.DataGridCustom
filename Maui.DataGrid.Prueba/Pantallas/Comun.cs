using Maui.DataGrid;

namespace Prueba.Pantallas;

/// <summary>Lo que la barra de opciones necesita de cada pantalla.</summary>
public interface IPantalla
{
    DataGrid Tabla { get; }

    DataGridResponsiveMode ModoPropio { get; }

    void Cargar(int filas);
}

/// <summary>Muestra al pie qué se ejecutó y sobre qué fila.</summary>
public static class Registro
{
    public static Action<string>? Anotado { get; set; }

    public static void Anotar(string texto) => Anotado?.Invoke(texto);
}

/// <summary>Datos inventados, siempre los mismos entre ejecuciones.</summary>
public static class Datos
{
    public static readonly string[] Clientes =
    [
        "Ana Ruiz", "Luis Soto", "Jamón y Queso El Güero", "María Peña", "Ferretería Núñez",
        "Comercializadora del Norte S.A. de C.V.", "José Álvarez", "Público en general",
    ];

    public static readonly string[] Productos =
    [
        "Jamón de pierna", "Queso Oaxaca", "Refresco 600 ml", "Pan de caja", "Café de olla",
        "Salsa de la casa", "Azúcar 1 kg", "Tortillas de maíz",
    ];
}
