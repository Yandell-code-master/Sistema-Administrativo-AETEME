import { useState } from 'react';
import AdminLayout from '../layouts/AdminLayout';
import ConfirmDialog from '../components/ConfirmDialog';
import Toast from '../components/Toast';

// Datos ficticios para maquetar visualmente la gestión de eventos
const EVENTOS_INICIALES = [
  {
    id: '1',
    nombre: 'Torneo Abierto de Tenis de Mesa Esparza 2026',
    fecha: '2026-12-15',
    hora: '09:00 AM',
    lugar: 'Gimnasio Municipal de Esparza',
    categoria: 'Torneo Oficial',
    estado: 'Proximo',
    cupo: 32,
    activa: true,
  },
  {
    id: '2',
    nombre: 'Taller Intensivo de Servicio y Recepción',
    fecha: '2026-12-20',
    hora: '02:00 PM',
    lugar: 'Sede AETEME - Esparza',
    categoria: 'Capacitacion',
    estado: 'Proximo',
    cupo: 15,
    activa: true,
  },
  {
    id: '3',
    nombre: 'Exhibición Juvenil Cantonal',
    fecha: '2026-11-10',
    hora: '10:00 AM',
    lugar: 'Polideportivo de Puntarenas',
    categoria: 'Exhibicion',
    estado: 'Finalizado',
    cupo: 20,
    activa: true,
  },
];

