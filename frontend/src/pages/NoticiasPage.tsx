import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import AdminLayout from '../layouts/AdminLayout';
import ConfirmDialog from '../components/ConfirmDialog';
import NoticiaEstadoChip from '../components/NoticiaEstadoChip';
import Toast from '../components/Toast';
import { apiFetch } from '../lib/api';
import {
  ETIQUETA_ESTADO,
  ESTADOS_NOTICIA,
  FILTROS_VACIOS,
  esEstadoVisible,
  estadoFiltroApi,
  estadoVisibleDe,
  formatearFecha,
  hayFiltrosActivos,
  leerAviso,
  mapearListado,
} from '../lib/noticias';
import type { AvisoNoticias, FiltrosNoticias, NoticiaListado } from '../lib/noticias';
import {
  desactivarNoticia,
  listarCategorias,
  listarNoticias,
  obtenerResumenNoticias,
} from '../lib/noticiasAdmin';
import type { NoticiaResumenApi } from '../lib/noticiasAdmin';

const POR_PAGINA = 10;

const RESUMEN_VACIO: NoticiaResumenApi = {
  borradores: 0,
  programadas: 0,
  publicadas: 0,
  archivadas: 0,
  desactivadas: 0,
};

const TARJETAS_RESUMEN = [
  { clave: 'publicadas', etiqueta: 'Publicadas', icono: 'public', estado: 'publicada' },
  { clave: 'programadas', etiqueta: 'Programadas', icono: 'schedule', estado: 'programada' },
  { clave: 'borradores', etiqueta: 'Borradores', icono: 'edit_note', estado: 'borrador' },
  { clave: 'archivadas', etiqueta: 'Archivadas', icono: 'inventory_2', estado: 'archivada' },
] as const;

