import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import AdminLayout from '../layouts/AdminLayout';
import ConfirmDialog from '../components/ConfirmDialog';
import Toast from '../components/Toast';
import { apiFetch, leerMensajeError } from '../lib/api';

interface UsuarioAdmin {
  idUsuario: number;
  nombre: string;
  correo: string;
}

interface UsuarioApi {
  idUsuario: number;
  nombreCompleto: string;
  correo: string;
}

type EstadoCarga = 'cargando' | 'listo' | 'error';

const TRATAMIENTOS = new Set(['lic', 'prof', 'dr', 'dra', 'ing', 'sr', 'sra', 'mtro', 'mtra']);

const normalizar = (texto: string) =>
  texto
    .toLocaleLowerCase('es')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '');

/* Iniciales del avatar con el mismo estilo que la pantalla original: se saltan los
   tratamientos (Lic., Prof., Dr.…) y se toman las dos primeras letras significativas. */
function iniciales(nombreCompleto: string): string {
  const palabras = nombreCompleto.trim().split(/\s+/).filter(Boolean);
  const significativas = palabras.filter(
    (palabra) => !TRATAMIENTOS.has(palabra.replace(/\.$/, '').toLocaleLowerCase('es')),
  );
  const nombres = significativas.length > 0 ? significativas : palabras;
  if (nombres.length === 0) return '?';

  const primera = nombres[0].charAt(0);
  const segunda = nombres.length > 1 ? nombres[1].charAt(0) : nombres[0].charAt(1);
  return `${primera}${segunda}`.toLocaleUpperCase('es');
}

function esUsuarioApi(valor: unknown): valor is UsuarioApi {
  if (!valor || typeof valor !== 'object') return false;
  const registro = valor as Record<string, unknown>;
  return (
    typeof registro.idUsuario === 'number' &&
    typeof registro.nombreCompleto === 'string' &&
    typeof registro.correo === 'string'
  );
}

/* Gestión de Usuarios — pantalla exclusiva del SuperAdministrador (RF-SU-01.02).
   Las cuentas se leen de la API y la baja es lógica (Activo = 0 en base de datos),
   pero la cuenta dada de baja se retira de esta vista: el atributo estado/Activo es
   un detalle de persistencia y no se muestra. */
