/* ============================================================
   AETEME · Noticias del portal público (RF-SN-01.01.06)
   Consulta a GET /api/publico/noticias (NoticiasPublicasController).
   No requiere sesión: la API solo devuelve noticias activas,
   publicadas y con la fecha de publicación ya cumplida, ordenadas
   de la más reciente a la más antigua.
   ============================================================ */

import { apiFetch } from './api';

/* Tarjeta de noticia (NoticiaPublicaListadoResponse). */
export interface NoticiaPublica {
  idNoticia: number;
  titulo: string;
  extracto: string;
  categoria: string;
  // ISO 8601 en UTC.
  fechaPublicacion: string;
  // Ruta servida por la API (/api/uploads/...) o null si no tiene imagen.
  rutaImagenDestacada: string | null;
}

/* Respuesta paginada (PaginaResponse<T>). */
export interface PaginaNoticiasPublicas {
  items: NoticiaPublica[];
  total: number;
  pagina: number;
  porPagina: number;
  totalPaginas: number;
}

export interface FiltroNoticiasPublicas {
  termino?: string;
  categoria?: string;
  // AAAA-MM-DD (hora de Costa Rica).
  desde?: string;
  hasta?: string;
  pagina?: number;
  // La API acepta de 1 a 50 (9 por defecto).
  porPagina?: number;
}

/** GET /api/publico/noticias; no requiere sesión. */
export async function obtenerNoticiasPublicas(
  filtro: FiltroNoticiasPublicas = {},
  signal?: AbortSignal,
): Promise<PaginaNoticiasPublicas> {
  const parametros = new URLSearchParams();

  for (const [clave, valor] of Object.entries(filtro)) {
    if (valor !== undefined && valor !== '') {
      parametros.set(clave, String(valor));
    }
  }

  const consulta = parametros.toString();
  const response = await apiFetch(`/api/publico/noticias${consulta ? `?${consulta}` : ''}`, {
    signal,
  });

  if (!response.ok) {
    throw new Error(`No se pudieron cargar las noticias (HTTP ${response.status}).`);
  }

  return (await response.json()) as PaginaNoticiasPublicas;
}
