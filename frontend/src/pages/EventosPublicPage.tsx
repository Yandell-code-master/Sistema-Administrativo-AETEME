import { useState } from 'react';

// Datos ficticios para los eventos públicos del portal
const EVENTOS_PUBLICOS = [
  {
    id: '1',
    titulo: 'Torneo Abierto de Tenis de Mesa Esparza 2026',
    fecha: '15 de Diciembre, 2026',
    hora: '09:00 AM',
    lugar: 'Gimnasio Municipal de Esparza',
    categoria: 'Torneo Oficial',
    descripcion: 'Gran torneo abierto cantonal para categorías juvenil y mayor. Habrá premiación para los primeros 3 lugares.',
    imagen: 'https://images.unsplash.com/photo-1534158914592-062992fbe900?auto=format&fit=crop&w=600&q=80',
    estado: 'Inscripciones Abiertas',
  },
  {
    id: '2',
    titulo: 'Taller Intensivo de Servicio y Recepción',
    fecha: '20 de Diciembre, 2026',
    hora: '02:00 PM',
    lugar: 'Sede AETEME - Esparza',
    categoria: 'Capacitación',
    descripcion: 'Clase magistral técnica enfocada en perfeccionar la rotación y el control del saque y la devolución.',
    imagen: 'https://images.unsplash.com/photo-1534158914592-062992fbe900?auto=format&fit=crop&w=600&q=80',
    estado: 'Inscripciones Abiertas',
  },
  {
    id: '3',
    titulo: 'Exhibición Juvenil Cantonal',
    fecha: '10 de Noviembre, 2026',
    hora: '10:00 AM',
    lugar: 'Polideportivo de Puntarenas',
    categoria: 'Exhibición',
    descripcion: 'Jornada de exhibición con los atletas más destacados de la academia juvenil de AETEME.',
    imagen: 'https://images.unsplash.com/photo-1511067007398-7e4b90cfa4bc?auto=format&fit=crop&w=600&q=80',
    estado: 'Finalizado',
  },
];

/** Eventos visibles para el público (/eventos-publico). */
export default function EventosPublicPage() {
  const [filtroCategoria, setFiltroCategoria] = useState('Todas');

  const eventosFiltrados =
    filtroCategoria === 'Todas'
      ? EVENTOS_PUBLICOS
      : EVENTOS_PUBLICOS.filter((e) => e.categoria === filtroCategoria);

  return (
    <div className="public-layout" style={{ minHeight: '100vh', backgroundColor: '#F8FAFC', paddingBottom: '4rem' }}>
      {/* Encabezado Público */}
      <header style={{ backgroundColor: '#0F4C81', color: '#FFFFFF', padding: '3rem 1.5rem', textAlign: 'center' }}>
        <h1 style={{ fontSize: '2.25rem', fontWeight: 'bold', marginBottom: '0.75rem' }}>
          Próximos Eventos y Torneos
        </h1>
        <p style={{ maxWidth: '650px', margin: '0 auto', fontSize: '1.1rem', opacity: 0.9 }}>
          Descubrí las próximas actividades, torneos oficiales y talleres organizados por la Asociación Esparzana de Tenis de Mesa (AETEME).
        </p>
      </header>

      <main style={{ maxWidth: '1200px', margin: '0 auto', padding: '2rem 1.5rem' }}>
        {/* Barra de Filtros Visuales */}
        <div style={{ display: 'flex', justifyContent: 'center', gap: '0.75rem', marginBottom: '2.5rem', flexWrap: 'wrap' }}>
          {['Todas', 'Torneo Oficial', 'Capacitación', 'Exhibición'].map((cat) => (
            <button
              key={cat}
              type="button"
              onClick={() => setFiltroCategoria(cat)}
              style={{
                padding: '0.5rem 1.25rem',
                borderRadius: '9999px',
                border: 'none',
                fontWeight: 600,
                fontSize: '0.9rem',
                cursor: 'pointer',
                backgroundColor: filtroCategoria === cat ? '#0F4C81' : '#E2E8F0',
                color: filtroCategoria === cat ? '#FFFFFF' : '#475569',
                transition: 'all 0.2s',
              }}
            >
              {cat}
            </button>
          ))}
        </div>

        {/* Mosaico/Tarjetas de Eventos */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(320px, 1fr))', gap: '2rem' }}>
          {eventosFiltrados.map((ev) => (
            <article
              key={ev.id}
              style={{
                backgroundColor: '#FFFFFF',
                borderRadius: '12px',
                overflow: 'hidden',
                boxShadow: '0 4px 6px -1px rgba(0,0,0,0.1)',
                display: 'flex',
                flexDirection: 'column',
              }}
            >
              {/* Imagen del Evento */}
              <div style={{ position: 'relative', height: '180px' }}>
                <img src={ev.imagen} alt={ev.titulo} style={{ width: '100%', height: '100%', objectFit: 'cover' }} />
                <span
                  style={{
                    position: 'absolute',
                    top: '12px',
                    right: '12px',
                    padding: '4px 12px',
                    borderRadius: '20px',
                    fontSize: '0.75rem',
                    fontWeight: 700,
                    backgroundColor: ev.estado === 'Inscripciones Abiertas' ? '#10B981' : '#64748B',
                    color: '#FFFFFF',
                  }}
                >
                  {ev.estado}
                </span>
              </div>

              {/* Contenido de la Tarjeta */}
              <div style={{ padding: '1.5rem', display: 'flex', flexDirection: 'column', flexGrow: 1 }}>
                <span style={{ fontSize: '0.8rem', color: '#0F4C81', fontWeight: 700, textTransform: 'uppercase', marginBottom: '0.25rem' }}>
                  {ev.categoria}
                </span>
                <h2 style={{ fontSize: '1.25rem', fontWeight: 700, color: '#1E293B', marginBottom: '0.75rem', lineHeight: 1.3 }}>
                  {ev.titulo}
                </h2>
                <p style={{ fontSize: '0.9rem', color: '#64748B', marginBottom: '1.25rem', flexGrow: 1 }}>
                  {ev.descripcion}
                </p>

                {/* Info de Fecha y Lugar */}
                <div style={{ borderTop: '1px solid #F1F5F9', paddingTop: '1rem', marginTop: 'auto' }}>
                  <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', fontSize: '0.85rem', color: '#475569', marginBottom: '0.4rem' }}>
                    <span className="material-symbols-outlined" style={{ fontSize: '18px', color: '#0F4C81' }}>
                      calendar_month
                    </span>
                    <span>{ev.fecha} · {ev.hora}</span>
                  </div>
                  <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', fontSize: '0.85rem', color: '#475569' }}>
                    <span className="material-symbols-outlined" style={{ fontSize: '18px', color: '#0F4C81' }}>
                      location_on
                    </span>
                    <span>{ev.lugar}</span>
                  </div>
                </div>
              </div>
            </article>
          ))}
        </div>
      </main>
    </div>
  );
}