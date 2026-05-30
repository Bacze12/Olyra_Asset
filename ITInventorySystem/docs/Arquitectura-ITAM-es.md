# Arquitectura funcional ITAM / Inventario TI

## Objetivo
Evolucionar la aplicación actual hacia una plataforma `offline-first` para control de activos TI, licencias, mantenciones, documentos, costos operativos y presupuestos internos.

## Módulos funcionales
- `Panel general`: KPIs operativos y financieros, vencimientos, costos y alertas.
- `Activos`: alta, edición, baja, búsqueda, filtros, asignación, historial, documentos e impresión de etiquetas.
- `Licencias`: control por producto, proveedor, cantidad, ciclo de cobro, vencimiento, consumo y costo anual proyectado.
- `Mantenciones`: calendario, ingreso a servicio, costo, proveedor técnico, evidencia y próxima mantención.
- `Compras y presupuestos`: solicitudes, aprobaciones, cotizaciones, proyección de gasto y documento imprimible profesional.
- `Documentos`: actas de entrega, facturas, garantías, anexos técnicos y respaldos asociados.
- `Configuración`: catálogos, reglas de numeración, centros de costo, sedes, áreas y parámetros.

## Entidades principales
- `Company`: empresa o cliente.
- `Asset`: activo físico o lógico inventariable.
- `AssetCategoryRule`: regla de autonumeración por categoría.
- `AssetAssignment`: historial de entrega y reasignación.
- `AssetDocument`: documento asociado a activo o mantención.
- `MaintenanceRecord`: historial técnico.
- `SoftwareLicense`: licencia con ciclo de cobro y costo proyectado.
- `BudgetRequest`: solicitud de compra o ampliación presupuestaria.
- `BudgetRequestItem`: detalle de licencias, activos, servicios o consumibles.
- `Vendor`: proveedor.
- `Location`: sede, edificio, piso o zona.
- `CostCenter`: centro de costo y presupuesto anual.

## Pantallas recomendadas
- `Panel general`
  - KPIs
  - alertas de garantía, licencias y mantenciones
  - gráficos por categoría, área, sede y costo
  - resumen financiero mensual y anual
- `Inventario`
  - grilla principal con filtros avanzados
  - ficha por pestañas: `General`, `Asignación`, `Finanzas`, `Documentos`, `Mantenciones`, `Historial`
- `Licencias`
  - grilla con uso, disponibilidad y vencimiento
  - resumen por proveedor y centro de costo
- `Presupuestos`
  - listado de solicitudes
  - editor con ítems
  - vista imprimible / exportable PDF
- `Reportes`
  - activos por empresa
  - licencias por vencer
  - gastos por área
  - activos sin asignación
  - mantenciones por período

## Lógica de negocio clave
- El código interno debe generarse por `empresa + categoría + correlativo`.
- Toda asignación debe dejar trazabilidad con fecha, responsable, área y ubicación.
- Toda licencia debe registrar:
  - frecuencia de pago
  - costo por ciclo
  - costo anual proyectado
  - cantidad comprada, usada y disponible
- Todo documento debe quedar asociado a una entidad de negocio y a una empresa.
- Todo gasto recurrente debe agregarse al resumen financiero anual.

## Reportes y documentos prioritarios
- `Acta de entrega`
- `Solicitud de compra`
- `Presupuesto TI`
- `Reporte de licencias`
- `Informe de mantención`
- `Inventario valorizado`

## Roadmap sugerido
1. `Fase 1`
   - español completo
   - mejora UI/UX
   - catálogos administrables
   - licencias con ciclo mensual/anual
2. `Fase 2`
   - presupuestos
   - proveedores
   - centros de costo
   - documento imprimible profesional
3. `Fase 3`
   - reportes PDF/Excel
   - dashboard financiero
   - alertas automáticas
4. `Fase 4`
   - auditoría avanzada
   - consumibles y stock
   - seguimiento de compras

## Prioridad inmediata
- consolidar idioma español
- cerrar módulo de licencias
- agregar presupuesto y compras
- emitir reportes ejecutivos imprimibles
