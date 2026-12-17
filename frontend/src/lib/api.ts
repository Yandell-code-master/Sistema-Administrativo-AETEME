/**
 * Wrapper de fetch para la API.
 * - Usa URLs relativas (/api/...) para compartir origen con el proxy de Vite.
 * - Si una petición protegida responde 401, intenta renovar la sesión una vez
 *   (POST /api/auth/renovar) y reintenta la petición original.
 */
export const SESION_EXPIRADA_EVENT = 'aeteme:sesion-expirada';

let refreshPromise: Promise<boolean> | null = null;

function esRutaAuth(url: string): boolean {
  return url.includes('/api/auth/login')
}

function esRutaRenovacion(url: string): boolean {
  return url.includes('/api/auth/renovar');
}

async function renovarSesion(): Promise<boolean> {
  
  // Esto es necesario para evitar que si se hacen varias peticiones al mismo tiempo cuando ya esta expirada la sesion, solamente una logre hacer la renovacion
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

// Normalizamos la URL que puede venir en tres formatos distintos, string, URL o Requerst, nosotros la pasamos a string.
function obtenerUrl(input: RequestInfo | URL): string {
  if (typeof input === 'string') return input;
  if (input instanceof URL) return input.toString();
  return input.url;
}


/** fetch para la API: ante un 401 renueva la sesión una vez y repite la petición. */
export async function apiFetch(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  const response = await fetch(input, init);

  /** Devuelve la respuesta cuando, la respuesta no es 401, si la respusta es 401 mira la ruta para ver si tiene sentido renovar, si la ruta es de auth significa que fallo el login
  si la ruta es de renovacion significa que fallo la renovacion, en ambos casos no tiene sentido renovar la sesion */
  const url = obtenerUrl(input);
  if (response.status !== 401 || esRutaAuth(url) || esRutaRenovacion(url)) {
    return response;
  }

  const renovada = await renovarSesion();
  if (!renovada) {
    // Esto dispara el evento.
    window.dispatchEvent(new Event(SESION_EXPIRADA_EVENT));
    return response;
  }

  // Se repite la peticion original, despues de haber renovado la sesion.
  return fetch(input, init);
}

/** Devuelve el campo "mensaje" de una respuesta de error, o null si no viene. */
export async function leerMensajeError(response: Response): Promise<string | null> {
  try {
    const data = (await response.json()) as { mensaje?: unknown };
    return typeof data.mensaje === 'string' && data.mensaje.trim() ? data.mensaje : null;
  } catch {
    return null;
  }
}
