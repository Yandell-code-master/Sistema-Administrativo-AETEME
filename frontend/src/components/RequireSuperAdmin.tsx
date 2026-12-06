import { useCallback, useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { apiFetch } from '../lib/api';

interface RequireSuperAdminProps {
  children: ReactNode;
}

type Estado = 'cargando' | 'autorizado' | 'no-autenticado' | 'no-autorizado' | 'error';

interface UsuarioActual {
  rol: string;
}

export default function RequireSuperAdmin({ children }: RequireSuperAdminProps) {
  const [estado, setEstado] = useState<Estado>('cargando');
  const [intento, setIntento] = useState(0);

  const reintentar = useCallback(() => {
    setEstado('cargando');
    setIntento((valor) => valor + 1);
  }, []);

  useEffect(() => {
    let activo = true;

    async function verificarSesion() {
      try {
        const response = await apiFetch('/api/auth/yo');
        if (!activo) return;

        if (response.status === 401) {
          setEstado('no-autenticado');
          return;
        }

        if (response.status === 403) {
          setEstado('no-autorizado');
          return;
        }

        if (!response.ok) {
          setEstado('error');
          return;
        }

        const usuario = (await response.json()) as UsuarioActual;
        if (!activo) return;
        setEstado(usuario.rol === 'SuperAdministrador' ? 'autorizado' : 'no-autorizado');
      } catch {
        if (activo) setEstado('error');
      }
    }

    void verificarSesion();
    return () => {
      activo = false;
    };
  }, [intento]);

  if (estado === 'cargando') {
    return (
      <div className="d-flex justify-content-center align-items-center min-vh-100">
        <p className="text-body-md text-on-surface-variant mb-0" role="status" aria-live="polite">
          Verificando sesión...
        </p>
      </div>
    );
  }

  if (estado === 'no-autenticado') {
    return <Navigate to="/login" replace />;
  }

  if (estado === 'no-autorizado') {
    return <Navigate to="/" replace />;
  }

  if (estado === 'error') {
    return (
      <div className="d-flex justify-content-center align-items-center min-vh-100 p-4">
        <div className="text-center" role="alert" aria-live="polite">
          <p className="text-body-md text-on-surface mb-2">No se pudo verificar la sesión.</p>
          <p className="text-body-sm text-on-surface-variant mb-3">
            Compruebe su conexión e intente de nuevo.
          </p>
          <button type="button" className="btn-aeteme-primary" onClick={reintentar}>
            Reintentar
          </button>
        </div>
      </div>
    );
  }

  return <>{children}</>;
}
