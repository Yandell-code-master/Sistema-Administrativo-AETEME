import { useCallback, useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import GlowingEffect from '../components/GlowingEffect';
import PortalNavbar from '../components/portal/PortalNavbar';
import PortalFooter from '../components/portal/PortalFooter';
import PaletaIcon from '../components/portal/PaletaIcon';
import { formatearFecha } from '../lib/noticias';
import { obtenerNoticiasPublicas } from '../lib/noticiasPublicas';
import type { NoticiaPublica } from '../lib/noticiasPublicas';
import {
  APLICACIONES,
  CIFRAS,
  EVENTOS_PUBLICOS,
  INFO_INSTITUCIONAL,
  PATROCINADORES,
  iniciales,
} from '../lib/portal';
import '../styles/home.css';

/* ============================================================
   Portal público · Página de inicio (landing)
   Secciones: hero, nosotros, misión/visión/valores/objetivos,
   próximo evento, últimas noticias, aplicaciones aliadas,
   patrocinadores y llamado a patrocinar.
   ============================================================ */

/* Reloj que avanza cada segundo, para la cuenta regresiva. */
function useAhora(intervaloMs = 1000): number {
  const [ahora, setAhora] = useState(() => Date.now());

  useEffect(() => {
    const id = window.setInterval(() => setAhora(Date.now()), intervaloMs);
    return () => window.clearInterval(id);
  }, [intervaloMs]);

  return ahora;
}

type EstadoCarga = 'cargando' | 'listo' | 'error';

/* Las 3 noticias más recientes del portal público (GET /api/publico/noticias).
   La API ya filtra las activas y publicadas y las ordena por fecha. */
function useUltimasNoticias() {
  const [estado, setEstado] = useState<EstadoCarga>('cargando');
  const [noticias, setNoticias] = useState<NoticiaPublica[]>([]);
  const [intento, setIntento] = useState(0);

  useEffect(() => {
    const controlador = new AbortController();

    obtenerNoticiasPublicas({ pagina: 1, porPagina: 3 }, controlador.signal)
      .then((pagina) => {
        setNoticias(pagina.items);
        setEstado('listo');
      })
      .catch(() => {
        // Al desmontar se cancela la petición: no es un error que deba mostrarse.
        if (!controlador.signal.aborted) {
          setEstado('error');
        }
      });

    return () => controlador.abort();
  }, [intento]);

  const reintentar = useCallback(() => {
    setEstado('cargando');
    setIntento((valor) => valor + 1);
  }, []);

  return { estado, noticias, reintentar };
}

interface EncabezadoSeccionProps {
  id: string;
  antetitulo: string;
  titulo: ReactNode;
  descripcion?: string;
  centrado?: boolean;
}

/* Título de sección con la rayita roja encima (estilo de la referencia). */
function EncabezadoSeccion({
  id,
  antetitulo,
  titulo,
  descripcion,
  centrado = true,
}: EncabezadoSeccionProps) {
  return (
    <header className={`home-heading${centrado ? ' home-heading--center' : ''}`}>
      <span className="home-heading__bar" aria-hidden="true" />
      <p className="home-heading__kicker">{antetitulo}</p>
      <h2 id={id} className="home-display home-heading__title">
        {titulo}
      </h2>
      {descripcion ? <p className="home-heading__lead">{descripcion}</p> : null}
    </header>
  );
}

/* Ícono de respaldo cuando la noticia no tiene imagen destacada. */
const ICONO_CATEGORIA: Record<string, string> = {
  Torneos: 'emoji_events',
  Comunicados: 'campaign',
  Resultados: 'scoreboard',
  Entrenamientos: 'fitness_center',
};

const FORMATO_DIA = new Intl.DateTimeFormat('es-CR', { day: '2-digit' });
const FORMATO_MES = new Intl.DateTimeFormat('es-CR', { month: 'short' });
const FORMATO_HORA = new Intl.DateTimeFormat('es-CR', { hour: 'numeric', minute: '2-digit' });
const FORMATO_FECHA_LARGA = new Intl.DateTimeFormat('es-CR', {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
});

const capitalizar = (texto: string) => texto.charAt(0).toUpperCase() + texto.slice(1);

function partesCuentaRegresiva(ms: number) {
  const total = Math.max(0, Math.floor(ms / 1000));
  return [
    { valor: Math.floor(total / 86400), etiqueta: 'Días' },
    { valor: Math.floor((total % 86400) / 3600), etiqueta: 'Horas' },
    { valor: Math.floor((total % 3600) / 60), etiqueta: 'Minutos' },
    { valor: total % 60, etiqueta: 'Segundos' },
  ];
}

export default function HomePage() {
  const ahora = useAhora();
  const { estado: estadoNoticias, noticias: ultimasNoticias, reintentar } = useUltimasNoticias();

  const proximosEventos = EVENTOS_PUBLICOS.filter(
    (evento) => new Date(evento.fecha).getTime() > ahora,
  ).sort((a, b) => new Date(a.fecha).getTime() - new Date(b.fecha).getTime());
  const proximo = proximosEventos[0];

  return (
    <div className="home-page">
      <a className="home-skip" href="#contenido">
        Saltar al contenido
      </a>
      <PortalNavbar />

      <main id="contenido">
        {/* ---------- Hero ---------- */}
        <section id="inicio" className="home-hero" aria-labelledby="titulo-hero">
          <div className="home-hero__mesa" aria-hidden="true">
            <span className="home-hero__red" />
          </div>
          <span className="home-hero__bola" aria-hidden="true" />

          <div className="container home-hero__content">
            <p className="home-hero__eyebrow">
              <span className="home-hero__dot" aria-hidden="true" />
              Esparza · Puntarenas · Costa Rica
            </p>
            <h1 id="titulo-hero" className="home-display home-hero__title">
              Asociación Esparzana <span className="home-text-primary">de Tenis de Mesa</span>
            </h1>
            <p className="home-hero__lead">
              Impulsamos el tenis de mesa en Esparza a través de la formación, la competencia y el
              trabajo en comunidad.
            </p>
            <div className="home-hero__actions">
              <a href="#eventos" className="home-btn home-btn--primary">
                Próximos eventos
              </a>
              <a href="#noticias" className="home-btn home-btn--ghost">
                <span className="material-symbols-outlined" aria-hidden="true">
                  newspaper
                </span>
                Últimas noticias
              </a>
            </div>
          </div>
        </section>

        {/* ---------- Nosotros ---------- */}
        <section
          id="nosotros"
          className="home-section home-section--light"
          aria-labelledby="titulo-nosotros"
        >
          <div className="container">
            <div className="row g-5 align-items-center">
              <div className="col-12 col-lg-6">
                <div className="home-about__visual" aria-hidden="true">
                  <PaletaIcon className="home-about__icon" />
                  <span className="home-about__tag">Desde Esparza para Costa Rica</span>
                </div>
              </div>
              <div className="col-12 col-lg-6">
                <EncabezadoSeccion
                  id="titulo-nosotros"
                  antetitulo="Quiénes somos"
                  titulo="Somos AETEME"
                  centrado={false}
                />
                <p className="home-text-lead">Juega, compite y crece con nosotros.</p>
                <p className="home-text">{INFO_INSTITUCIONAL.quienesSomos}</p>
                <dl className="home-stats">
                  {CIFRAS.map((cifra) => (
                    <div key={cifra.etiqueta} className="home-stats__item">
                      <dt>{cifra.etiqueta}</dt>
                      <dd className="home-display">{cifra.valor}</dd>
                    </div>
                  ))}
                </dl>
              </div>
            </div>
          </div>
        </section>

        {/* ---------- Misión, visión, valores y objetivos ---------- */}
        <section className="home-section home-section--dark" aria-labelledby="titulo-pilares">
          <div className="container">
            <EncabezadoSeccion
              id="titulo-pilares"
              antetitulo="Información institucional"
              titulo="Lo que nos mueve"
              descripcion="Nuestra razón de ser, hacia dónde vamos y los principios que guían cada entrenamiento y cada torneo."
            />
            <div className="row g-4">
              <div className="col-12 col-md-6 col-xl-3">
                <article className="home-pilar glow-host">
                  <GlowingEffect disabled={false} spread={40} proximity={48} borderWidth={2} />
                  <span className="material-symbols-outlined home-pilar__icon" aria-hidden="true">
                    flag
                  </span>
                  <h3 className="home-display home-pilar__title">Misión</h3>
                  <p>{INFO_INSTITUCIONAL.mision}</p>
                </article>
              </div>
              <div className="col-12 col-md-6 col-xl-3">
                <article className="home-pilar glow-host">
                  <GlowingEffect disabled={false} spread={40} proximity={48} borderWidth={2} />
                  <span className="material-symbols-outlined home-pilar__icon" aria-hidden="true">
                    visibility
                  </span>
                  <h3 className="home-display home-pilar__title">Visión</h3>
                  <p>{INFO_INSTITUCIONAL.vision}</p>
                </article>
              </div>
              <div className="col-12 col-md-6 col-xl-3">
                <article className="home-pilar glow-host">
                  <GlowingEffect disabled={false} spread={40} proximity={48} borderWidth={2} />
                  <span className="material-symbols-outlined home-pilar__icon" aria-hidden="true">
                    handshake
                  </span>
                  <h3 className="home-display home-pilar__title">Valores</h3>
                  <ul className="home-chips">
                    {INFO_INSTITUCIONAL.valores.map((valor) => (
                      <li key={valor}>{valor}</li>
                    ))}
                  </ul>
                </article>
              </div>
              <div className="col-12 col-md-6 col-xl-3">
                <article className="home-pilar glow-host">
                  <GlowingEffect disabled={false} spread={40} proximity={48} borderWidth={2} />
                  <span className="material-symbols-outlined home-pilar__icon" aria-hidden="true">
                    track_changes
                  </span>
                  <h3 className="home-display home-pilar__title">Objetivos</h3>
                  <ul className="home-checklist">
                    {INFO_INSTITUCIONAL.objetivos.map((objetivo) => (
                      <li key={objetivo}>{objetivo}</li>
                    ))}
                  </ul>
                </article>
              </div>
            </div>
          </div>
        </section>

        {/* ---------- Próximo evento + agenda ---------- */}
        <section
          id="eventos"
          className="home-section home-section--light"
          aria-labelledby="titulo-eventos"
        >
          <div className="container">
            <EncabezadoSeccion
              id="titulo-eventos"
              antetitulo="Calendario"
              titulo="Próximos eventos"
              descripcion="Consulte el calendario de torneos y actividades abiertas al público."
            />

            {proximo ? (
              <div className="home-countdown glow-host">
                <GlowingEffect disabled={false} spread={30} proximity={64} borderWidth={2} />
                <div className="home-countdown__info">
                  <span className="home-badge">{proximo.categoria}</span>
                  <h3 className="home-display home-countdown__title">{proximo.titulo}</h3>
                  <p className="home-countdown__meta">
                    <span className="material-symbols-outlined" aria-hidden="true">
                      event
                    </span>
                    {capitalizar(FORMATO_FECHA_LARGA.format(new Date(proximo.fecha)))} ·{' '}
                    {FORMATO_HORA.format(new Date(proximo.fecha))}
                  </p>
                  <p className="home-countdown__meta">
                    <span className="material-symbols-outlined" aria-hidden="true">
                      location_on
                    </span>
                    {proximo.lugar}
                  </p>
                </div>
                <div
                  className="home-countdown__timer"
                  role="timer"
                  aria-label="Tiempo restante para el próximo evento"
                >
                  {partesCuentaRegresiva(new Date(proximo.fecha).getTime() - ahora).map((parte) => (
                    <div key={parte.etiqueta} className="home-countdown__cell">
                      <span className="home-display home-countdown__num">
                        {String(parte.valor).padStart(2, '0')}
                      </span>
                      <span className="home-countdown__label">{parte.etiqueta}</span>
                    </div>
                  ))}
                </div>
              </div>
            ) : null}

            {proximosEventos.length > 0 ? (
              <ul className="home-agenda">
                {proximosEventos.map((evento) => {
                  const fecha = new Date(evento.fecha);
                  return (
                    <li key={evento.id} className="home-agenda__item">
                      <div className="home-agenda__date" aria-hidden="true">
                        <span className="home-display">{FORMATO_DIA.format(fecha)}</span>
                        <span>{FORMATO_MES.format(fecha).replace('.', '')}</span>
                      </div>
                      <div className="home-agenda__body">
                        <p className="home-agenda__cat">{evento.categoria}</p>
                        <h3 className="home-agenda__title">{evento.titulo}</h3>
                        <p className="home-agenda__meta">
                          {formatearFecha(evento.fecha)} · {FORMATO_HORA.format(fecha)} ·{' '}
                          {evento.lugar}
                        </p>
                      </div>
                      {evento.enlaceInscripcion ? (
                        <a
                          className="home-btn home-btn--outline home-btn--sm"
                          href={evento.enlaceInscripcion}
                          target="_blank"
                          rel="noopener noreferrer"
                        >
                          Inscribirse
                          <span className="material-symbols-outlined" aria-hidden="true">
                            open_in_new
                          </span>
                        </a>
                      ) : (
                        <span className="home-agenda__free">Entrada libre</span>
                      )}
                    </li>
                  );
                })}
              </ul>
            ) : (
              <p className="home-empty">No hay eventos públicos programados por ahora.</p>
            )}
          </div>
        </section>

        {/* ---------- Últimas noticias ---------- */}
        <section
          id="noticias"
          className="home-section home-section--dark"
          aria-labelledby="titulo-noticias"
        >
          <div className="container">
            <EncabezadoSeccion
              id="titulo-noticias"
              antetitulo="Noticias"
              titulo="Últimas noticias"
              descripcion="Entérese de los torneos, resultados y comunicados más recientes de la asociación."
            />

            {estadoNoticias === 'cargando' ? (
              <div className="row g-4" aria-busy="true" aria-label="Cargando noticias">
                {[0, 1, 2].map((indice) => (
                  <div key={indice} className="col-12 col-md-6 col-lg-4">
                    <div className="home-news home-news--skeleton" aria-hidden="true">
                      <div className="home-news__media" />
                      <div className="home-news__body">
                        <span className="home-skeleton home-skeleton--sm" />
                        <span className="home-skeleton home-skeleton--lg" />
                        <span className="home-skeleton" />
                        <span className="home-skeleton" />
                      </div>
                    </div>
                  </div>
                ))}
              </div>
            ) : estadoNoticias === 'error' ? (
              <div className="home-empty" role="alert">
                <p>No pudimos cargar las noticias en este momento.</p>
                <button
                  type="button"
                  className="home-btn home-btn--outline home-btn--sm"
                  onClick={reintentar}
                >
                  <span className="material-symbols-outlined" aria-hidden="true">
                    refresh
                  </span>
                  Reintentar
                </button>
              </div>
            ) : ultimasNoticias.length > 0 ? (
              <div className="row g-4">
                {ultimasNoticias.map((noticia) => (
                  <div key={noticia.idNoticia} className="col-12 col-md-6 col-lg-4">
                    <article className="home-news glow-host">
                      <GlowingEffect disabled={false} spread={40} proximity={48} borderWidth={2} />
                      <div className="home-news__media">
                        {noticia.rutaImagenDestacada ? (
                          <img src={noticia.rutaImagenDestacada} alt="" loading="lazy" />
                        ) : (
                          <span
                            className="material-symbols-outlined home-news__placeholder"
                            aria-hidden="true"
                          >
                            {ICONO_CATEGORIA[noticia.categoria] ?? 'newspaper'}
                          </span>
                        )}
                        <span className="home-badge home-news__badge">{noticia.categoria}</span>
                      </div>
                      <div className="home-news__body">
                        <time className="home-news__date" dateTime={noticia.fechaPublicacion}>
                          {formatearFecha(noticia.fechaPublicacion)}
                        </time>
                        <h3 className="home-news__title">{noticia.titulo}</h3>
                        <p className="home-news__excerpt">{noticia.extracto}</p>
                      </div>
                    </article>
                  </div>
                ))}
              </div>
            ) : (
              <p className="home-empty">Pronto publicaremos nuevas noticias.</p>
            )}
          </div>
        </section>

        {/* ---------- Aplicaciones aliadas ---------- */}
        <section
          id="aplicaciones"
          className="home-section home-section--light"
          aria-labelledby="titulo-apps"
        >
          <div className="container">
            <EncabezadoSeccion
              id="titulo-apps"
              antetitulo="Ecosistema"
              titulo="Herramientas para jugadores"
              descripcion="Aplicaciones aliadas para seguir torneos, calendarios de competencia y tablas de posiciones."
            />
            <div className="row g-4 justify-content-center">
              {APLICACIONES.map((app) => (
                <div key={app.nombre} className="col-12 col-md-6 col-lg-5">
                  <article className="home-app glow-host">
                    <GlowingEffect disabled={false} spread={40} proximity={48} borderWidth={2} />
                    <span className="material-symbols-outlined home-app__icon" aria-hidden="true">
                      {app.icono}
                    </span>
                    <div>
                      <h3 className="home-display home-app__title">{app.nombre}</h3>
                      <p className="home-text mb-3">{app.descripcion}</p>
                      {/* Destino pendiente: página dedicada de cada aplicación. */}
                      <a className="home-link" href="#aplicaciones">
                        Conocer más
                        <span className="material-symbols-outlined" aria-hidden="true">
                          arrow_forward
                        </span>
                      </a>
                    </div>
                  </article>
                </div>
              ))}
            </div>
          </div>
        </section>

        {/* ---------- Patrocinadores (carrusel) ---------- */}
        <section
          id="patrocinadores"
          className="home-section home-section--muted"
          aria-labelledby="titulo-patrocinadores"
        >
          <div className="container">
            <EncabezadoSeccion
              id="titulo-patrocinadores"
              antetitulo="Patrocinadores"
              titulo="Nos acompañan"
              descripcion="Gracias a las empresas que hacen posible nuestro trabajo."
            />
          </div>
          <div className="home-marquee">
            <ul className="home-marquee__track">
              {/* La lista se repite para que el desplazamiento sea continuo;
                  la copia se oculta a los lectores de pantalla. */}
              {[...PATROCINADORES, ...PATROCINADORES].map((patrocinador, indice) => {
                const esCopia = indice >= PATROCINADORES.length;
                return (
                  <li key={`${patrocinador.id}-${indice}`} aria-hidden={esCopia || undefined}>
                    <a
                      className="home-sponsor"
                      href={patrocinador.enlaceWeb}
                      target="_blank"
                      rel="noopener noreferrer"
                      tabIndex={esCopia ? -1 : undefined}
                    >
                      <span className="home-sponsor__logo" aria-hidden="true">
                        {iniciales(patrocinador.nombre)}
                      </span>
                      <span className="home-sponsor__text">
                        <span className="home-sponsor__name">{patrocinador.nombre}</span>
                        <span
                          className={`home-sponsor__level home-sponsor__level--${patrocinador.nivel.toLowerCase()}`}
                        >
                          {patrocinador.nivel}
                        </span>
                      </span>
                    </a>
                  </li>
                );
              })}
            </ul>
          </div>
        </section>

        {/* ---------- Llamado a patrocinar ---------- */}
        <section className="home-cta" aria-labelledby="titulo-cta">
          <div className="container home-cta__inner">
            <div>
              <span className="home-heading__bar home-heading__bar--light" aria-hidden="true" />
              <h2 id="titulo-cta" className="home-display home-cta__title">
                ¿Su empresa quiere apoyar el tenis de mesa en Esparza?
              </h2>
              <p className="home-cta__text">
                Sea parte del crecimiento de nuestros atletas. Envíenos su propuesta y la junta
                directiva se pondrá en contacto.
              </p>
            </div>
            {/* Destino pendiente: formulario de propuesta en la página de Patrocinadores. */}
            <a className="home-btn home-btn--light" href="#patrocinadores">
              Enviar propuesta
              <span className="material-symbols-outlined" aria-hidden="true">
                arrow_forward
              </span>
            </a>
          </div>
        </section>
      </main>

      <PortalFooter />
    </div>
  );
}
