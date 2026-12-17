# Subsistema de Noticias

## Diagrama de navegación

```mermaid
flowchart TD
    Portada["Portada (/)<br/>últimas 3 noticias"]
    Login["Inicio de sesión (/login)"]
    Panel["Panel (/dashboard)"]
    Listado["Listado de noticias (/noticias)"]
    Nueva["Nueva noticia (/noticias/nueva)"]
    Editar["Editar noticia (/noticias/:id/editar)"]
    Confirmar{{"Diálogo: desactivar"}}
    PDF[/"Descarga del PDF"/]

    Portada -.-> Login
    Login --> Panel
    Panel -->|menú lateral| Listado
    Listado -->|crear| Nueva
    Listado -->|editar| Editar
    Listado -->|desactivar| Confirmar
    Listado -->|PDF| PDF
    Confirmar -->|confirmar o cerrar| Listado
    Nueva -->|guardar o volver| Listado
    Editar -->|guardar o volver| Listado
```

Las pantallas de administración exigen sesión iniciada.

## Descripción de pantallas

### Listado de noticias (`/noticias`)

- **Para qué sirve:** consultar y administrar todas las noticias.
- **Muestra:** tarjetas con totales por estado, aviso del flujo de publicación y una tabla con
  noticia, categoría, estado, fecha de publicación y acciones, de 10 en 10.
- **Filtros:** búsqueda por título o contenido, categoría, estado (incluye «Desactivada») y rango de
  fechas de publicación. Hay un botón para limpiarlos.
- **Acciones:** crear, editar, descargar en PDF y desactivar (pide confirmación). Una noticia
  desactivada no se puede editar ni desactivar de nuevo.

### Formulario de noticia (`/noticias/nueva` y `/noticias/:id/editar`)

- **Para qué sirve:** redactar, programar y publicar.

| Campo | Regla |
|---|---|
| Título | Obligatorio, de 5 a 200 caracteres |
| Contenido | Obligatorio, mínimo 20 caracteres |
| Categoría | Obligatoria |
| Estado | Borrador, Programada, Publicada o Archivada (una noticia nueva no puede nacer archivada) |
| Fecha y hora de publicación | Solo para Programada; debe ser futura |
| Imagen destacada | Opcional, PNG o JPG de hasta 2 MB |

- **Vista previa:** muestra cómo se verá la noticia en el portal.
- **Al guardar:** regresa al listado con un aviso de confirmación.
- **Casos especiales:** avisa si la noticia no existe, si está desactivada o si no se pudo cargar.

### Portada (`/`), sección «Últimas noticias»

Muestra las 3 noticias públicas más recientes, con estados de carga y de error (con reintento).

## Estados y visibilidad

| Estado | Fecha de publicación | Visible en el portal |
|---|---|---|
| Borrador | Sin fecha | No |
| Programada | La elegida, futura | No, hasta que se publica sola |
| Publicada | La anterior si ya pasó, o el momento de publicar | Sí |
| Archivada | La que tuviera | No |

Un servicio en segundo plano revisa cada minuto las noticias programadas y publica las vencidas.
Desactivar es una eliminación lógica: el registro se conserva y deja de ser público.

## Pendiente en la interfaz

La API ya ofrece el detalle y el PDF públicos (`/api/publico/noticias/{id}`), pero el portal todavía
no tiene una pantalla para leer una noticia completa.