/** Listado y administración de noticias (/noticias). */
export default function NoticiasPage() {
  const navigate = useNavigate();
  const location = useLocation();

  const [filtros, setFiltros] = useState<FiltrosNoticias>(FILTROS_VACIOS);
  const [pagina, setPagina] = useState(1);
  const [noticias, setNoticias] = useState<NoticiaListado[]>([]);
  const [total, setTotal] = useState(0);
  const [totalPaginas, setTotalPaginas] = useState(1);
  const [resumen, setResumen] = useState<NoticiaResumenApi>(RESUMEN_VACIO);
  const [categorias, setCategorias] = useState<string[]>([]);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [destino, setDestino] = useState<NoticiaListado | null>(null);
  const [desactivando, setDesactivando] = useState(false);
  const [recarga, setRecarga] = useState(0);
  const [toast, setToast] = useState<AvisoNoticias | null>(() => leerAviso(location.state));

  const cerrarToast = useCallback(() => {
    setToast(null);
    if (location.state !== null) navigate(location.pathname, { replace: true, state: null });
  }, [navigate, location.pathname, location.state]);

  useEffect(() => {
    let activo = true;
    async function cargar() {
      try {
        const data = await listarCategorias();
        if (activo) setCategorias(data);
      } catch {
        // Si falla, el filtro de categoría queda vacío pero la página sigue usable.
      }
    }
    void cargar();
    return () => {
      activo = false;
    };
  }, []);

  useEffect(() => {
    let activo = true;
    async function cargar() {
      try {
        const data = await obtenerResumenNoticias();
        if (activo) setResumen(data);
      } catch {
        // El resumen es secundario; no bloquea el listado.
      }
    }
    void cargar();
    return () => {
      activo = false;
    };
  }, [recarga]);

  useEffect(() => {
    let activo = true;
    async function cargar() {
      try {
        const data = await listarNoticias({
          termino: filtros.termino,
          categoria: filtros.categoria,
          estado: estadoFiltroApi(filtros.estado),
          desde: filtros.desde,
          hasta: filtros.hasta,
          pagina,
          porPagina: POR_PAGINA,
        });
        if (!activo) return;
        setNoticias(data.items.map(mapearListado));
        setTotal(data.total);
        setTotalPaginas(Math.max(1, data.totalPaginas));
        setError(null);
      } catch (e) {
        if (!activo) return;
        setError(e instanceof Error ? e.message : 'No se pudo cargar el listado de noticias.');
        setNoticias([]);
        setTotal(0);
        setTotalPaginas(1);
      } finally {
        if (activo) setCargando(false);
      }
    }
    void cargar();
    return () => {
      activo = false;
    };
  }, [filtros, pagina, recarga]);

  function cambiarFiltro<K extends keyof FiltrosNoticias>(campo: K, valor: FiltrosNoticias[K]) {
    setCargando(true);
    setFiltros((previos) => ({ ...previos, [campo]: valor }));
    setPagina(1);
  }

  function limpiarFiltros() {
    setCargando(true);
    setFiltros(FILTROS_VACIOS);
    setPagina(1);
  }

  async function descargarPdf(noticia: NoticiaListado) {
    try {
      const response = await apiFetch(`/api/noticias/${noticia.id}/pdf`);
      if (!response.ok) {
        setToast({ message: 'No se pudo generar el PDF de la noticia.', icon: 'error' });
        return;
      }
      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      const enlace = document.createElement('a');
      enlace.href = url;
      enlace.download = `noticia-${noticia.id}.pdf`;
      document.body.appendChild(enlace);
      enlace.click();
      enlace.remove();
      URL.revokeObjectURL(url);
    } catch {
      setToast({ message: 'No se pudo generar el PDF de la noticia.', icon: 'error' });
    }
  }

  async function confirmarDesactivacion() {
    if (!destino) return;
    setDesactivando(true);
    try {
      await desactivarNoticia(destino.id);
      setToast({ message: 'Noticia desactivada y retirada del portal público', icon: 'visibility_off' });
      setDestino(null);
      setCargando(true);
      setRecarga((n) => n + 1);
    } catch (e) {
      setToast({
        message: e instanceof Error ? e.message : 'No se pudo desactivar la noticia.',
        icon: 'error',
      });
    } finally {
      setDesactivando(false);
    }
  }

  const inicio = total === 0 ? 0 : (pagina - 1) * POR_PAGINA;

  return (
    <AdminLayout>
      <div className="page-head">
        <div className="page-head-text">
          <h1 className="text-headline-xl text-on-surface">Noticias Deportivas</h1>
          <p className="page-subtitle text-body-md">
            Creación, edición, programación y publicación de las noticias y comunicados oficiales de
            la Asociación Esparzana de Tenis de Mesa (AETEME).
          </p>
        </div>
        <div>
          <Link className="btn-aeteme-primary text-label-lg" to="/noticias/nueva">
            <span className="material-symbols-outlined" aria-hidden="true">
              add
            </span>
            <span>Nueva noticia</span>
          </Link>
        </div>
      </div>

      <section className="stat-grid" aria-label="Resumen de noticias activas">
        {TARJETAS_RESUMEN.map((tarjeta) => (
          <div className="stat-card" key={tarjeta.estado}>
            <div>
              <span className="stat-label text-label-sm">{tarjeta.etiqueta}</span>
              <span className="stat-value text-headline-xl">{resumen[tarjeta.clave]}</span>
            </div>
            <span className={`stat-icon stat-icon--${tarjeta.estado}`} aria-hidden="true">
              <span className="material-symbols-outlined">{tarjeta.icono}</span>
            </span>
          </div>
        ))}
      </section>

      <section className="advisory-banner" aria-label="Flujo de publicación">
        <div className="advisory-icon">
          <span className="material-symbols-outlined" aria-hidden="true">
            publish
          </span>
        </div>
        <div>
          <span className="advisory-title text-label-md">Flujo de publicación</span>
          <p className="text-body-md">
            Cada noticia pasa por cuatro estados: <strong>Borrador</strong>,{' '}
            <strong>Programada</strong>, <strong>Publicada</strong> y <strong>Archivada</strong>. El
            portal público solo muestra las noticias activas, publicadas y con fecha de publicación
            igual o anterior a hoy.
          </p>
        </div>
      </section>

      <section aria-labelledby="tituloTablaNoticias">
        <h2 className="visually-hidden" id="tituloTablaNoticias">
          Listado de noticias
        </h2>

        <div className="panel-toolbar noticias-toolbar">
          <div className="search-field">
            <span className="material-symbols-outlined" aria-hidden="true">
              search
            </span>
            <label className="visually-hidden" htmlFor="buscadorNoticias">
              Buscar noticias por título o contenido
            </label>
            <input
              className="search-input"
              type="search"
              id="buscadorNoticias"
              placeholder="Buscar por título o contenido"
              autoComplete="off"
              value={filtros.termino}
              onChange={(evento) => cambiarFiltro('termino', evento.target.value)}
            />
          </div>

          <div className="filter-field">
            <label className="text-label-sm" htmlFor="filtroCategoria">
              Categoría
            </label>
            <select
              className="filter-control"
              id="filtroCategoria"
              value={filtros.categoria}
              onChange={(evento) => cambiarFiltro('categoria', evento.target.value)}
            >
              <option value="">Todas</option>
              {categorias.map((categoria) => (
                <option key={categoria} value={categoria}>
                  {categoria}
                </option>
              ))}
            </select>
          </div>

          <div className="filter-field">
            <label className="text-label-sm" htmlFor="filtroEstado">
              Estado
            </label>
            <select
              className="filter-control"
              id="filtroEstado"
              value={filtros.estado}
              onChange={(evento) => {
                const valor = evento.target.value;
                cambiarFiltro('estado', esEstadoVisible(valor) ? valor : '');
              }}
            >
              <option value="">Todos</option>
              {ESTADOS_NOTICIA.map((estado) => (
                <option key={estado} value={estado}>
                  {ETIQUETA_ESTADO[estado]}
                </option>
              ))}
              <option value="desactivada">Desactivada</option>
            </select>
          </div>

          <div className="filter-field">
            <label className="text-label-sm" htmlFor="filtroDesde">
              Publicada desde
            </label>
            <input
              className="filter-control"
              type="date"
              id="filtroDesde"
              value={filtros.desde}
              max={filtros.hasta || undefined}
              onChange={(evento) => cambiarFiltro('desde', evento.target.value)}
            />
          </div>

          <div className="filter-field">
            <label className="text-label-sm" htmlFor="filtroHasta">
              Hasta
            </label>
            <input
              className="filter-control"
              type="date"
              id="filtroHasta"
              value={filtros.hasta}
              min={filtros.desde || undefined}
              onChange={(evento) => cambiarFiltro('hasta', evento.target.value)}
            />
          </div>

          <button
            type="button"
            className="btn-aeteme-secondary text-label-md"
            onClick={limpiarFiltros}
            disabled={!hayFiltrosActivos(filtros)}
          >
            <span className="material-symbols-outlined" aria-hidden="true">
              filter_alt_off
            </span>
            <span>Limpiar filtros</span>
          </button>
        </div>

        <div className="panel-card">
          <div className="table-scroll">
            <table className="admin-table">
              <caption className="visually-hidden">Noticias registradas en AETEME</caption>
              <thead>
                <tr className="text-label-sm">
                  <th scope="col">Noticia</th>
                  <th scope="col" className="col-categoria">
                    Categoría
                  </th>
                  <th scope="col">Estado</th>
                  <th scope="col" className="col-fecha">
                    Publicación
                  </th>
                  <th scope="col" className="text-end">
                    Acciones
                  </th>
                </tr>
              </thead>
              <tbody>
                {cargando ? (
                  <tr>
                    <td colSpan={5} className="text-center text-body-sm text-on-surface-variant p-4">
                      Cargando noticias...
                    </td>
                  </tr>
                ) : error ? (
                  <tr>
                    <td colSpan={5} className="text-center text-body-sm text-on-surface-variant p-4">
                      {error}
                    </td>
                  </tr>
                ) : noticias.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="text-center text-body-sm text-on-surface-variant p-4">
                      Ninguna noticia coincide con los filtros aplicados.
                    </td>
                  </tr>
                ) : (
                  noticias.map((noticia) => {
                    const inactiva = !noticia.activo;
                    const fecha = noticia.fechaPublicacion ? formatearFecha(noticia.fechaPublicacion) : null;
                    return (
                      <tr key={noticia.id} className={inactiva ? 'noticia-row--inactive' : undefined}>
                        <td>
                          <div className="noticia-cell">
                            <span className="noticia-thumb" aria-hidden="true">
                              {noticia.imagenUrl ? (
                                <img src={noticia.imagenUrl} alt="" />
                              ) : (
                                <span className="material-symbols-outlined">newspaper</span>
                              )}
                            </span>
                            <div className="noticia-text">
                              <span className="noticia-title" title={noticia.titulo}>
                                {noticia.titulo}
                              </span>
                              <span className="noticia-excerpt text-body-sm">{noticia.extracto}</span>
                              <span className="noticia-meta text-body-sm">
                                {noticia.categoria} · {fecha ?? 'Sin fecha'}
                              </span>
                            </div>
                          </div>
                        </td>
                        <td className="col-categoria">
                          <span className="category-pill text-label-sm">{noticia.categoria}</span>
                        </td>
                        <td>
                          <NoticiaEstadoChip estado={estadoVisibleDe(noticia.activo, noticia.estado)} />
                        </td>
                        <td className="col-fecha fecha-cell text-body-md">
                          {fecha ?? <span className="text-on-surface-variant">Sin fecha</span>}
                        </td>
                        <td className="text-end">
                          <div className="row-actions">
                            {inactiva ? (
                              <button
                                type="button"
                                className="btn-icon-aeteme"
                                disabled
                                title="Una noticia desactivada no puede modificarse"
                                aria-label={`Editar “${noticia.titulo}” (no disponible: noticia desactivada)`}
                              >
                                <span className="material-symbols-outlined" aria-hidden="true">
                                  edit
                                </span>
                              </button>
                            ) : (
                              <Link
                                className="btn-icon-aeteme"
                                to={`/noticias/${noticia.id}/editar`}
                                title={`Editar “${noticia.titulo}”`}
                                aria-label={`Editar “${noticia.titulo}”`}
                              >
                                <span className="material-symbols-outlined" aria-hidden="true">
                                  edit
                                </span>
                              </Link>
                            )}
                            <button
                              type="button"
                              className="btn-icon-aeteme"
                              disabled={inactiva}
                              title="Descargar en PDF"
                              aria-label={`Descargar “${noticia.titulo}” en PDF`}
                              onClick={() => void descargarPdf(noticia)}
                            >
                              <span className="material-symbols-outlined" aria-hidden="true">
                                picture_as_pdf
                              </span>
                            </button>
                            <button
                              type="button"
                              className="btn-icon-danger"
                              disabled={inactiva}
                              title={inactiva ? 'Noticia ya desactivada' : 'Desactivar noticia'}
                              aria-label={
                                inactiva
                                  ? `“${noticia.titulo}” ya está desactivada`
                                  : `Desactivar “${noticia.titulo}”`
                              }
                              onClick={() => setDestino(noticia)}
                            >
                              <span className="material-symbols-outlined" aria-hidden="true">
                                visibility_off
                              </span>
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          {!cargando && !error && total > 0 ? (
            <div className="panel-footer text-body-sm">
              <span>
                Mostrando {inicio + 1} a {inicio + noticias.length} de {total} noticias
              </span>
              <nav className="pager" aria-label="Paginación del listado de noticias">
                <button
                  type="button"
                  className="pager-btn"
                  aria-label="Página anterior"
                  disabled={pagina === 1}
                  onClick={() => { setCargando(true); setPagina(pagina - 1); }}
                >
                  <span className="material-symbols-outlined" aria-hidden="true">
                    chevron_left
                  </span>
                </button>
                {Array.from({ length: totalPaginas }, (_, indice) => indice + 1).map((numero) => (
                  <button
                    key={numero}
                    type="button"
                    className="pager-btn"
                    aria-label={`Página ${numero}`}
                    aria-current={numero === pagina ? 'page' : undefined}
                    onClick={() => { setCargando(true); setPagina(numero); }}
                  >
                    {numero}
                  </button>
                ))}
                <button
                  type="button"
                  className="pager-btn"
                  aria-label="Página siguiente"
                  disabled={pagina === totalPaginas}
                  onClick={() => { setCargando(true); setPagina(pagina + 1); }}
                >
                  <span className="material-symbols-outlined" aria-hidden="true">
                    chevron_right
                  </span>
                </button>
              </nav>
            </div>
          ) : null}
        </div>
      </section>

      <ConfirmDialog
        open={destino !== null}
        title={`Desactivar “${destino?.titulo ?? ''}”`}
        description="La noticia se retirará del portal público. El registro se conserva (eliminación lógica)."
        confirmLabel={desactivando ? 'Desactivando...' : 'Desactivar'}
        note="La desactivación es lógica: la noticia y su historial quedan registrados en el sistema, pero deja de mostrarse al público."
        confirmIcon="visibility_off"
        onConfirm={() => void confirmarDesactivacion()}
        onClose={() => {
          if (!desactivando) setDestino(null);
        }}
      />

      <Toast message={toast?.message ?? null} icon={toast?.icon} onDismiss={cerrarToast} />
    </AdminLayout>
  );
}
