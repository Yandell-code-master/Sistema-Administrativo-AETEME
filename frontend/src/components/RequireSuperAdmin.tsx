import { useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { apiFetch } from '../lib/api';

interface RequireSuperAdminProps {
  children: ReactNode;
}

type Estado = 'cargando' | 'autorizado' | 'no-autenticado' | 'no-autorizado';

interface UsuarioActual {
  rol: string;
}

export default function RequireSuperAdmin({ children }: RequireSuperAdminProps) {
  const [estado, setEstado] = useState<Estado>('cargando');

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

        if (!response.ok) {
          setEstado('no-autenticado');
          return;
        }

        const usuario = (await response.json()) as UsuarioActual;
        if (!activo) return;
        setEstado(usuario.rol === 'SuperAdministrador' ? 'autorizado' : 'no-autorizado');
      } catch {
        if (activo) setEstado('no-autenticado');
      }
    }

    void verificarSesion();
    return () => {
      activo = false;
    };
  }, []);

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

  return <>{children}</>;
}
