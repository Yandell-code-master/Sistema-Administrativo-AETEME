import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { apiFetch, SESION_EXPIRADA_EVENT } from '../lib/api';
import { SesionContext } from './sesion';
import type { UsuarioSesion } from './sesion';

// Funcion que valida el valor del UsuarioSesion
function esUsuarioSesion(valor: unknown): valor is UsuarioSesion // Esto le dice a TypeScript que si la funcion devuelve true entonces el valor es de tipo UsuarioSesion 
{
  if (!valor || typeof valor !== 'object') return false;

  const registro = valor as Record<string, unknown>;
  
  return (
    typeof registro.idUsuario === 'number' &&
    (registro.rol === 'Administrador' || registro.rol === 'SuperAdministrador') &&
    typeof registro.nombreCompleto === 'string' &&
    typeof registro.correo === 'string'
  );
}

// Children es una propiedad especial que react maneja y esta represena a todos los elementos que se encuentran dentro del componente.
export function SesionProvider({ children }: { children: ReactNode }) {
  const [estado, setEstado] = useState<'cargando' | 'autenticado' | 'anonimo' | 'error'>('cargando');
  const [usuario, setUsuario] = useState<UsuarioSesion | null>(null);
  const [intento, setIntento] = useState(0);

  // el callback es una funcion que no se vuelve a crear cada vez que se renderiza el componente, sino que se mantiene la misma referencia.
  const reintentar = useCallback(() => {
    setEstado('cargando');
    setIntento((valor) => valor + 1);
  }, []);

  // useEffect es una funcion que se ejecuta cuando se carga primera vez el componente y cada vez que se actualiza algun valor del array que le pasamos como segundo parametro.
  // Este useEffect es el que se encarga de hacer la peticion y cambiar el estado de la sesion dependiendo de la respuesta del servidor.
  useEffect(() => {
    let activo = true;

    // Aqui solo cramos la funcion nada de esto se ejecuta de forma inmediata.
    async function cargarSesion() {
      try {
        const response = await apiFetch('/api/auth/yo');
        if (!activo) return;

        if (response.status === 401) {
          setUsuario(null);
          setEstado('anonimo');
          return;
        }

        if (!response.ok) {
          setEstado('error');
          return;
        }

        const datos: unknown = await response.json();
        if (!activo) return;

        if (!esUsuarioSesion(datos)) {
          setEstado('error');
          return;
        }

        setUsuario(datos);
        setEstado('autenticado');
      } catch {
        if (activo) setEstado('error');
      }
    }

    void cargarSesion();

    // Esta es la funcion que devuelve el hook effect, esta funcion React la guarda y la llama cuando el componente al que pertenece el efecto se desmonta y antes de ejecutar el efecto
    return () => {
      activo = false;
    };

  }, [intento]);

  // Creamos la funcion para manejar el evento de sesion expirada.
  useEffect(() => {
    function manejarSesionExpirada() {
      setUsuario(null);
      setEstado('anonimo');
    }

    window.addEventListener(SESION_EXPIRADA_EVENT, manejarSesionExpirada);
    return () => window.removeEventListener(SESION_EXPIRADA_EVENT, manejarSesionExpirada);

  }, []);

  const iniciarSesion = useCallback((nuevoUsuario: UsuarioSesion) => {
    setUsuario(nuevoUsuario);
    setEstado('autenticado');
  }, []);

  const actualizarUsuario = useCallback((usuarioActualizado: UsuarioSesion) => {
    setUsuario(usuarioActualizado);
  }, []);

  const cerrarSesion = useCallback(async () => {
    try {
      await apiFetch('/api/auth/cerrar', { method: 'POST' });
    } catch {
      // Si falla la red, igual limpiamos el estado local para no dejar la UI bloqueada.
    } finally {
      setUsuario(null);
      setEstado('anonimo');
    }
  }, []);

  /** Se guarda el resultado de un calculo, solamente lo vuelve a calcular si cambia una de las dependencias. Esto significa que el objeto que se crea en este caso el cual es un 
   * UsuarioSesion se crea una vez y la referencia se mantiene mientras no cambien las dependencias */
  const UsuarioSession = useMemo(
    () => ({
      estado,
      usuario,
      iniciarSesion,
      actualizarUsuario,
      cerrarSesion,
      reintentar,
    }),
    [estado, usuario, iniciarSesion, actualizarUsuario, cerrarSesion, reintentar],
  );

  // Aqui utilizamos el contexto que tenemos en sesion para pasar el UsuarioSesion
  return <SesionContext.Provider value={UsuarioSession}>{children}</SesionContext.Provider>;
}
