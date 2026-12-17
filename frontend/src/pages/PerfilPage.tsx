import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import AdminLayout from '../layouts/AdminLayout';
import ConfirmDialog from '../components/ConfirmDialog';
import Toast from '../components/Toast';
import PasswordField from '../components/PasswordField';
import PasswordStrengthMeter from '../components/PasswordStrengthMeter';
import SubmitButton from '../components/SubmitButton';
import { useSesion } from '../auth/sesion';
import { esSuperAdministrador } from '../lib/roles';
import { apiFetch, leerMensajeError } from '../lib/api';
import { validatePassword, INVALID_PASSWORD_MESSAGE } from '../lib/passwordPolicy';

const TRATAMIENTOS = new Set(['lic', 'prof', 'dr', 'dra', 'ing', 'sr', 'sra', 'mtro', 'mtra']);

const PATRON_NOMBRE = /^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s.-]+$/;
const PATRON_CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

type EstadoCarga = 'cargando' | 'listo' | 'error';

interface PerfilApi {
  idUsuario: number;
  rol: string;
  nombreCompleto: string;
  correo: string;
  correoVerificado: boolean;
  fechaCreacion: string;
}

interface BorradorCuenta {
  nombreCompleto: string;
  correo: string;
}

interface ErroresCuenta {
  nombreCompleto: string;
  correo: string;
  contrasenaActual: string;
}

interface ErroresContrasena {
  contrasenaActual: string;
  nuevaContrasena: string;
  confirmarContrasena: string;
}

const CAMPOS_ERRORES_VACIOS: ErroresCuenta = {
  nombreCompleto: '',
  correo: '',
  contrasenaActual: '',
};

/* Iniciales del avatar con el mismo estilo que las demás pantallas: se saltan los
   tratamientos (Lic., Prof., Dr.…) y se toman las dos primeras letras significativas. */
function iniciales(nombreCompleto: string): string {
  const palabras = nombreCompleto.trim().split(/\s+/).filter(Boolean);
  const significativas = palabras.filter(
    (palabra) => !TRATAMIENTOS.has(palabra.replace(/\.$/, '').toLowerCase()),
  );
  const nombres = significativas.length > 0 ? significativas : palabras;
  if (nombres.length === 0) return '?';

  const primera = nombres[0].charAt(0);
  const segunda = nombres.length > 1 ? nombres[1].charAt(0) : nombres[0].charAt(1);
  return `${primera}${segunda}`.toUpperCase();
}

function esPerfilApi(valor: unknown): valor is PerfilApi {
  if (!valor || typeof valor !== 'object') return false;
  const registro = valor as Record<string, unknown>;
  return (
    typeof registro.idUsuario === 'number' &&
    typeof registro.rol === 'string' &&
    typeof registro.nombreCompleto === 'string' &&
    typeof registro.correo === 'string' &&
    typeof registro.correoVerificado === 'boolean' &&
    typeof registro.fechaCreacion === 'string'
  );
}

function formatearFecha(fechaCreacion: string): string {
  const fecha = new Date(fechaCreacion);
  if (Number.isNaN(fecha.getTime())) return '—';
  return fecha.toLocaleDateString('es-CR', { year: 'numeric', month: 'long', day: 'numeric' });
}

/* Mi Perfil — pantalla de la propia cuenta (RF-SU-01.02.03 y RF-SU-01.02.04).
   El SuperAdministrador administra el resto de usuarios desde Gestión de Usuarios; aquí solo
   se gestiona la propia cuenta, que no puede darse de baja. */
