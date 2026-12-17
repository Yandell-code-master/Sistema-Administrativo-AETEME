/* ============================================================
   AETEME — Subsistema de Noticias (RF-SN-01.01)
   Tipos y reglas de negocio puras para las pantallas admin.
   Los datos vienen de la API (noticiasAdmin.ts); aquí no hay mocks.
   ============================================================ */

import type { NoticiaDetalleApi, NoticiaListadoApi } from './noticiasAdmin';
import { urlImagenNoticia } from './noticiasAdmin';

/* ---- Catálogos ---- */

export const ESTADOS_NOTICIA = ['borrador', 'programada', 'publicada', 'archivada'] as const;
export type EstadoNoticia = (typeof ESTADOS_NOTICIA)[number];

export const ESTADOS_VISIBLES = [...ESTADOS_NOTICIA, 'desactivada'] as const;
export type EstadoVisible = (typeof ESTADOS_VISIBLES)[number];

export const ETIQUETA_ESTADO: Record<EstadoNoticia, string> = {
  borrador: 'Borrador',
  programada: 'Programada',
  publicada: 'Publicada',
  archivada: 'Archivada',
};

export const ETIQUETA_ESTADO_VISIBLE: Record<EstadoVisible, string> = {
  ...ETIQUETA_ESTADO,
  desactivada: 'Desactivada',
};

function perteneceA<T extends string>(lista: readonly T[], valor: string): valor is T {
  return (lista as readonly string[]).includes(valor);
}

export const esEstadoNoticia = (valor: string): valor is EstadoNoticia =>
  perteneceA(ESTADOS_NOTICIA, valor);

export const esEstadoVisible = (valor: string): valor is EstadoVisible =>
  perteneceA(ESTADOS_VISIBLES, valor);

/** Convierte el estado de la API al tipo de la interfaz; si no lo reconoce usa "borrador". */
export function normalizarEstado(valor: string): EstadoNoticia {
  const v = valor.trim().toLowerCase();
  return esEstadoNoticia(v) ? v : 'borrador';
}

/** Estado que se muestra: una noticia inactiva siempre aparece como desactivada. */
export function estadoVisibleDe(activo: boolean, estado: string): EstadoVisible {
  if (!activo) return 'desactivada';
  return normalizarEstado(estado);
}

/** Nombre del estado tal como lo espera la API. */
export function estadoApiDe(estado: EstadoNoticia): string {
  return ETIQUETA_ESTADO[estado];
}

/** Valor del filtro de estado para la API; cadena vacía significa "todos". */
export function estadoFiltroApi(estado: EstadoVisible | ''): string {
  if (!estado) return '';
  if (estado === 'desactivada') return 'Desactivada';
  return ETIQUETA_ESTADO[estado];
}

/* ---- Límites ---- */

export const TITULO_MIN = 5;
export const TITULO_MAX = 200;
export const CUERPO_MIN = 20;
export const IMAGEN_MAX_BYTES = 2 * 1024 * 1024;
export const IMAGEN_TIPOS = ['image/png', 'image/jpeg'];

/* ---- Tipos UI ---- */

export interface NoticiaListado {
  id: number;
  titulo: string;
  extracto: string;
  categoria: string;
  estado: EstadoNoticia;
  fechaPublicacion: string | null;
  imagenUrl: string | null;
  activo: boolean;
  fechaCreacion: string;
  fechaModificacion: string | null;
}

export interface NoticiaDetalle {
  id: number;
  titulo: string;
  cuerpo: string;
  categoria: string;
  estado: EstadoNoticia;
  fechaPublicacion: string | null;
  imagenUrl: string | null;
  activo: boolean;
  fechaCreacion: string;
  fechaModificacion: string | null;
}

/** Convierte un elemento del listado de la API al modelo de la interfaz. */
export function mapearListado(api: NoticiaListadoApi): NoticiaListado {
  return {
    id: api.idNoticia,
    titulo: api.titulo,
    extracto: api.extracto,
    categoria: api.categoria,
    estado: normalizarEstado(api.estado),
    fechaPublicacion: api.fechaPublicacion,
    imagenUrl: urlImagenNoticia(api.rutaImagenDestacada),
    activo: api.activo,
    fechaCreacion: api.fechaCreacion,
    fechaModificacion: api.fechaModificacion,
  };
}

