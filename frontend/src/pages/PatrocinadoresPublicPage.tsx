import { useState } from 'react';

interface PatrocinadorPublico {
  id: string;
  empresa: string;
  categoria: string;
  descripcion: string;
  logo: string;
  sitioWeb: string;
}

const PATROCINADORES: PatrocinadorPublico[] = [
  {
    id: '1',
    empresa: 'CoopeVictorias R.L.',
    categoria: 'Patrocinador Oficial',
    descripcion:
      'Aliado estratégico principal en el desarrollo del tenis de mesa cantonal, financiamiento de torneos regionales y apoyo integral a selecciones competitivas.',
    logo: 'https://images.unsplash.com/photo-1560179707-f14e90ef3623?auto=format&fit=crop&w=600&q=80',
    sitioWeb: 'https://coopevictorias.cr',
  },
  {
    id: '2',
    empresa: 'Deportes Puntarenas',
    categoria: 'Equipamiento',
    descripcion:
      'Proveedor oficial de indumentaria deportiva, mesas de alta competencia, mallas y material técnico certificado para los entrenamientos de AETEME.',
    logo: 'https://images.unsplash.com/photo-1540747913346-19e32dc3e97e?auto=format&fit=crop&w=600&q=80',
    sitioWeb: 'https://deportespuntarenas.com',
  },
  {
    id: '3',
    empresa: 'Supermercados Esparza',
    categoria: 'Logística',
    descripcion:
      'Colaborador constante en la logística de eventos, garantizando puntos de hidratación y frutas para todos los atletas en jornadas de competición.',
    logo: 'https://images.unsplash.com/photo-1572021335469-31706a17aaef?auto=format&fit=crop&w=600&q=80',
    sitioWeb: '',
  },
];

/** Patrocinadores visibles para el público (/patrocinadores-publico). */
export default function PatrocinadoresPublicPage() {
  const [filtro, setFiltro] = useState<string>('Todos');

  const patrocinadoresFiltrados =
    filtro === 'Todos'
      ? PATROCINADORES
      : PATROCINADORES.filter((item) => item.categoria.includes(filtro));

  return (
    <div style={{ minHeight: '100vh', backgroundColor: '#F1F5F9', paddingBottom: '4rem', fontFamily: 'system-ui, sans-serif' }}>
      {/* Encabezado */}
      <header
        style={{
          backgroundColor: '#0F4C81',
          color: '#FFFFFF',
          padding: '3.5rem 1.5rem',
          textAlign: 'center',
          boxShadow: '0 4px 6px -1px rgba(0,0,0,0.1)',
        }}
      >
        <h1 style={{ fontSize: '2.25rem', fontWeight: 800, marginBottom: '0.75rem', letterSpacing: '-0.025em' }}>
          Nuestros Patrocinadores y Aliados
        </h1>
        <p style={{ maxWidth: '650px', margin: '0 auto', fontSize: '1.05rem', opacity: 0.9, lineHeight: 1.6 }}>
          Gracias al valioso apoyo de estas empresas e instituciones, AETEME continúa impulsando el tenis de mesa en nuestra comunidad.
        </p>
      </header>

      <main style={{ maxWidth: '1140px', margin: '0 auto', padding: '2.5rem 1.5rem' }}>
        {/* Filtros */}
        <div style={{ display: 'flex', justifyContent: 'center', gap: '0.5rem', marginBottom: '2.5rem', flexWrap: 'wrap' }}>
          {['Todos', 'Patrocinador Oficial', 'Equipamiento', 'Logística'].map((cat) => {
            const esSeleccionado = filtro === cat;
            return (
              <button
                key={cat}
                type="button"
                onClick={() => setFiltro(cat)}
                style={{
                  padding: '0.5rem 1.25rem',
                  borderRadius: '20px',
                  border: 'none',
                  fontWeight: 600,
                  fontSize: '0.875rem',
                  cursor: 'pointer',
                  backgroundColor: esSeleccionado ? '#0F4C81' : '#E2E8F0',
                  color: esSeleccionado ? '#FFFFFF' : '#475569',
                  transition: 'all 0.2s',
                }}
              >
                {cat}
              </button>
            );
          })}
        </div>

        {/* Tarjetas en Cuadrícula (Misma maquetación limpia que Eventos) */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: '2rem' }}>
          {patrocinadoresFiltrados.map((item) => (
            <article
              key={item.id}
              style={{
                backgroundColor: '#FFFFFF',
                borderRadius: '12px',
                overflow: 'hidden',
                boxShadow: '0 4px 12px rgba(0,0,0,0.06)',
                border: '1px solid #E2E8F0',
                display: 'flex',
                flexDirection: 'column',
              }}
            >
              <div style={{ height: '180px', width: '100%', overflow: 'hidden', backgroundColor: '#E2E8F0' }}>
                <img
                  src={item.logo}
                  alt={item.empresa}
                  style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                />
              </div>

              <div style={{ padding: '1.5rem', display: 'flex', flexDirection: 'column', flexGrow: 1 }}>
                <span
                  style={{
                    fontSize: '0.75rem',
                    color: '#0F4C81',
                    fontWeight: 700,
                    textTransform: 'uppercase',
                    letterSpacing: '0.05em',
                    marginBottom: '0.4rem',
                  }}
                >
                  {item.categoria}
                </span>

                <h2 style={{ fontSize: '1.25rem', fontWeight: 700, color: '#0F172A', marginBottom: '0.75rem', margin: '0 0 0.75rem 0' }}>
                  {item.empresa}
                </h2>

                <p style={{ fontSize: '0.875rem', color: '#64748B', lineHeight: 1.5, flexGrow: 1, marginBottom: '1.25rem' }}>
                  {item.descripcion}
                </p>

                {item.sitioWeb ? (
                  <a
                    href={item.sitioWeb}
                    target="_blank"
                    rel="noreferrer"
                    style={{
                      display: 'inline-flex',
                      alignItems: 'center',
                      gap: '0.4rem',
                      color: '#0F4C81',
                      fontWeight: 600,
                      fontSize: '0.875rem',
                      textDecoration: 'none',
                      marginTop: 'auto',
                    }}
                  >
                    <span>Visitar sitio web</span>
                    <span className="material-symbols-outlined" style={{ fontSize: '16px' }}>
                      open_in_new
                    </span>
                  </a>
                ) : null}
              </div>
            </article>
          ))}
        </div>
      </main>
    </div>
  );
}