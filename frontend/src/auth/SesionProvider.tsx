import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { apiFetch, SESION_EXPIRADA_EVENT } from '../lib/api';
import { SesionContext } from './sesion';
import type { UsuarioSesion } from './sesion';

function esUsuarioSesion(valor: unknown): valor is UsuarioSesion {
  if (!valor || typeof valor !== 'object') return false;
  const registro = valor as Record<string, unknown>;
  return (
    typeof registro.idUsuario === 'number' &&
    (registro.rol === 'Administrador' || registro.rol === 'SuperAdministrador') &&
    typeof registro.nombreCompleto === 'string' &&
    typeof registro.correo === 'string'
  );
}

export function SesionProvider({ children }: { children: ReactNode }) {
  const [estado, setEstado] = useState<'cargando' | 'autenticado' | 'anonimo' | 'error'>('cargando');
  const [usuario, setUsuario] = useState<UsuarioSesion | null>(null);
  const [intento, setIntento] = useState(0);

  const reintentar = useCallback(() => {
    setEstado('cargando');
    setIntento((valor) => valor + 1);
  }, []);

  useEffect(() => {
    let activo = true;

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
    return () => {
      activo = false;
    };
  }, [intento]);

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

  const value = useMemo(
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

  return <SesionContext.Provider value={value}>{children}</SesionContext.Provider>;
}