/** Gestión de eventos (/eventos). */
export default function EventosPage() {
  const [eventos] = useState(EVENTOS_INICIALES);
  const [busqueda, setBusqueda] = useState('');
  const [modalAbierto, setModalAbierto] = useState(false);
  const [eventoAEliminar, setEventoAEliminar] = useState<string | null>(null);
  const [toast, setToast] = useState<{ message: string; icon: string } | null>(null);

  // Filtro visual por nombre o lugar
  const eventosFiltrados = eventos.filter(
    (ev) =>
      ev.nombre.toLowerCase().includes(busqueda.toLowerCase()) ||
      ev.lugar.toLowerCase().includes(busqueda.toLowerCase())
  );

  const abrirCrearModal = () => {
    setModalAbierto(true);
  };

  const guardarEventoSimulado = (e: React.FormEvent) => {
    e.preventDefault();
    setModalAbierto(false);
    setToast({
      message: 'Evento guardado exitosamente (Simulación visual)',
      icon: 'check_circle',
    });
  };

  const confirmarDesactivacion = () => {
    setToast({
      message: 'Evento retirado del sistema',
      icon: 'visibility_off',
    });
    setEventoAEliminar(null);
  };

  return (
    <AdminLayout>
      {/* Encabezado Principal */}
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Gestión de Eventos</h1>
          <p className="page-subtitle text-body-md">
            Programación, organización y control de torneos, talleres y actividades oficiales de la Asociación Esparzana de Tenis de Mesa.
          </p>
        </div>
        <div>
          <button type="button" className="btn-aeteme-primary text-label-lg" onClick={abrirCrearModal}>
            <span className="material-symbols-outlined" aria-hidden="true">
              add
            </span>
            <span>Nuevo evento</span>
          </button>
        </div>
      </div>

      {/* Tarjetas de Resumen KPI */}
      <section className="stat-grid" aria-label="Resumen de eventos">
        <div className="stat-card">
          <div>
            <span className="stat-label text-label-sm">Total Eventos</span>
            <span className="stat-value text-headline-xl">{eventos.length}</span>
          </div>
          <span className="stat-icon stat-icon--public" aria-hidden="true">
            <span className="material-symbols-outlined">event</span>
          </span>
        </div>
        <div className="stat-card">
          <div>
            <span className="stat-label text-label-sm">Próximos Torneos</span>
            <span className="stat-value text-headline-xl">2</span>
          </div>
          <span className="stat-icon stat-icon--programada" aria-hidden="true">
            <span className="material-symbols-outlined">emoji_events</span>
          </span>
        </div>
        <div className="stat-card">
          <div>
            <span className="stat-label text-label-sm">Finalizados</span>
            <span className="stat-value text-headline-xl">1</span>
          </div>
          <span className="stat-icon stat-icon--archivada" aria-hidden="true">
            <span className="material-symbols-outlined">task_alt</span>
          </span>
        </div>
      </section>

      {/* Toolbar con Buscador y Filtros */}
      <section>
        <div className="panel-toolbar noticias-toolbar">
          <div className="search-field">
            <span className="material-symbols-outlined" aria-hidden="true">
              search
            </span>
            <input
              className="search-input"
              type="search"
              placeholder="Buscar evento por título o lugar..."
              value={busqueda}
              onChange={(e) => setBusqueda(e.target.value)}
            />
          </div>
        </div>

        {/* Tabla de Eventos */}
        <div className="panel-card">
          <div className="table-scroll">
            <table className="admin-table">
              <thead>
                <tr className="text-label-sm">
                  <th scope="col">Evento</th>
                  <th scope="col">Fecha / Hora</th>
                  <th scope="col">Lugar</th>
                  <th scope="col">Categoría</th>
                  <th scope="col">Estado</th>
                  <th scope="col" className="text-end">
                    Acciones
                  </th>
                </tr>
              </thead>
              <tbody>
                {eventosFiltrados.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="text-center text-body-sm text-on-surface-variant p-4">
                      No se encontraron eventos que coincidan con la búsqueda.
                    </td>
                  </tr>
                ) : (
                  eventosFiltrados.map((ev) => (
                    <tr key={ev.id}>
                      <td>
                        <div className="noticia-cell">
                          <span className="noticia-thumb" aria-hidden="true">
                            <span className="material-symbols-outlined">event_available</span>
                          </span>
                          <div className="noticia-text">
                            <span className="noticia-title">{ev.nombre}</span>
                            <span className="noticia-excerpt text-body-sm">Cupo máximo: {ev.cupo} participantes</span>
                          </div>
                        </div>
                      </td>
                      <td className="text-body-md">
                        {ev.fecha} <br />
                        <small className="text-on-surface-variant">{ev.hora}</small>
                      </td>
                      <td className="text-body-md">{ev.lugar}</td>
                      <td>
                        <span className="category-pill text-label-sm">{ev.categoria}</span>
                      </td>
                      <td>
                        <span
                          className={`chip-estado ${
                            ev.estado === 'Proximo' ? 'chip-estado--publicada' : 'chip-estado--archivada'
                          }`}
                        >
                          {ev.estado}
                        </span>
                      </td>
                      <td className="text-end">
                        <div className="row-actions">
                          <button
                            type="button"
                            className="btn-icon-aeteme"
                            title="Editar Evento"
                            onClick={() => abrirCrearModal()}
                          >
                            <span className="material-symbols-outlined" aria-hidden="true">
                              edit
                            </span>
                          </button>
                          <button
                            type="button"
                            className="btn-icon-danger"
                            title="Desactivar Evento"
                            onClick={() => setEventoAEliminar(ev.id)}
                          >
                            <span className="material-symbols-outlined" aria-hidden="true">
                              visibility_off
                            </span>
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      </section>

      {/* Modal / Formulario Flotante de Simulación (Crear/Editar) */}
      {modalAbierto && (
        <div className="modal-backdrop">
          <div className="modal-content panel-card p-4" style={{ maxWidth: '500px', margin: '2rem auto' }}>
            <h2 className="text-headline-sm mb-3">Registrar Nuevo Evento</h2>
            <form onSubmit={guardarEventoSimulado}>
              <div className="mb-3">
                <label className="text-label-sm block mb-1">Nombre del Evento</label>
                <input type="text" className="search-input w-full" placeholder="Ej. Torneo Navideño 2026" required />
              </div>
              <div className="mb-3">
                <label className="text-label-sm block mb-1">Lugar / Sede</label>
                <input type="text" className="search-input w-full" placeholder="Ej. Gimnasio de Esparza" required />
              </div>
              <div className="grid grid-cols-2 gap-2 mb-3">
                <div>
                  <label className="text-label-sm block mb-1">Fecha</label>
                  <input type="date" className="filter-control w-full" required />
                </div>
                <div>
                  <label className="text-label-sm block mb-1">Hora</label>
                  <input type="time" className="filter-control w-full" required />
                </div>
              </div>
              <div className="flex justify-end gap-2 mt-4">
                <button
                  type="button"
                  className="btn-aeteme-secondary text-label-md"
                  onClick={() => setModalAbierto(false)}
                >
                  Cancelar
                </button>
                <button type="submit" className="btn-aeteme-primary text-label-md">
                  Guardar Evento
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Diálogo de Confirmación para Desactivar */}
      <ConfirmDialog
        open={eventoAEliminar !== null}
        title="Desactivar Evento"
        description="El evento se retirará de la cartelera pública. El registro se conserva en la base de datos."
        confirmLabel="Desactivar"
        note="Eliminación lógica del sistema."
        confirmIcon="visibility_off"
        onConfirm={confirmarDesactivacion}
        onClose={() => setEventoAEliminar(null)}
      />

      {/* Componente Toast para Notificaciones Visuales */}
      <Toast message={toast?.message ?? null} icon={toast?.icon} onDismiss={() => setToast(null)} />
    </AdminLayout>
  );
}