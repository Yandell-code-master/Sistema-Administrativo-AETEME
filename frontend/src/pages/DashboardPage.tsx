import { useEffect, useState } from 'react';
import AdminLayout from '../layouts/AdminLayout';
import { useSesion } from '../auth/sesion';
import { esSuperAdministrador } from '../lib/roles';
import { apiFetch } from '../lib/api';
import { obtenerResumenNoticias } from '../lib/noticiasAdmin';

/* Umbral de «convenio próximo a vencer» (RF-SP-01.01.05). Los documentos no fijan el
   valor; se acordó 30 días. Se aplicará cuando exista el módulo de patrocinadores. */
const DIAS_AVISO_CONVENIO = 30;

type EstadoCarga = 'cargando' | 'listo' | 'error';
type TonoResumen = 'primary' | 'secondary' | 'tertiary' | 'warning' | 'error';

interface TarjetaResumen {
  etiqueta: string;
  valor: number;
  nota: string;
  icono: string;
  tono: TonoResumen;
}

/* Tarjetas de la Tabla 23 de Diseño.docx. Eventos y patrocinadores todavía no tienen
   módulo, así que sus conteos quedan en 0 hasta que existan sus endpoints. */
function construirTarjetas(noticiasPublicadas: number): TarjetaResumen[] {
  return [
    {
      etiqueta: 'Noticias publicadas',
      valor: noticiasPublicadas,
      nota: 'Visibles en el portal',
      icono: 'newspaper',
      tono: 'tertiary',
    },
    {
      etiqueta: 'Eventos próximos',
      valor: 0,
      nota: 'Módulo pendiente',
      icono: 'event',
      tono: 'secondary',
    },
    {
      etiqueta: 'Eventos privados',
      valor: 0,
      nota: 'Módulo pendiente',
      icono: 'lock',
      tono: 'warning',
    },
    {
      etiqueta: 'Patrocinadores activos',
      valor: 0,
      nota: 'Módulo pendiente',
      icono: 'handshake',
      tono: 'primary',
    },
    {
      etiqueta: 'Convenios por vencer',
      valor: 0,
      nota: 'Módulo pendiente',
      icono: 'event_busy',
      tono: 'error',
    },
  ];
}

function EstadoVacio({ icono, mensaje }: { icono: string; mensaje: string }) {
  return (
    <div className="dashboard-empty">
      <span className="material-symbols-outlined" aria-hidden="true">
        {icono}
      </span>
      <p className="text-body-sm mb-0">{mensaje}</p>
    </div>
  );
}

/* Dashboard operativo — pantalla principal del sistema (Diseño.docx, Tabla 23).
   Exclusivo de Administradores y SuperAdministradores; este último ve además la
   cantidad de administradores. */
export default function DashboardPage() {
  const { usuario } = useSesion();
  const puedeGestionarUsuarios = esSuperAdministrador(usuario?.rol);

  const [estadoAdministradores, setEstadoAdministradores] = useState<EstadoCarga>('cargando');
  const [totalAdministradores, setTotalAdministradores] = useState(0);
  const [intento, setIntento] = useState(0);
  const [noticiasPublicadas, setNoticiasPublicadas] = useState(0);

  useEffect(() => {
    if (!puedeGestionarUsuarios) return;

    let activo = true;

    async function cargarAdministradores() {
      try {
        const response = await apiFetch('/api/usuarios');
        if (!activo) return;

        if (!response.ok) {
          setEstadoAdministradores('error');
          return;
        }

        const datos: unknown = await response.json();
        if (!activo) return;

        if (!Array.isArray(datos)) {
          setEstadoAdministradores('error');
          return;
        }

        setTotalAdministradores(datos.length);
        setEstadoAdministradores('listo');
      } catch {
        if (activo) setEstadoAdministradores('error');
      }
    }

    void cargarAdministradores();
    return () => {
      activo = false;
    };
  }, [puedeGestionarUsuarios, intento]);

  useEffect(() => {
    let activo = true;
    async function cargarResumenNoticias() {
      try {
        const resumen = await obtenerResumenNoticias();
        if (activo) setNoticiasPublicadas(resumen.publicadas);
      } catch {
        // El dashboard se mantiene usable aunque falle el resumen de noticias.
      }
    }
    void cargarResumenNoticias();
    return () => {
      activo = false;
    };
  }, []);

  const tarjetas = construirTarjetas(noticiasPublicadas);

  function reintentarAdministradores() {
    setEstadoAdministradores('cargando');
    setIntento((valor) => valor + 1);
  }

  return (
    <AdminLayout>
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Dashboard</h1>
        </div>
      </div>

      <section className="stat-grid" aria-label="Resumen general del sistema">
        {tarjetas.map((tarjeta) => (
          <div className="stat-card dashboard-stat" key={tarjeta.etiqueta}>
            <div>
              <span className="stat-label text-label-sm">{tarjeta.etiqueta}</span>
              <span className="stat-value text-headline-xl">{tarjeta.valor}</span>
              <span className="dashboard-stat-note text-label-sm">{tarjeta.nota}</span>
            </div>
            <span className={`stat-icon dashboard-stat-icon--${tarjeta.tono}`} aria-hidden="true">
              <span className="material-symbols-outlined">{tarjeta.icono}</span>
            </span>
          </div>
        ))}

        {puedeGestionarUsuarios ? (
          <div className="stat-card dashboard-stat">
            <div>
              <span className="stat-label text-label-sm">Administradores</span>
              <span className="stat-value text-headline-xl" aria-live="polite">
                {estadoAdministradores === 'cargando'
                  ? '…'
                  : estadoAdministradores === 'error'
                    ? '—'
                    : totalAdministradores}
              </span>
              {estadoAdministradores === 'error' ? (
                <button
                  type="button"
                  className="dashboard-stat-retry text-label-sm"
                  onClick={reintentarAdministradores}
                >
                  Reintentar
                </button>
              ) : (
                <span className="dashboard-stat-note text-label-sm">Cuentas activas</span>
              )}
            </div>
            <span className="stat-icon dashboard-stat-icon--secondary" aria-hidden="true">
              <span className="material-symbols-outlined">group</span>
            </span>
          </div>
        ) : null}
      </section>

      <div className="dashboard-grid">
        <section className="panel-card dashboard-panel" aria-labelledby="tituloProximosEventos">
          <div className="dashboard-panel-head">
            <div>
              <h2 className="text-headline-sm text-on-surface" id="tituloProximosEventos">
                Próximos Torneos y Encuentros Oficiales
              </h2>
              <p className="text-body-sm text-on-surface-variant mb-0">
                Agenda deportiva de la asociación.
              </p>
            </div>
            <button
              type="button"
              className="dashboard-text-link text-label-md"
              disabled
              title="Disponible próximamente"
            >
              Ver calendario completo
            </button>
          </div>
          <EstadoVacio
            icono="event"
            mensaje="Sin eventos programados. El módulo de eventos estará disponible próximamente."
          />
        </section>

        <section className="panel-card dashboard-panel" aria-labelledby="tituloConvenios">
          <div className="dashboard-panel-head">
            <div>
              <h2 className="text-headline-sm text-on-surface" id="tituloConvenios">
                Convenios Críticos
              </h2>
              <p className="text-body-sm text-on-surface-variant mb-0">
                Renovaciones en los próximos {DIAS_AVISO_CONVENIO} días.
              </p>
            </div>
          </div>
          <EstadoVacio
            icono="handshake"
            mensaje="Sin convenios próximos a vencer. El módulo de patrocinadores estará disponible próximamente."
          />
        </section>
      </div>
    </AdminLayout>
  );
}
