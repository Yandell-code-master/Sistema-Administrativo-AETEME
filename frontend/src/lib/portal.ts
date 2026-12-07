/* ============================================================
   AETEME · Portal público: contenido de la página de inicio
   Textos y datos de ejemplo (placeholder) mientras no existan los
   endpoints públicos. Cuando estén, cada constante se reemplaza por
   su consulta sin tocar las pantallas:
   - INFO_INSTITUCIONAL → tabla InformacionInstitucional (registro único).
   - EVENTOS_PUBLICOS   → Evento con EsPublico = 1 y Activo = 1.
   - PATROCINADORES     → Patrocinador con Activo = 1 (sin fechas ni contacto).
   ============================================================ */

/* ---- Navegación del portal ----
   Anclas a las secciones de la home. Cuando existan las páginas
   públicas (noticias, calendario, patrocinadores, CheerSquad y
   TTplayBook) basta con cambiar el destino aquí. */
export interface EnlacePortal {
  etiqueta: string;
  destino: string;
}

export const ENLACES_PORTAL: EnlacePortal[] = [
  { etiqueta: 'Inicio', destino: '#inicio' },
  { etiqueta: 'Nosotros', destino: '#nosotros' },
  { etiqueta: 'Noticias', destino: '#noticias' },
  { etiqueta: 'Eventos', destino: '#eventos' },
  { etiqueta: 'Aplicaciones', destino: '#aplicaciones' },
  { etiqueta: 'Patrocinadores', destino: '#patrocinadores' },
];

/* ---- Información institucional (placeholder) ---- */
export const INFO_INSTITUCIONAL = {
  quienesSomos:
    'AETEME es una organización sin fines de lucro dedicada a promover el tenis de mesa en Esparza. Reunimos a deportistas, familias, entrenadores y aficionados para que más personas puedan practicar este deporte, competir y crecer dentro de él.',
  mision:
    'Promover la práctica del tenis de mesa en Esparza, con espacios de formación y competencia accesibles para todas las edades.',
  vision:
    'Ser una asociación de referencia en el tenis de mesa a nivel regional y nacional, reconocida por su organización, sus atletas y su aporte a la comunidad.',
  valores: ['Respeto', 'Disciplina', 'Compañerismo', 'Juego limpio', 'Compromiso'],
  objetivos: [
    'Organizar torneos y entrenamientos durante todo el año.',
    'Formar nuevos talentos desde las categorías infantiles.',
    'Fortalecer alianzas con patrocinadores.',
    'Mantener informada a la comunidad.',
  ],
};

/* Cifras de la sección «Nosotros» (placeholder). */
export const CIFRAS = [
  { valor: '120+', etiqueta: 'Atletas activos' },
  { valor: '15', etiqueta: 'Torneos al año' },
  { valor: '6', etiqueta: 'Categorías' },
];

/* ---- Contacto (placeholder) ---- */
export const CONTACTO = {
  correo: 'info@aeteme.cr',
  telefono: '+506 0000-0000',
  direccion: 'Gimnasio Multiuso, Esparza, Puntarenas, Costa Rica',
};

/* ---- Eventos públicos (placeholder) ----
   Catálogo sugerido de CategoriaEvento: Torneo, Entrenamiento,
   Reunión administrativa y Actividad social. Las fechas se calculan
   desde hoy para que la cuenta regresiva siempre tenga un evento futuro. */
export interface EventoPublico {
  id: number;
  titulo: string;
  categoria: string;
  // ISO 8601 (fecha y hora de inicio).
  fecha: string;
  lugar: string;
  enlaceInscripcion: string | null;
}

const MS_POR_DIA = 24 * 60 * 60 * 1000;

function enDias(dias: number, hora: number, minutos = 0): string {
  const fecha = new Date(Date.now() + dias * MS_POR_DIA);
  fecha.setHours(hora, minutos, 0, 0);
  return fecha.toISOString();
}

export const EVENTOS_PUBLICOS: EventoPublico[] = [
  {
    id: 1,
    titulo: 'Torneo Abierto de Esparza',
    categoria: 'Torneo',
    fecha: enDias(9, 8),
    lugar: 'Gimnasio Multiuso de Esparza',
    enlaceInscripcion: 'https://example.com/inscripcion',
  },
  {
    id: 2,
    titulo: 'Entrenamiento abierto para principiantes',
    categoria: 'Entrenamiento',
    fecha: enDias(16, 17, 30),
    lugar: 'Gimnasio Multiuso de Esparza',
    enlaceInscripcion: null,
  },
  {
    id: 3,
    titulo: 'Festival familiar de tenis de mesa',
    categoria: 'Actividad social',
    fecha: enDias(27, 9),
    lugar: 'Parque Central de Esparza',
    enlaceInscripcion: 'https://example.com/inscripcion',
  },
];

/* ---- Patrocinadores (placeholder) ----
   Catálogo sugerido de CategoriaPatrocinio: Oro, Plata y Bronce. */
export type NivelPatrocinio = 'Oro' | 'Plata' | 'Bronce';

export interface PatrocinadorPublico {
  id: number;
  nombre: string;
  nivel: NivelPatrocinio;
  enlaceWeb: string;
}

export const PATROCINADORES: PatrocinadorPublico[] = [
  { id: 1, nombre: 'Patrocinador Uno', nivel: 'Oro', enlaceWeb: 'https://example.com' },
  { id: 2, nombre: 'Patrocinador Dos', nivel: 'Oro', enlaceWeb: 'https://example.com' },
  { id: 3, nombre: 'Patrocinador Tres', nivel: 'Plata', enlaceWeb: 'https://example.com' },
  { id: 4, nombre: 'Patrocinador Cuatro', nivel: 'Plata', enlaceWeb: 'https://example.com' },
  { id: 5, nombre: 'Patrocinador Cinco', nivel: 'Bronce', enlaceWeb: 'https://example.com' },
  { id: 6, nombre: 'Patrocinador Seis', nivel: 'Bronce', enlaceWeb: 'https://example.com' },
];

/* Iniciales para el logotipo de ejemplo mientras no haya imagen. */
export function iniciales(nombre: string): string {
  return nombre
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((palabra) => palabra[0]?.toUpperCase() ?? '')
    .join('');
}

/* ---- Aplicaciones aliadas ---- */
export const APLICACIONES = [
  {
    nombre: 'CheerSquad',
    icono: 'campaign',
    descripcion:
      'Apoye a los atletas de AETEME y siga cada encuentro junto a la comunidad del tenis de mesa.',
  },
  {
    nombre: 'TTplayBook',
    icono: 'leaderboard',
    descripcion:
      'Consulte torneos, calendarios de competencia y tablas de posiciones actualizadas de los atletas.',
  },
];
