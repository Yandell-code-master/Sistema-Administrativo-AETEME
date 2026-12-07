/**
 * Wrapper de fetch para la API.
 * - Usa URLs relativas (/api/...) para compartir origen con el proxy de Vite.
 * - Si una petición protegida responde 401, intenta renovar la sesión una vez
 *   (POST /api/auth/renovar) y reintenta la petición original.
 */
export const SESION_EXPIRADA_EVENT = 'aeteme:sesion-expirada';

let refreshPromise: Promise<boolean> | null = null;

function esRutaAuthSinRenovacion(url: string): boolean {
  return url.includes('/api/auth/login') || url.includes('/api/auth/renovar');
}

async function renovarSesion(): Promise<boolean> {
  if (!refreshPromise) {
    refreshPromise = fetch('/api/auth/renovar', { method: 'POST' })
      .then((response) => response.ok)
      .catch(() => false)
      .finally(() => {
        refreshPromise = null;
      });
  }

  return refreshPromise;
}

function obtenerUrl(input: RequestInfo | URL): string {
  if (typeof input === 'string') return input;
  if (input instanceof URL) return input.toString();
  return input.url;
}

export async function apiFetch(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  const response = await fetch(input, init);

  if (response.status !== 401 || esRutaAuthSinRenovacion(obtenerUrl(input))) {
    return response;
  }

  const renovada = await renovarSesion();
  if (!renovada) {
    window.dispatchEvent(new Event(SESION_EXPIRADA_EVENT));
    return response;
  }

  return fetch(input, init);
}

export async function leerMensajeError(response: Response): Promise<string | null> {
  try {
    const data = (await response.json()) as { mensaje?: unknown };
    return typeof data.mensaje === 'string' && data.mensaje.trim() ? data.mensaje : null;
  } catch {
    return null;
  }
}