/** Convierte el detalle de la API al modelo de la interfaz. */
export function mapearDetalle(api: NoticiaDetalleApi): NoticiaDetalle {
  return {
    id: api.idNoticia,
    titulo: api.titulo,
    cuerpo: api.cuerpo,
    categoria: api.categoria,
    estado: normalizarEstado(api.estado),
    fechaPublicacion: api.fechaPublicacion,
    imagenUrl: urlImagenNoticia(api.rutaImagenDestacada),
    activo: api.activo,
    fechaCreacion: api.fechaCreacion,
    fechaModificacion: api.fechaModificacion,
  };
}

/* ---- Formulario ---- */

export interface DatosNoticia {
  titulo: string;
  cuerpo: string;
  categoria: string;
  estado: EstadoNoticia;
  // Valor de <input type="datetime-local"> (hora local, sin zona).
  fechaProgramada: string;
  // URL para mostrar (puede ser ruta del servidor o data URL local).
  imagenUrl: string | null;
  // Ruta real en servidor (lo que se envía a la API). null si se quitó.
  rutaImagen: string | null;
}

export type ErroresNoticia = Partial<Record<keyof DatosNoticia, string>>;

export interface FiltrosNoticias {
  termino: string;
  categoria: string;
  estado: EstadoVisible | '';
  desde: string;
  hasta: string;
}

export const FILTROS_VACIOS: FiltrosNoticias = {
  termino: '',
  categoria: '',
  estado: '',
  desde: '',
  hasta: '',
};

export interface AvisoNoticias {
  message: string;
  icon: string;
}

/** Lee el aviso que otra pantalla dejó en el estado de la navegación. */
export function leerAviso(state: unknown): AvisoNoticias | null {
  if (typeof state !== 'object' || state === null || !('aviso' in state)) return null;
  const { aviso } = state as { aviso?: unknown };
  if (
    typeof aviso === 'object' &&
    aviso !== null &&
    'message' in aviso &&
    'icon' in aviso &&
    typeof (aviso as { message: unknown }).message === 'string' &&
    typeof (aviso as { icon: unknown }).icon === 'string'
  ) {
    const a = aviso as { message: string; icon: string };
    return { message: a.message, icon: a.icon };
  }
  return null;
}

/* ---- Texto y fechas ---- */

const FORMATO_FECHA = new Intl.DateTimeFormat('es-CR', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
});

const FORMATO_FECHA_HORA = new Intl.DateTimeFormat('es-CR', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: 'numeric',
  minute: '2-digit',
});

export const formatearFecha = (iso: string) => FORMATO_FECHA.format(new Date(iso));
export const formatearFechaHora = (iso: string) => FORMATO_FECHA_HORA.format(new Date(iso));

const dosDigitos = (n: number) => String(n).padStart(2, '0');

/** Fecha ISO al formato de <input type="datetime-local">, en hora local. */
export function aInputDatetime(iso: string): string {
  const fecha = new Date(iso);
  return `${fecha.getFullYear()}-${dosDigitos(fecha.getMonth() + 1)}-${dosDigitos(fecha.getDate())}T${dosDigitos(fecha.getHours())}:${dosDigitos(fecha.getMinutes())}`;
}

/** Valor de <input type="datetime-local"> a ISO en UTC, o null si no es válido. */
export function desdeInputDatetime(valor: string): string | null {
  const fecha = new Date(valor);
  return Number.isNaN(fecha.getTime()) ? null : fecha.toISOString();
}

/** Resume el cuerpo en una sola línea de hasta "maximo" caracteres. */
export function crearExtracto(cuerpo: string, maximo = 120): string {
  const plano = cuerpo.replace(/\s+/g, ' ').trim();
  return plano.length > maximo ? `${plano.slice(0, maximo).trimEnd()}…` : plano;
}

export const hayFiltrosActivos = (filtros: FiltrosNoticias) =>
  Object.values(filtros).some((valor) => valor !== '');

/* ---- Validación ---- */

