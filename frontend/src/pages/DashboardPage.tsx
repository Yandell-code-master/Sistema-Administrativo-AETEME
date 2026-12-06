import AdminLayout from '../layouts/AdminLayout';

export default function DashboardPage() {
  return (
    <AdminLayout>
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Dashboard</h1>
          <p className="text-body-md text-on-surface-variant mb-0">
            Resumen operativo de la asociación. El contenido de este panel se habilitará en una
            próxima entrega.
          </p>
        </div>
      </div>

      <section className="content-surface" aria-label="Estado del panel">
        <div className="p-4 p-md-5 text-center">
          <span className="material-symbols-outlined text-primary mb-3" aria-hidden="true" style={{ fontSize: '2.5rem' }}>
            dashboard
          </span>
          <h2 className="text-headline-sm text-on-surface mb-2">Panel en construcción</h2>
          <p className="text-body-md text-on-surface-variant mb-0">
            Aquí se mostrarán las tarjetas de resumen y accesos rápidos definidos para el tablero
            administrativo.
          </p>
        </div>
      </section>
    </AdminLayout>
  );
}
