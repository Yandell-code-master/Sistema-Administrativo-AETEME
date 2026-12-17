import { apiFetch, leerMensajeError } from './api';

export interface NoticiaListadoApi {
  idNoticia: number;
  titulo: string;
  extracto: string;
  categoria: string;
  estado: string;
  fechaPublicacion: string | null;
  rutaImagenDestacada: string | null;
  activo: boolean;
  fechaCreacion: string;
  fechaModificacion: string | null;
}

export interface NoticiaDetalleApi {
  idNoticia: number;
  titulo: string;
  cuerpo: string;
  categoria: string;
  estado: string;
  fechaPublicacion: string | null;
  rutaImagenDestacada: string | null;
  activo: boolean;
  fechaCreacion: string;
  fechaModificacion: string | null;
}

export interface NoticiaResumenApi {
  borradores: number;
  programadas: number;
  publicadas: number;
  archivadas: number;
  desactivadas: number;
}

export interface PaginaResponse<T> {
  items: T[];
  total: number;
  pagina: number;
  porPagina: number;
  totalPaginas: number;
}

export interface NoticiaGuardarRequest {
  titulo: string;
  cuerpo: string;
  categoria: string;
  estado: string;
  fechaPublicacion?: string | null;
  rutaImagenDestacada?: string | null;
}

export interface FiltrosNoticiasApi {
  termino: string;
  categoria: string;
  estado: string;
  desde: string;
  hasta: string;
  pagina: number;
  porPagina: number;
}

/** Error de la API con su código HTTP y los errores por campo. */
export class ApiError extends Error {
  status: number;
  errores?: Record<string, string[]>;

  constructor(message: string, status: number, errores?: Record<string, string[]>) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.errores = errores;
  }
}

async function leerError(response: Response, fallback: string): Promise<never> {
  let mensaje = fallback;
  let errores: Record<string, string[]> | undefined;
  try {
    const data = (await response.json()) as {
      mensaje?: unknown;
      title?: unknown;
      errors?: unknown;
    };
    if (typeof data.mensaje === 'string' && data.mensaje.trim()) {
      mensaje = data.mensaje;
    } else if (typeof data.title === 'string' && data.title.trim()) {
      mensaje = data.title;
    }
    if (data.errors && typeof data.errors === 'object') {
      errores = data.errors as Record<string, string[]>;
    }
  } catch {
    const texto = await response.text().catch(() => '');
    if (texto.trim()) mensaje = texto;
  }
  throw new ApiError(mensaje, response.status, errores);
}

function queryDeFiltros(filtros: FiltrosNoticiasApi): string {
  const params = new URLSearchParams();
  if (filtros.termino.trim()) params.set('termino', filtros.termino.trim());
  if (filtros.categoria) params.set('categoria', filtros.categoria);
  if (filtros.estado) params.set('estado', filtros.estado);
  if (filtros.desde) params.set('desde', filtros.desde);
  if (filtros.hasta) params.set('hasta', filtros.hasta);
  params.set('pagina', String(filtros.pagina));
  params.set('porPagina', String(filtros.porPagina));
  return params.toString();
}

/** GET /api/noticias con filtros y paginación. */
export async function listarNoticias(
  filtros: FiltrosNoticiasApi,
): Promise<PaginaResponse<NoticiaListadoApi>> {
  const response = await apiFetch(`/api/noticias?${queryDeFiltros(filtros)}`);
  if (!response.ok) return leerError(response, 'No se pudo cargar el listado de noticias.');
  return (await response.json()) as PaginaResponse<NoticiaListadoApi>;
}

/** GET /api/noticias/resumen. */
export async function obtenerResumenNoticias(): Promise<NoticiaResumenApi> {
  const response = await apiFetch('/api/noticias/resumen');
  if (!response.ok) return leerError(response, 'No se pudo cargar el resumen de noticias.');
  return (await response.json()) as NoticiaResumenApi;
}

/** GET /api/noticias/categorias. */
export async function listarCategorias(): Promise<string[]> {
  const response = await apiFetch('/api/noticias/categorias');
  if (!response.ok) return leerError(response, 'No se pudieron cargar las categorías.');
  return (await response.json()) as string[];
}

/** GET /api/noticias/{id}. */
export async function obtenerNoticia(id: number): Promise<NoticiaDetalleApi> {
  const response = await apiFetch(`/api/noticias/${id}`);
  if (!response.ok) return leerError(response, 'No se pudo cargar la noticia.');
  return (await response.json()) as NoticiaDetalleApi;
}

/** POST /api/noticias. */
export async function crearNoticia(request: NoticiaGuardarRequest): Promise<NoticiaDetalleApi> {
  const response = await apiFetch('/api/noticias', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  if (!response.ok) return leerError(response, 'No se pudo crear la noticia.');
  return (await response.json()) as NoticiaDetalleApi;
}

/** PUT /api/noticias/{id}. */
export async function actualizarNoticia(
  id: number,
  request: NoticiaGuardarRequest,
): Promise<NoticiaDetalleApi> {
  const response = await apiFetch(`/api/noticias/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  if (!response.ok) return leerError(response, 'No se pudo guardar la noticia.');
  return (await response.json()) as NoticiaDetalleApi;
}

/** DELETE /api/noticias/{id} (eliminación lógica). */
export async function desactivarNoticia(id: number): Promise<void> {
  const response = await apiFetch(`/api/noticias/${id}`, { method: 'DELETE' });
  if (!response.ok) {
    const mensaje = (await leerMensajeError(response)) ?? 'No se pudo desactivar la noticia.';
    throw new ApiError(mensaje, response.status);
  }
}

/** POST /api/noticias/imagen; devuelve la ruta guardada. */
export async function subirImagenNoticia(archivo: File): Promise<string> {
  const form = new FormData();
  form.append('archivo', archivo);
  const response = await apiFetch('/api/noticias/imagen', {
    method: 'POST',
    body: form,
  });
  if (!response.ok) return leerError(response, 'No se pudo subir la imagen.');
  const data = (await response.json()) as { ruta?: string };
  if (!data.ruta) throw new ApiError('La respuesta no incluyó la ruta de la imagen.', response.status);
  return data.ruta;
}

/** Normaliza la ruta de una imagen para usarla en <img>. */
export function urlImagenNoticia(ruta: string | null | undefined): string | null {
  if (!ruta) return null;
  if (ruta.startsWith('http://') || ruta.startsWith('https://') || ruta.startsWith('data:')) {
    return ruta;
  }
  // Ruta relativa servida por el backend (ej. /uploads/noticias/...)
  return ruta.startsWith('/') ? ruta : `/${ruta}`;
}
