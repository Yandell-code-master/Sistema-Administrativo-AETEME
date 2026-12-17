import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useSesion } from '../auth/sesion';
import type { Rol } from '../lib/roles';

interface RequireAuthProps {
  children: ReactNode;
  roles?: Rol[];
}

/** Protege una ruta: exige sesión y, opcionalmente, uno de los roles indicados. */
export default function RequireAuth({ children, roles }: RequireAuthProps) {
  const { estado, usuario, reintentar } = useSesion();
  const location = useLocation();

  if (estado === 'cargando') {
    return (
      <div className="d-flex justify-content-center align-items-center min-vh-100">
        <p className="text-body-md text-on-surface-variant mb-0" role="status" aria-live="polite">
          Verificando sesión...
        </p>
      </div>
    );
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

  if (estado === 'anonimo' || !usuario) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  if (roles && !roles.includes(usuario.rol)) {
    return <Navigate to="/dashboard" replace />;
  }

  return <>{children}</>;
}
