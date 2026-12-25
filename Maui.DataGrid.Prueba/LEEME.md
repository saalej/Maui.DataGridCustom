# Prueba de la DLL

App de Windows que usa `Libs\Maui.DataGrid.dll` como archivo suelto, igual que las apps. Los datos son inventados.

```powershell
.\actualizar-dll.ps1                 # compila la librería y copia la DLL
dotnet run --project Maui.DataGrid.Prueba.csproj
```

El pie de la ventana dice qué acción se ejecutó y sobre qué fila.

## Qué revisar

**Barra de arriba.** Cambie Adaptación, Ancho, Filas (incluida 0), Tema y Cargando en cada pantalla.

**Notas de venta**
- [ ] Con la ventana angosta aparecen la barra horizontal, FOLIO y ACCIONES fijas.
- [ ] Mayús + rueda desplaza a los lados; la barra vertical sigue a la vista.
- [ ] Al arrastrar la barra horizontal, las columnas fijas no tiemblan.
- [ ] Cancelar una nota deshabilita su botón y la saca de los totales.
- [ ] Un botón de la fila no dispara también "Tocó la fila".
- [ ] Embudos: filtrar por texto, número, fecha, sí/no y lista (TIPO); quitar las etiquetas.
- [ ] Ancho 500: quedan FOLIO, TOTAL y el botón de detalle.

**Inventario**
- [ ] Escribir un código completo y Enter: dice qué producto agregaría.
- [ ] Marcar filas, cambiar de página y buscar: las marcas se conservan.
- [ ] Casilla ACTIVO: por fila y todas desde el encabezado.
- [ ] Cajas de filtro por columna.

**Clientes**
- [ ] Buscar con Enter o el botón: muestra "Cargando…" y luego el resultado.
- [ ] Botón de copiar en TELÉFONO y CORREO, y pegar en otro programa.
- [ ] "Ver más" en las direcciones largas.
- [ ] El botón de cobrar solo aparece si el cliente debe.

**Órdenes**
- [ ] Las filas crecen con el texto, hasta 3 líneas, y "Ver más" muestra el resto.
- [ ] El espacio interno de las celdas se ve cómodo.
