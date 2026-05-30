# Instalador escritorio

Este proyecto de escritorio se empaqueta con `Inno Setup`, no como `.exe` suelto.

## Flujo

1. Publica la app WPF en `artifacts/desktop/publish`
2. Genera el instalador en `artifacts/desktop/installer`

## Requisitos

- `Inno Setup 6`
- `dotnet SDK`

## Comando

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\desktop\Build-DesktopInstaller.ps1 -Version 1.0.0
```

## Salida

- Publish: `artifacts/desktop/publish`
- Instalador: `artifacts/desktop/installer`