/** Valida el formulario con las mismas reglas que NoticiaService en el backend. */
export function validarNoticia(datos: DatosNoticia, ahora: Date = new Date()): ErroresNoticia {
  const errores: ErroresNoticia = {};

  const titulo = datos.titulo.trim();
  if (!titulo) errores.titulo = 'El título es obligatorio.';
  else if (titulo.length < TITULO_MIN || titulo.length > TITULO_MAX)
    errores.titulo = `El título debe tener entre ${TITULO_MIN} y ${TITULO_MAX} caracteres.`;

  if (!datos.categoria.trim()) errores.categoria = 'Seleccione una categoría.';

  const cuerpo = datos.cuerpo.trim();
  if (!cuerpo) errores.cuerpo = 'El contenido de la noticia es obligatorio.';
  else if (cuerpo.length < CUERPO_MIN)
    errores.cuerpo = `El contenido debe tener al menos ${CUERPO_MIN} caracteres.`;

  if (datos.estado === 'programada') {
    const fecha = desdeInputDatetime(datos.fechaProgramada);
    if (!datos.fechaProgramada) errores.fechaProgramada = 'Indique la fecha y hora de publicación.';
    else if (fecha === null) errores.fechaProgramada = 'La fecha indicada no es válida.';
    else if (new Date(fecha).getTime() <= ahora.getTime())
      errores.fechaProgramada = 'La fecha de publicación debe ser futura.';
  }

  return errores;
}

/** Devuelve el motivo del rechazo de la imagen, o cadena vacía si sirve. */
export function validarImagen(archivo: File): string {
  if (!IMAGEN_TIPOS.includes(archivo.type)) return 'La imagen debe ser PNG o JPG.';
  if (archivo.size > IMAGEN_MAX_BYTES) return 'La imagen no puede superar los 2 MB.';
  return '';
}

/* ---- Form helpers ---- */

/** Estado inicial del formulario, vacío o a partir de una noticia existente. */
export function datosIniciales(noticia?: NoticiaDetalle): DatosNoticia {
  return {
    titulo: noticia?.titulo ?? '',
    cuerpo: noticia?.cuerpo ?? '',
    categoria: noticia?.categoria ?? '',
    estado: noticia?.estado ?? 'borrador',
    fechaProgramada:
      noticia?.estado === 'programada' && noticia.fechaPublicacion
        ? aInputDatetime(noticia.fechaPublicacion)
        : '',
    imagenUrl: noticia?.imagenUrl ?? null,
    rutaImagen: noticia ? (noticia.imagenUrl ? extraerRutaServidor(noticia.imagenUrl) : null) : null,
  };
}

// Extrae la ruta del servidor (/api/uploads/...) desde una URL resuelta.
function extraerRutaServidor(url: string): string | null {
  if (url.startsWith('/api/uploads/')) return url;
  try {
    const u = new URL(url);
    return u.pathname.startsWith('/api/uploads/') ? u.pathname : null;
  } catch {
    return null;
  }
}

/** Fecha de publicación según el estado elegido (igual que en el backend). */
export function resolverFechaPublicacion(
  datos: DatosNoticia,
  previa: NoticiaDetalle | undefined,
  ahora: Date,
): string | null {
  switch (datos.estado) {
    case 'borrador':
      return null;
    case 'programada':
      return desdeInputDatetime(datos.fechaProgramada);
    case 'publicada': {
      const anterior = previa?.fechaPublicacion ?? null;
      return anterior !== null && new Date(anterior).getTime() <= ahora.getTime()
        ? anterior
        : ahora.toISOString();
    }
    case 'archivada':
      return previa?.fechaPublicacion ?? null;
  }
}

/** Arma el cuerpo de POST/PUT; devuelve null si falta la categoría. */
export function construirRequest(
  datos: DatosNoticia,
  previa?: NoticiaDetalle,
  ahora: Date = new Date(),
): import('./noticiasAdmin').NoticiaGuardarRequest | null {
  if (!datos.categoria.trim()) return null;
  return {
    titulo: datos.titulo.trim(),
    cuerpo: datos.cuerpo.trim(),
    categoria: datos.categoria.trim(),
    estado: estadoApiDe(datos.estado),
    fechaPublicacion: resolverFechaPublicacion(datos, previa, ahora),
    rutaImagenDestacada: datos.rutaImagen,
  };
}

/** Texto de la fecha en la vista previa del formulario. */
export function etiquetaFechaVista(
  estado: EstadoNoticia,
  fechaProgramada: string,
  previa?: NoticiaDetalle,
): string {
  switch (estado) {
    case 'borrador':
      return 'Borrador — sin fecha';
    case 'programada': {
      const iso = desdeInputDatetime(fechaProgramada);
      return iso ? `Se publica el ${formatearFechaHora(iso)}` : 'Fecha de publicación por definir';
    }
    case 'publicada':
      return previa?.fechaPublicacion
        ? formatearFecha(previa.fechaPublicacion)
        : 'Se publica al guardar';
    case 'archivada':
      return 'Noticia archivada';
  }
}
