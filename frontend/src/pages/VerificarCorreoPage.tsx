import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import AuthLayout from '../layouts/AuthLayout';
import LogoMark from '../components/LogoMark';
import SystemBadge from '../components/SystemBadge';
import { leerMensajeError } from '../lib/api';

type Estado = 'cargando' | 'exito' | 'error';

/** Verifica el correo con el token del enlace (/verificar). */
export default function VerificarCorreoPage() {
  const [searchParams] = useSearchParams();
  const token = searchParams.get('token')?.trim() ?? '';
  const [estado, setEstado] = useState<Estado>(token ? 'cargando' : 'error');
  const [mensaje, setMensaje] = useState(
    token ? 'Estamos verificando su correo.' : 'El enlace de verificación no es válido.',
  );
  const solicitado = useRef(false);

  useEffect(() => {
    if (!token || solicitado.current) return;
    solicitado.current = true;

    async function verificar() {
      try {
        const response = await fetch('/api/usuarios/verificar', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ tokenVerificacionCorreo: token }),
        });

        const mensajeRespuesta = await leerMensajeError(response);
        if (response.ok) {
          setEstado('exito');
          setMensaje(mensajeRespuesta ?? 'Correo verificado correctamente. Ya puede iniciar sesión.');
          return;
        }

        setEstado('error');
        setMensaje(mensajeRespuesta ?? 'No se pudo verificar el correo. Solicite un nuevo enlace.');
      } catch {
        setEstado('error');
        setMensaje('No se pudo conectar con el servidor. Intente de nuevo.');
      }
    }

    void verificar();
  }, [token]);

  return (
    <AuthLayout>
      <header className="text-center mb-4">
        <div className="mb-2">
          <LogoMark />
        </div>
        <SystemBadge label="Sistema Administrativo Oficial" />
        <h1 id="titulo-verificar" className="text-headline-md text-on-surface mt-1 mb-1">
          Verificación de correo
        </h1>
      </header>

      <div className="success-card" role="status" aria-live="polite">
        <div className="success-icon" aria-hidden="true">
          <span className="material-symbols-outlined">
            {estado === 'cargando' ? 'hourglass_top' : estado === 'exito' ? 'mark_email_read' : 'error'}
          </span>
        </div>

        <h2 className="text-headline-lg text-on-surface">
          {estado === 'cargando'
            ? 'Verificando su cuenta'
            : estado === 'exito'
              ? 'Correo verificado'
              : 'No se pudo verificar'}
        </h2>

        <p className="text-body-md mb-0">{mensaje}</p>

        {estado !== 'cargando' ? (
          <div className="success-actions">
            <Link className="btn-submit" to="/login">
              <span className="material-symbols-outlined" aria-hidden="true">
                login
              </span>
              <span>Ir a iniciar sesión</span>
            </Link>
          </div>
        ) : null}
      </div>
    </AuthLayout>
  );
}