export default function PerfilPage() {
  const { usuario, actualizarUsuario, cerrarSesion } = useSesion();
  const navigate = useNavigate();

  const [perfil, setPerfil] = useState<PerfilApi | null>(null);
  const [estadoCarga, setEstadoCarga] = useState<EstadoCarga>('cargando');
  const [intento, setIntento] = useState(0);

  const [borrador, setBorrador] = useState<BorradorCuenta>({ nombreCompleto: '', correo: '' });
  const [errores, setErrores] = useState<ErroresCuenta>(CAMPOS_ERRORES_VACIOS);
  const [guardando, setGuardando] = useState(false);

  const [contrasenaActual, setContrasenaActual] = useState('');
  const [nuevaContrasena, setNuevaContrasena] = useState('');
  const [confirmarContrasena, setConfirmarContrasena] = useState('');
  const [erroresContrasena, setErroresContrasena] = useState<ErroresContrasena>({
    contrasenaActual: '',
    nuevaContrasena: '',
    confirmarContrasena: '',
  });
  const [cambiandoContrasena, setCambiandoContrasena] = useState(false);

  const [toast, setToast] = useState<{ message: string; icon: string } | null>(null);
  const [bajaAbierta, setBajaAbierta] = useState(false);
  const [bajaPassword, setBajaPassword] = useState('');
  const [bajaEnCurso, setBajaEnCurso] = useState(false);

  useEffect(() => {
    let activo = true;

    async function cargarPerfil() {
      try {
        const response = await apiFetch('/api/usuarios/perfil');
        if (!activo) return;

        if (!response.ok) {
          setEstadoCarga('error');
          return;
        }

        const datos: unknown = await response.json();
        if (!activo) return;

        if (!esPerfilApi(datos)) {
          setEstadoCarga('error');
          return;
        }

        setPerfil(datos);
        setBorrador({ nombreCompleto: datos.nombreCompleto, correo: datos.correo });
        setEstadoCarga('listo');
      } catch {
        if (activo) setEstadoCarga('error');
      }
    }

    void cargarPerfil();
    return () => {
      activo = false;
    };
  }, [intento]);

  function reintentar() {
    setEstadoCarga('cargando');
    setIntento((valor) => valor + 1);
  }

  function validarBorrador(): boolean {
    const siguientes: ErroresCuenta = { ...CAMPOS_ERRORES_VACIOS };

    const nombre = borrador.nombreCompleto.trim();
    if (!nombre) siguientes.nombreCompleto = 'El nombre completo es obligatorio.';
    else if (nombre.length < 3 || nombre.length > 80)
      siguientes.nombreCompleto = 'El nombre debe tener entre 3 y 80 caracteres.';
    else if (!PATRON_NOMBRE.test(nombre))
      siguientes.nombreCompleto = 'Solo se admiten letras, tildes, espacios, puntos y guiones.';

    const correo = borrador.correo.trim();
    if (!correo) siguientes.correo = 'El correo es obligatorio.';
    else if (!PATRON_CORREO.test(correo)) siguientes.correo = 'Ingrese una dirección de correo válida.';

    if (!contrasenaActual) siguientes.contrasenaActual = 'La contraseña actual es obligatoria.';

    setErrores(siguientes);
    return Object.values(siguientes).every((error) => error === '');
  }

  async function handleGuardarPerfil(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (guardando) return;
    if (!perfil) return;

    if (!validarBorrador()) {
      const primerInvalido = document.querySelector('.is-invalid');
      if (primerInvalido instanceof HTMLElement) primerInvalido.focus();
      return;
    }

    setGuardando(true);
    setToast(null);
    const nombre = borrador.nombreCompleto.trim();
    const correo = borrador.correo.trim();

    try {
      const response = await apiFetch('/api/usuarios/perfil', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          nombreCompleto: nombre,
          correo,
          contrasenaActual,
        }),
      });

      if (response.ok) {
        const correoCambiado = correo.trim().toLowerCase() !== perfil.correo.trim().toLowerCase();
        const actualizado: PerfilApi = {
          ...perfil,
          nombreCompleto: nombre,
          correo,
          correoVerificado: correoCambiado ? false : perfil.correoVerificado,
        };
        setPerfil(actualizado);
        actualizarUsuario({
          idUsuario: perfil.idUsuario,
          rol: usuario?.rol ?? 'Administrador',
          nombreCompleto: nombre,
          correo,
        });
        setBorrador({ nombreCompleto: nombre, correo });
        setToast({
          message: correoCambiado
            ? 'Perfil actualizado. Se envió un correo de verificación al nuevo correo.'
            : 'Perfil actualizado correctamente.',
          icon: 'check_circle',
        });
        return;
      }

      const mensaje = await leerMensajeError(response);
      if (response.status === 409) {
        setErrores((prev) => ({ ...prev, correo: mensaje ?? 'Ya existe una cuenta registrada con ese correo.' }));
        return;
      }

      setToast({ message: mensaje ?? 'No se pudo actualizar el perfil.', icon: 'error' });
    } catch {
      setToast({ message: 'No se pudo conectar con el servidor.', icon: 'error' });
    } finally {
      setGuardando(false);
    }
  }

  function validarCambioContrasena(): boolean {
    const siguientes: ErroresContrasena = {
      contrasenaActual: '',
      nuevaContrasena: '',
      confirmarContrasena: '',
    };

    if (!contrasenaActual) siguientes.contrasenaActual = 'La contraseña actual es obligatoria.';
    if (!nuevaContrasena) siguientes.nuevaContrasena = 'La nueva contraseña es obligatoria.';
    else if (!validatePassword(nuevaContrasena)) siguientes.nuevaContrasena = INVALID_PASSWORD_MESSAGE;
    if (!confirmarContrasena) siguientes.confirmarContrasena = 'Debe confirmar la contraseña.';
    else if (nuevaContrasena !== confirmarContrasena)
      siguientes.confirmarContrasena = 'Las contraseñas no coinciden. Verifique ambas claves.';

    setErroresContrasena(siguientes);

    return (
      siguientes.contrasenaActual === '' &&
      siguientes.nuevaContrasena === '' &&
      siguientes.confirmarContrasena === ''
    );
  }

  async function handleCambiarContrasena(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (cambiandoContrasena) return;

    if (!validarCambioContrasena()) {
      const primerInvalido = document.querySelector('.is-invalid');
      if (primerInvalido instanceof HTMLElement) primerInvalido.focus();
      return;
    }

    setCambiandoContrasena(true);
    setToast(null);
    try {
      const response = await apiFetch('/api/auth/perfil/contrasena', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contrasenaActual,
          nuevaContrasena,
        }),
      });

      if (response.ok) {
        setToast({ message: 'Contraseña actualizada correctamente.', icon: 'check_circle' });
        setContrasenaActual('');
        setNuevaContrasena('');
        setConfirmarContrasena('');
        setErroresContrasena({ contrasenaActual: '', nuevaContrasena: '', confirmarContrasena: '' });
        return;
      }

      const mensaje = await leerMensajeError(response);
      setToast({ message: mensaje ?? 'No se pudo cambiar la contraseña.', icon: 'error' });
    } catch {
      setToast({ message: 'No se pudo conectar con el servidor.', icon: 'error' });
    } finally {
      setCambiandoContrasena(false);
    }
  }

  async function confirmarBaja() {
    if (bajaEnCurso) return;

    setBajaEnCurso(true);
    try {
      const response = await apiFetch('/api/usuarios/perfil', {
        method: 'DELETE',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ contrasena: bajaPassword }),
      });

      if (response.ok) {
        setToast({ message: 'Cuenta dada de baja correctamente.', icon: 'check_circle' });
        await cerrarSesion();
        navigate('/login', { replace: true });
        return;
      }

      const mensaje = await leerMensajeError(response);
      setToast({ message: mensaje ?? 'No se pudo dar de baja la cuenta.', icon: 'error' });
    } catch {
      setToast({ message: 'No se pudo conectar con el servidor.', icon: 'error' });
    } finally {
      setBajaEnCurso(false);
      setBajaAbierta(false);
      setBajaPassword('');
    }
  }

  const puedeGestionarPerfil = !esSuperAdministrador(usuario?.rol);

  return (
    <AdminLayout>
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Mi Perfil</h1>
          <p className="page-subtitle text-body-md">
            Consulte y mantenga actualizada su información de cuenta. Los cambios de correo requieren
            una nueva verificación.
          </p>
        </div>
      </div>

      {estadoCarga === 'cargando' ? (
        <section className="panel-card" aria-labelledby="tituloPerfilCargando">
          <div className="p-4 text-center text-body-md text-on-surface-variant" role="status" aria-live="polite">
            Cargando perfil…
          </div>
        </section>
      ) : null}

      {estadoCarga === 'error' ? (
        <section className="panel-card" aria-labelledby="tituloPerfilError">
          <div className="p-4 text-center" role="alert">
            <p className="text-body-md text-on-surface mb-2">No se pudo cargar el perfil.</p>
            <button type="button" className="btn-aeteme-primary text-label-md" onClick={reintentar}>
              Reintentar
            </button>
          </div>
        </section>
      ) : null}

      {estadoCarga === 'listo' && perfil ? (
        <>
          {!perfil.correoVerificado ? (
            <section className="advisory-banner" aria-label="Verificación de correo pendiente">
              <div className="advisory-icon">
                <span className="material-symbols-outlined" aria-hidden="true">
                  info
                </span>
              </div>
              <div>
                <span className="advisory-title text-label-md">Verificación de correo</span>
                <p className="text-body-md">
                  Su correo no está verificado. Revise su bandeja de entrada para activar el acceso al
                  sistema.
                </p>
              </div>
            </section>
          ) : null}

          <section className="panel-card" aria-labelledby="tituloResumenCuenta">
            <div className="p-4">
              <div className="d-flex flex-column flex-md-row align-items-center gap-3">
                <span className="user-avatar user-avatar--soft" aria-hidden="true">
                  {iniciales(perfil.nombreCompleto)}
                </span>
                <div className="flex-grow-1">
                  <p className="text-headline-md text-on-surface mb-1">{perfil.nombreCompleto}</p>
                  <a className="user-email text-body-md" href={`mailto:${perfil.correo}`}>
                    {perfil.correo}
                  </a>
                  <div className="mt-2 d-flex flex-wrap gap-2">
                    <span className="status-chip status-chip--active text-label-sm" role="status">
                      <span className="dot" aria-hidden="true" />
                      Activa
                    </span>
                    <span
                      className={`status-chip status-chip--${perfil.correoVerificado ? 'active' : 'pending'} text-label-sm`}
                      role="status"
                    >
                      {perfil.correoVerificado ? (
                        <>
                          <span className="dot" aria-hidden="true" />
                          Correo verificado
                        </>
                      ) : (
                        <>
                          <span className="material-symbols-outlined" aria-hidden="true">
                            schedule
                          </span>
                          Pendiente de verificación
                        </>
                      )}
                    </span>
                  </div>
                </div>
              </div>
              <p className="text-body-sm text-on-surface-variant mt-3 mb-0">
                Rol: <strong className="text-on-surface">{perfil.rol}</strong> · Cuenta creada el{' '}
                {formatearFecha(perfil.fechaCreacion)}
              </p>
            </div>
          </section>

          <section className="panel-card" aria-labelledby="tituloDatosCuenta">
            <div className="registro-form">
              <div>
                <h2 className="text-headline-sm text-on-surface" id="tituloDatosCuenta">
                  Datos de la cuenta
                </h2>
                <p className="text-body-sm text-on-surface-variant mb-0">
                  Nombre visible y correo de inicio de sesión. Requiere la contraseña actual para
                  guardar.
                </p>
              </div>

              <form onSubmit={handleGuardarPerfil} noValidate>
                <div className="form-group-aeteme">
                  <label className="form-label-aeteme" htmlFor="inputPerfilNombre">
                    <span>
                      Nombre completo{' '}
                      <span className="required-mark" aria-hidden="true">
                        *
                      </span>
                    </span>
                  </label>
                  <div className="input-field">
                    <span
                      className="material-symbols-outlined input-icon input-icon-start"
                      aria-hidden="true"
                    >
                      badge
                    </span>
                    <input
                      className={`form-control-aeteme${errores.nombreCompleto ? ' is-invalid' : ''}`}
                      id="inputPerfilNombre"
                      type="text"
                      value={borrador.nombreCompleto}
                      onChange={(evento) =>
                        setBorrador((prev) => ({ ...prev, nombreCompleto: evento.target.value }))
                      }
                      placeholder="Ej. Roberto Méndez Castro"
                      required
                      minLength={3}
                      maxLength={80}
                      aria-invalid={Boolean(errores.nombreCompleto)}
                    />
                  </div>
                  {errores.nombreCompleto ? (
                    <p className="input-feedback-error" role="alert">
                      {errores.nombreCompleto}
                    </p>
                  ) : null}
                </div>

                <div className="form-group-aeteme">
                  <label className="form-label-aeteme" htmlFor="inputPerfilCorreo">
                    <span>
                      Correo{' '}
                      <span className="required-mark" aria-hidden="true">
                        *
                      </span>
                    </span>
                  </label>
                  <div className="input-field">
                    <span
                      className="material-symbols-outlined input-icon input-icon-start"
                      aria-hidden="true"
                    >
                      mail
                    </span>
                    <input
                      className={`form-control-aeteme${errores.correo ? ' is-invalid' : ''}`}
                      id="inputPerfilCorreo"
                      type="email"
                      value={borrador.correo}
                      onChange={(evento) => setBorrador((prev) => ({ ...prev, correo: evento.target.value }))}
                      placeholder="usuario@gmail.com"
                      required
                      autoComplete="email"
                      aria-invalid={Boolean(errores.correo)}
                    />
                  </div>
                  {errores.correo ? (
                    <p className="input-feedback-error" role="alert">
                      {errores.correo}
                    </p>
                  ) : null}
                </div>

                <div className="form-group-aeteme">
                  <PasswordField
                    id="inputPerfilContrasenaActual"
                    label="Contraseña actual"
                    value={contrasenaActual}
                    onChange={(valor) => {
                      setContrasenaActual(valor);
                      if (errores.contrasenaActual)
                        setErrores((prev) => ({ ...prev, contrasenaActual: '' }));
                    }}
                    placeholder="Ingrese su contraseña"
                    autoComplete="current-password"
                    required
                  />
                  {errores.contrasenaActual ? (
                    <p className="input-feedback-error" role="alert">
                      {errores.contrasenaActual}
                    </p>
                  ) : null}
                </div>

                <div className="form-actions">
                  <SubmitButton
                    label={guardando ? 'Guardando…' : 'Guardar cambios'}
                    icon={guardando ? 'progress_activity' : 'save'}
                    disabled={guardando}
                  />
                </div>
              </form>
            </div>
          </section>

          <section className="panel-card" aria-labelledby="tituloSeguridad">
            <div className="registro-form">
              <div>
                <h2 className="text-headline-sm text-on-surface" id="tituloSeguridad">
                  Seguridad
                </h2>
                <p className="text-body-sm text-on-surface-variant mb-0">
                  Cambie su contraseña. Al confirmar, solo se cierran las demás sesiones activas.
                </p>
              </div>

              <form onSubmit={handleCambiarContrasena} noValidate>
                <div className="form-group-aeteme">
                  <PasswordField
                    id="inputPerfilContrasenaActualSeguridad"
                    label="Contraseña actual"
                    value={contrasenaActual}
                    onChange={(valor) => {
                      setContrasenaActual(valor);
                      if (erroresContrasena.contrasenaActual)
                        setErroresContrasena((prev) => ({ ...prev, contrasenaActual: '' }));
                    }}
                    placeholder="Ingrese su contraseña"
                    autoComplete="current-password"
                    required
                  />
                  {erroresContrasena.contrasenaActual ? (
                    <p className="input-feedback-error" role="alert">
                      {erroresContrasena.contrasenaActual}
                    </p>
                  ) : null}
                </div>

                <div className="form-group-aeteme">
                  <PasswordField
                    id="inputPerfilNuevaContrasena"
                    label="Nueva contraseña"
                    value={nuevaContrasena}
                    onChange={(valor) => setNuevaContrasena(valor)}
                    placeholder="Ingrese la nueva contraseña"
                    autoComplete="new-password"
                    required
                    minLength={8}
                  />
                  {erroresContrasena.nuevaContrasena ? (
                    <p className="input-feedback-error" role="alert">
                      {erroresContrasena.nuevaContrasena}
                    </p>
                  ) : null}
                  <PasswordStrengthMeter value={nuevaContrasena} />
                </div>

                <div className="form-group-aeteme">
                  <PasswordField
                    id="inputPerfilConfirmarContrasena"
                    label="Confirmar nueva contraseña"
                    value={confirmarContrasena}
                    onChange={(valor) => setConfirmarContrasena(valor)}
                    placeholder="Repita la nueva contraseña"
                    autoComplete="new-password"
                    required
                    minLength={8}
                  />
                  {erroresContrasena.confirmarContrasena ? (
                    <p className="input-feedback-error" role="alert">
                      {erroresContrasena.confirmarContrasena}
                    </p>
                  ) : null}
                </div>

                <div className="form-actions">
                  <SubmitButton
                    label={cambiandoContrasena ? 'Actualizando…' : 'Cambiar contraseña'}
                    icon={cambiandoContrasena ? 'progress_activity' : 'key_change'}
                    disabled={cambiandoContrasena}
                  />
                </div>
              </form>
            </div>
          </section>

          {puedeGestionarPerfil ? (
            <section className="panel-card" aria-labelledby="tituloZonaPeligro">
              <div className="registro-form">
                <div>
                  <h2 className="text-headline-sm text-on-surface" id="tituloZonaPeligro">
                    Zona de peligro
                  </h2>
                  <p className="text-body-sm text-on-surface-variant mb-0">
                    La baja de cuenta es lógica: la cuenta se desactiva, se cierran las sesiones activas
                    y no puede recuperarse desde la interfaz.
                  </p>
                </div>

                <div className="form-actions">
                  <button
                    type="button"
                    className="btn-aeteme-danger text-label-md"
                    onClick={() => setBajaAbierta(true)}
                    disabled={bajaEnCurso}
                  >
                    <span className="material-symbols-outlined" aria-hidden="true">
                      person_off
                    </span>
                    <span>Dar de baja mi cuenta</span>
                  </button>
                </div>
              </div>
            </section>
          ) : null}

          <ConfirmDialog
            open={bajaAbierta}
            title="Dar de baja mi cuenta"
            description="La cuenta dejará de poder iniciar sesión y se cerrarán las sesiones activas."
            note="La baja es lógica (Activo = false); no se elimina el registro y no se puede deshacer."
            confirmLabel="Dar de baja"
            icon="person_off"
            pending={bajaEnCurso}
            passwordLabel="Contraseña"
            passwordValue={bajaPassword}
            onPasswordChange={setBajaPassword}
            passwordPlaceholder="Ingrese su contraseña"
            onConfirm={() => void confirmarBaja()}
            onClose={() => {
              if (!bajaEnCurso) {
                setBajaAbierta(false);
                setBajaPassword('');
              }
            }}
          />

          <Toast message={toast?.message ?? null} icon={toast?.icon ?? 'check_circle'} onDismiss={() => setToast(null)} />
        </>
      ) : null}
    </AdminLayout>
  );
}
