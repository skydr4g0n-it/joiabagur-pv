# Guía: gestión de caja en el punto de venta

## ¿Cuándo aplica?

Un administrador activa **Gestión de caja** en el punto de venta. Mientras esté activa, hay que **abrir la caja** al empezar y **cerrarla** al terminar, contando el efectivo real.

## Abrir la caja

1. Menú **Caja** → elige el punto de venta.
2. Pulsa **Abrir caja** e introduce el efectivo que hay en el cajón.
3. Si el importe no coincide con el último cierre, el sistema avisará: corrige el número o confirma la diferencia con un **comentario obligatorio**.

## Durante la jornada

- El **efectivo actual** en pantalla es el esperado según ventas en efectivo, tarjetas regalo pagadas en efectivo, cambios con `CashDue` y los ajustes de la sesión.
- Puedes registrar **entradas** (importe positivo) o **salidas** (importe negativo) con un motivo.

## Cerrar la caja

1. Pulsa **Cerrar caja** e introduce lo contado.
2. Si no coincide con lo esperado, confirma con comentario (queda registrada una discrepancia informativa; no cambia el importe de cierre que has introducido).

## Si la caja está cerrada

Nadie puede registrar ventas, emisiones, cambios ni devoluciones clásicas en ese POS hasta abrir la caja. Los **operadores** verán un aviso con enlace a **Caja**; los **administradores** no ven el banner global, pero el botón de envío sigue bloqueado hasta que abran en **Caja**.

## Discrepancias

En el **historial** de Caja, las filas con discrepancia se resaltan y muestran el comentario del usuario.

## Devoluciones clásicas y efectivo

- Un **reembolso en efectivo** en una devolución clásica **resta** del efectivo esperado de la sesión abierta (importe total del reembolso o, en un cambio más barato, solo la diferencia reembolsada en efectivo).
- Un **cambio clásico** en el que el cliente paga la diferencia en efectivo **suma** solo ese importe al efectivo esperado; **no** se resta el efectivo de la venta original devuelta.
- Un **cambio más barato** sin compensación o compensado con **tarjeta regalo** **no** modifica el efectivo esperado.
- Las liquidaciones con **tarjeta regalo nueva** (devolución completa) o reembolso por **método distinto de efectivo** no cambian el efectivo esperado.
- Si el reembolso en efectivo supera el efectivo esperado, el sistema rechaza la operación con el mensaje: *No hay suficiente efectivo en caja para realizar el reembolso.*