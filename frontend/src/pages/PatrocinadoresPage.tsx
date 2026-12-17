import { useState } from 'react';
import AdminLayout from '../layouts/AdminLayout';
import ConfirmDialog from '../components/ConfirmDialog';
import Toast from '../components/Toast';

const PATROCINADORES_INICIALES = [
  {
    id: '1',
    empresa: 'CoopeVictorias R.L.',
    contacto: 'Carlos Mora (Gerente Mercadeo)',
    categoria: 'Oro (Patrocinador Oficial)',
    vencimiento: '2027-06-30',
    estado: 'Activo',
    montoAporte: '$1,500 / año',
    logo: 'https://images.unsplash.com/photo-1560179707-f14e90ef3623?auto=format&fit=crop&w=150&q=80',
  },
  {
    id: '2',
    empresa: 'Deportes Puntarenas',
    contacto: 'María González',
    categoria: 'Plata (Equipamiento)',
    vencimiento: '2026-12-31',
    estado: 'Activo',
    montoAporte: 'Material Deportivo',
    logo: 'https://images.unsplash.com/photo-1540747913346-19e32dc3e97e?auto=format&fit=crop&w=600&q=80',
  },
  {
    id: '3',
    empresa: 'Supermercados Esparza',
    contacto: 'Roberto Solano',
    categoria: 'Bronce (Logística)',
    vencimiento: '2026-09-15',
    estado: 'Vencido',
    montoAporte: 'Hidratación y Frutas',
    logo: 'https://images.unsplash.com/photo-1572021335469-31706a17aaef?auto=format&fit=crop&w=150&q=80',
  },
];

