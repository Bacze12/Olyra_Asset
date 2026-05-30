# ITInventorySystem Tablet MAUI

La solución ahora incluye una app `MAUI` para tablet en:

- `C:\Users\Bruno-ewc\source\repos\ITInventorySystem\ITInventorySystem.Tablet`

## Objetivo

Dar paridad funcional operativa con la app desktop:

- selector de empresa
- vista corporativa
- panel por empresa
- inventario de activos
- ficha de activo
- centro operacional
- presupuestos y compras

## Cómo está montada

La app tablet reutiliza el core existente mediante archivos compartidos compilados desde el proyecto desktop:

- `Models`
- `Data`
- `Repositories`
- `Services` no dependientes de WPF
- `ViewModels`
- `Helpers` reutilizables

En `MAUI` se reemplazaron los servicios ligados a escritorio por implementaciones móviles:

- `MobileDialogService`
- `MobileBudgetService`
- `MobileLabelPrintService`

## Navegación

La navegación tablet usa:

- `MainViewModel` compartido
- `NavigationService` compartido
- `MainPage` MAUI como host visual

`MainPage` detecta el `CurrentView` y crea la vista MAUI correspondiente.

## Targets validados

Compilan correctamente:

```powershell
dotnet build C:\Users\Bruno-ewc\source\repos\ITInventorySystem\ITInventorySystem.Tablet\ITInventorySystem.Tablet.csproj -f net10.0-windows10.0.19041.0 -v minimal
dotnet build C:\Users\Bruno-ewc\source\repos\ITInventorySystem\ITInventorySystem.Tablet\ITInventorySystem.Tablet.csproj -f net10.0-android -v minimal
```

## Siguiente evolución recomendada

1. Ajustar layouts responsive para retrato horizontal y tablets chicas.
2. Reemplazar listas simples por grids táctiles más ricos en activos y presupuestos.
3. Agregar captura de foto/cámara para evidencias y documentos.
4. Integrar escaneo de QR o código de barras para inventario en terreno.
5. Añadir sincronización futura si alguna vez se habilita backend o nube.
