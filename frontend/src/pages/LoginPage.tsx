import { useState } from 'react';
import type { FormEvent } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router-dom';
import AuthLayout from '../layouts/AuthLayout';
import LogoMark from '../components/LogoMark';
import SystemBadge from '../components/SystemBadge';
import DynamicAlert from '../components/DynamicAlert';
import type { DynamicAlertType } from '../components/DynamicAlert';
import TextField from '../components/TextField';
import PasswordField from '../components/PasswordField';
import SubmitButton from '../components/SubmitButton';
import FooterInstitucional from '../components/FooterInstitucional';
import { apiFetch } from '../lib/api';
import { useSesion } from '../auth/sesion';
import type { UsuarioSesion } from '../auth/sesion';

interface LoginResponse {
  usuario: UsuarioSesion;
}

export default function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const { estado, iniciarSesion } = useSesion();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [alertType, setAlertType] = useState<DynamicAlertType | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const destino = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname;

  if (estado === 'autenticado') {
    return <Navigate to={destino || '/dashboard'} replace />;
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setAlertType(null);

    const correo = email.trim();
    if (!correo || !password) {
      setAlertType('invalid');
      return;
    }

    setIsSubmitting(true);
    try {
      const response = await apiFetch('/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ correo, contrasena: password }),
      });

      if (response.ok) {
        const datos = (await response.json()) as LoginResponse;
        iniciarSesion(datos.usuario);
        navigate(destino || '/dashboard', { replace: true });
        return;
      }

      if (response.status === 403) {
        setAlertType('unverified');
        return;
      }

      setAlertType(response.status === 401 ? 'invalid' : 'error');
    } catch {
      setAlertType('error');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AuthLayout>
      <header className="text-center mb-4">
        <div className="mb-2">
          <LogoMark />
        </div>
        <SystemBadge />
        <h1 id="titulo-login" className="text-headline-md text-on-surface mt-1 mb-1">
          Ingreso al Portal Administrativo
        </h1>
        <p
          className="text-body-sm text-on-surface-variant mb-0 mx-auto"
          style={{ maxWidth: '24rem' }}
        >
          Gestión interna institucional, reglamentaria y deportiva de Esparza, Costa Rica.
        </p>
      </header>

      <p className="text-body-sm text-on-surface-variant mb-3 text-center" role="note">
        Por seguridad, la sesión se cierra automáticamente tras 15 minutos de inactividad.
      </p>

      {alertType ? <DynamicAlert type={alertType} onDismiss={() => setAlertType(null)} /> : null}

      <form className="d-flex flex-column gap-3" onSubmit={handleSubmit} autoComplete="off">
        <TextField
          id="adminEmail"
          label="Correo electrónico"
          type="email"
          value={email}
          onChange={setEmail}
          icon="alternate_email"
          placeholder="usuario@gmail.com"
          autoComplete="email"
          required
        />

        <PasswordField
          id="adminPassword"
          label="Contraseña de Acceso"
          value={password}
          onChange={setPassword}
          placeholder="••••••••••••"
          autoComplete="current-password"
          required
        />

        <div className="pt-1">
          <SubmitButton disabled={isSubmitting} />
        </div>
      </form>

      <FooterInstitucional />
    </AuthLayout>
  );
}