/** Gestión de patrocinadores (/patrocinadores). */
export default function PatrocinadoresPage() {
  const [patrocinadores] = useState(PATROCINADORES_INICIALES);
  const [busqueda, setBusqueda] = useState('');
  const [modalAbierto, setModalAbierto] = useState(false);
  const [patrocinadorAEliminar, setPatrocinadorAEliminar] = useState<string | null>(null);
  const [toast, setToast] = useState<{ message: string; icon: string } | null>(null);

  const patrocinadoresFiltrados = patrocinadores.filter(
    (p) =>
      p.empresa.toLowerCase().includes(busqueda.toLowerCase()) ||
      p.contacto.toLowerCase().includes(busqueda.toLowerCase())
  );

  const guardarPatrocinadorSimulado = (e: React.FormEvent) => {
    e.preventDefault();
    setModalAbierto(false);
    setToast({
      message: 'Patrocinador registrado exitosamente',
      icon: 'check_circle',
    });
  };

  const confirmarDesactivacion = () => {
    setToast({
      message: 'Patrocinador desactivado',
      icon: 'visibility_off',
    });
    setPatrocinadorAEliminar(null);
  };

  return (
    <AdminLayout>
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Gestión de Patrocinadores</h1>
          <p className="page-subtitle text-body-md">
            Administración de alianzas estratégicas, convenios comerciales y patrocinadores oficiales de AETEME.
          </p>
        </div>
        <div>
          <button type="button" className="btn-aeteme-primary text-label-lg" onClick={() => setModalAbierto(true)}>
            <span className="material-symbols-outlined" aria-hidden="true">
              add
            </span>
            <span>Nuevo Patrocinador</span>
          </button>
        </div>
      </div>

      <section className="stat-grid" aria-label="Resumen de patrocinadores">
        <div className="stat-card">
          <div>
            <span className="stat-label text-label-sm">Total Aliados</span>
            <span className="stat-value text-headline-xl">{patrocinadores.length}</span>
          </div>
          <span className="stat-icon stat-icon--public" aria-hidden="true">
            <span className="material-symbols-outlined">handshake</span>
          </span>
        </div>
        <div className="stat-card">
          <div>
            <span className="stat-label text-label-sm">Convenios Activos</span>
            <span className="stat-value text-headline-xl">2</span>
          </div>
          <span className="stat-icon stat-icon--programada" aria-hidden="true">
            <span className="material-symbols-outlined">verified</span>
          </span>
        </div>
        <div className="stat-card">
          <div>
            <span className="stat-label text-label-sm">Por Renovar / Vencidos</span>
            <span className="stat-value text-headline-xl">1</span>
          </div>
          <span className="stat-icon stat-icon--archivada" aria-hidden="true">
            <span className="material-symbols-outlined">pending_actions</span>
          </span>
        </div>
      </section>

      <section>
        <div className="panel-toolbar noticias-toolbar">
          <div className="search-field">
            <span className="material-symbols-outlined" aria-hidden="true">
              search
            </span>
            <input
              className="search-input"
              type="search"
              placeholder="Buscar por empresa o contacto..."
              value={busqueda}
              onChange={(e) => setBusqueda(e.target.value)}
            />
          </div>
        </div>

        <div className="panel-card">
          <div className="table-scroll">
            <table className="admin-table">
              <thead>
                <tr className="text-label-sm">
                  <th scope="col">Patrocinador</th>
                  <th scope="col">Contacto Directo</th>
                  <th scope="col">Nivel de Patrocinio</th>
                  <th scope="col">Tipo de Aporte</th>
                  <th scope="col">Estado</th>
                  <th scope="col" className="text-end">
                    Acciones
                  </th>
                </tr>
              </thead>
              <tbody>
                {patrocinadoresFiltrados.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="text-center text-body-sm text-on-surface-variant p-4">
                      No se encontraron patrocinadores.
                    </td>
                  </tr>
                ) : (
                  patrocinadoresFiltrados.map((p) => (
                    <tr key={p.id}>
                      <td>
                        <div className="noticia-cell">
                          <img
                            src={p.logo}
                            alt={p.empresa}
                            style={{ width: '40px', height: '40px', borderRadius: '6px', objectFit: 'cover' }}
                          />
                          <div className="noticia-text">
                            <span className="noticia-title">{p.empresa}</span>
                            <span className="noticia-excerpt text-body-sm">Vence: {p.vencimiento}</span>
                          </div>
                        </div>
                      </td>
                      <td className="text-body-md">{p.contacto}</td>
                      <td>
                        <span className="category-pill text-label-sm">{p.categoria}</span>
                      </td>
                      <td className="text-body-md">{p.montoAporte}</td>
                      <td>
                        <span
                          className={
                            p.estado === 'Activo'
                              ? 'chip-estado chip-estado--publicada'
                              : 'chip-estado chip-estado--archivada'
                          }
                        >
                          {p.estado}
                        </span>
                      </td>
                      <td className="text-end">
                        <div className="row-actions">
                          <button
                            type="button"
                            className="btn-icon-aeteme"
                            title="Editar Patrocinador"
                            onClick={() => setModalAbierto(true)}
                          >
                            <span className="material-symbols-outlined" aria-hidden="true">
                              edit
                            </span>
                          </button>
                          <button
                            type="button"
                            className="btn-icon-danger"
                            title="Desactivar Convenio"
                            onClick={() => setPatrocinadorAEliminar(p.id)}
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

      {modalAbierto && (
        <div className="modal-backdrop">
          <div className="modal-content panel-card p-4" style={{ maxWidth: '500px', margin: '2rem auto' }}>
            <h2 className="text-headline-sm mb-3">Registrar Nuevo Patrocinador</h2>
            <form onSubmit={guardarPatrocinadorSimulado}>
              <div className="mb-3">
                <label className="text-label-sm block mb-1">Nombre de la Empresa</label>
                <input type="text" className="search-input w-full" placeholder="Ej. CoopeVictorias R.L." required />
              </div>
              <div className="mb-3">
                <label className="text-label-sm block mb-1">Contacto Directo</label>
                <input type="text" className="search-input w-full" placeholder="Ej. Carlos Mora" required />
              </div>
              <div className="grid grid-cols-2 gap-2 mb-3">
                <div>
                  <label className="text-label-sm block mb-1">Categoría</label>
                  <select className="filter-control w-full">
                    <option value="Oro">Oro (Patrocinador Oficial)</option>
                    <option value="Plata">Plata (Equipamiento)</option>
                    <option value="Bronce">Bronce (Logística)</option>
                  </select>
                </div>
                <div>
                  <label className="text-label-sm block mb-1">Fecha Vencimiento</label>
                  <input type="date" className="filter-control w-full" required />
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
                  Guardar Patrocinador
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      <ConfirmDialog
        open={patrocinadorAEliminar !== null}
        title="Desactivar Patrocinador"
        description="El convenio dejará de ser visible en el portal público de la asociación."
        confirmLabel="Desactivar"
        note="Eliminación lógica del sistema."
        confirmIcon="visibility_off"
        onConfirm={confirmarDesactivacion}
        onClose={() => setPatrocinadorAEliminar(null)}
      />

      <Toast message={toast?.message ?? null} icon={toast?.icon} onDismiss={() => setToast(null)} />
    </AdminLayout>
  );
}