export default function GestionUsuariosPage() {
  const [termino, setTermino] = useState('');
  const [usuarios, setUsuarios] = useState<UsuarioAdmin[]>([]);
  const [estadoCarga, setEstadoCarga] = useState<EstadoCarga>('cargando');
  const [intento, setIntento] = useState(0);
  const [destino, setDestino] = useState<UsuarioAdmin | null>(null);
  const [bajaEnCurso, setBajaEnCurso] = useState(false);
  const [toast, setToast] = useState<{ message: string; icon: string } | null>(null);

  useEffect(() => {
    let activo = true;

    async function cargarUsuarios() {
      try {
        const response = await apiFetch('/api/usuarios');
        if (!activo) return;

        if (!response.ok) {
          setEstadoCarga('error');
          return;
        }

        const datos: unknown = await response.json();
        if (!activo) return;

        if (!Array.isArray(datos) || !datos.every(esUsuarioApi)) {
          setEstadoCarga('error');
          return;
        }

        setUsuarios(
          datos.map((usuario) => ({
            idUsuario: usuario.idUsuario,
            nombre: usuario.nombreCompleto,
            correo: usuario.correo,
          })),
        );
        setEstadoCarga('listo');
      } catch {
        if (activo) setEstadoCarga('error');
      }
    }

    void cargarUsuarios();
    return () => {
      activo = false;
    };
  }, [intento]);

  const filtrados = useMemo(() => {
    const q = normalizar(termino.trim());
    if (!q) return usuarios;
    return usuarios.filter(
      (usuario) => normalizar(usuario.nombre).includes(q) || normalizar(usuario.correo).includes(q),
    );
  }, [termino, usuarios]);

  function reintentar() {
    setEstadoCarga('cargando');
    setIntento((valor) => valor + 1);
  }

  async function confirmarBaja() {
    if (!destino || bajaEnCurso) return;

    const { idUsuario, nombre } = destino;
    setBajaEnCurso(true);

    try {
      const response = await apiFetch(`/api/usuarios/${idUsuario}`, { method: 'DELETE' });

      if (response.ok) {
        setUsuarios((prev) => prev.filter((usuario) => usuario.idUsuario !== idUsuario));
        setToast({ message: `Cuenta de ${nombre} desactivada correctamente`, icon: 'person_off' });
      } else {
        const mensaje = await leerMensajeError(response);
        setToast({ message: mensaje ?? 'No se pudo dar de baja la cuenta.', icon: 'error' });
      }
    } catch {
      setToast({ message: 'No se pudo conectar con el servidor.', icon: 'error' });
    } finally {
      setBajaEnCurso(false);
      setDestino(null);
    }
  }

  return (
    <AdminLayout>
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Gestión de Usuarios</h1>
        </div>
        <div>
          <Link className="btn-aeteme-primary text-label-lg" to="/registro">
            <span className="material-symbols-outlined" aria-hidden="true">
              person_add
            </span>
            <span>Registrar usuario</span>
          </Link>
        </div>
      </div>

      <section aria-labelledby="tituloTablaUsuarios">
        <h2 className="visually-hidden" id="tituloTablaUsuarios">
          Listado de usuarios administrativos
        </h2>

        <div className="panel-toolbar">
          <div className="search-field">
            <span className="material-symbols-outlined" aria-hidden="true">
              search
            </span>
            <label className="visually-hidden" htmlFor="buscadorUsuarios">
              Buscar usuarios por nombre o correo
            </label>
            <input
              className="search-input"
              type="search"
              id="buscadorUsuarios"
              placeholder="Buscar por nombre o correo"
              autoComplete="off"
              value={termino}
              onChange={(evento) => setTermino(evento.target.value)}
            />
          </div>
        </div>

        <div className="panel-card">
          <div className="table-scroll">
            <table className="admin-table" aria-busy={estadoCarga === 'cargando'}>
              <caption className="visually-hidden">
                Cuentas administrativas registradas en AETEME
              </caption>
              <thead>
                <tr className="text-label-sm">
                  <th scope="col">Nombre</th>
                  <th scope="col">Correo</th>
                  <th scope="col" className="text-end">
                    Acciones
                  </th>
                </tr>
              </thead>
              <tbody>
                {estadoCarga === 'cargando' ? (
                  <tr>
                    <td
                      colSpan={3}
                      className="text-center text-body-sm text-on-surface-variant p-4"
                    >
                      <span role="status" aria-live="polite">
                        Cargando usuarios…
                      </span>
                    </td>
                  </tr>
                ) : estadoCarga === 'error' ? (
                  <tr>
                    <td
                      colSpan={3}
                      className="text-center text-body-sm text-on-surface-variant p-4"
                    >
                      <p className="mb-2" role="alert">
                        No se pudieron cargar los usuarios.
                      </p>
                      <button
                        type="button"
                        className="btn-aeteme-primary text-label-md"
                        onClick={reintentar}
                      >
                        Reintentar
                      </button>
                    </td>
                  </tr>
                ) : filtrados.length === 0 ? (
                  <tr>
                    <td
                      colSpan={3}
                      className="text-center text-body-sm text-on-surface-variant p-4"
                    >
                      {termino.trim()
                        ? 'Ningún usuario coincide con la búsqueda.'
                        : 'No hay usuarios registrados.'}
                    </td>
                  </tr>
                ) : (
                  filtrados.map((usuario) => (
                    <tr key={usuario.idUsuario} className="user-row">
                      <td>
                        <div className="user-cell">
                          <span className="user-avatar user-avatar--soft" aria-hidden="true">
                            {iniciales(usuario.nombre)}
                          </span>
                          <span className="user-name text-on-surface">{usuario.nombre}</span>
                        </div>
                      </td>
                      <td>
                        <a className="user-email text-body-md" href={`mailto:${usuario.correo}`}>
                          {usuario.correo}
                        </a>
                      </td>
                      <td className="text-end action-cell">
                        <button
                          type="button"
                          className="btn-icon-danger"
                          title={`Dar de baja a ${usuario.nombre}`}
                          aria-label={`Dar de baja a ${usuario.nombre}`}
                          onClick={() => setDestino(usuario)}
                        >
                          <span className="material-symbols-outlined" aria-hidden="true">
                            delete
                          </span>
                        </button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      </section>

      <ConfirmDialog
        open={destino !== null}
        title={`Dar de baja a ${destino?.nombre ?? ''}`}
        confirmLabel="Dar de baja"
        pending={bajaEnCurso}
        onConfirm={() => void confirmarBaja()}
        onClose={() => {
          if (!bajaEnCurso) setDestino(null);
        }}
      />

      <Toast
        message={toast?.message ?? null}
        icon={toast?.icon ?? 'check_circle'}
        onDismiss={() => setToast(null)}
      />
    </AdminLayout>
  );
}
