import { useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import ThemeToggle from '../components/ThemeToggle';
import { useSesion } from '../auth/sesion';
import { esSuperAdministrador } from '../lib/roles';

interface AdminLayoutProps {
  children: ReactNode;
}

function obtenerIniciales(nombreCompleto: string): string {
  const partes = nombreCompleto
    .trim()
    .split(/\s+/)
    .filter(Boolean);
  const iniciales = partes.slice(0, 2).map((parte) => parte[0]?.toUpperCase() ?? '');
  return iniciales.join('') || 'U';
}

function etiquetaRol(rol: string): string {
  return rol === 'SuperAdministrador' ? 'SuperAdministrador' : 'Administrador';
}

/* Layout del panel administrativo: barra lateral con secciones y encabezado superior.
   Replica la estructura del legacy (admin-body + admin-sidebar + admin-header). */
export default function AdminLayout({ children }: AdminLayoutProps) {
  const [isOpen, setIsOpen] = useState(false);
  const { usuario, cerrarSesion } = useSesion();
  const navigate = useNavigate();
  const puedeGestionarUsuarios = esSuperAdministrador(usuario?.rol);

  useEffect(() => {
    const onKeyDown = (evento: KeyboardEvent) => {
      if (evento.key === 'Escape') setIsOpen(false);
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, []);

  const linkClass = ({ isActive }: { isActive: boolean }) =>
    `sidebar-link${isActive ? ' is-active' : ''}`;

  async function handleCerrarSesion() {
    await cerrarSesion();
    navigate('/login', { replace: true });
  }

  const nombre = usuario?.nombreCompleto ?? 'Usuario';
  const rol = etiquetaRol(usuario?.rol ?? 'Administrador');

  return (
    <div className="admin-body">
      <a className="skip-link text-label-md" href="#contenidoPrincipal">
        Saltar al contenido principal
      </a>

      <aside
        className={`admin-sidebar${isOpen ? ' is-open' : ''}`}
        aria-label="Navegación principal"
      >
        <div className="sidebar-scroll">
          <div className="sidebar-brand">
            <span className="sidebar-logo" aria-hidden="true">
              AE
            </span>
            <span className="d-flex flex-column">
              <span className="text-headline-sm text-primary">AETEME</span>
              <span className="text-label-sm text-on-surface-variant text-uppercase">
                Admin Ops CR
              </span>
            </span>
          </div>

          <nav className="sidebar-nav text-label-md" aria-label="Secciones del sistema">
            <span className="sidebar-group-label text-label-sm">Principal</span>
            <NavLink to="/dashboard" className={linkClass} onClick={() => setIsOpen(false)}>
              <span className="material-symbols-outlined" aria-hidden="true">
                grid_view
              </span>
              Dashboard
            </NavLink>

            {puedeGestionarUsuarios ? (
              <>
                <span className="sidebar-group-label text-label-sm">
                  <span>Seguridad &amp; Control</span>
                  <span className="sidebar-badge">SuperAdmin</span>
                </span>
                <NavLink to="/usuarios" className={linkClass} onClick={() => setIsOpen(false)}>
                  <span className="d-flex align-items-center gap-2">
                    <span className="material-symbols-outlined" aria-hidden="true">
                      manage_accounts
                    </span>
                    Gestión de Usuarios
                  </span>
                </NavLink>
                <span className="sidebar-link" aria-disabled="true" title="Disponible próximamente">
                  <span className="d-flex align-items-center gap-2">
                    <span className="material-symbols-outlined" aria-hidden="true">
                      history_edu
                    </span>
                    Bitácora Auditoría
                  </span>
                </span>
              </>
            ) : null}

            <span className="sidebar-group-label text-label-sm">Gestión Contenido</span>
            <NavLink to="/noticias" className={linkClass} onClick={() => setIsOpen(false)}>
              <span className="material-symbols-outlined" aria-hidden="true">
                newspaper
              </span>
              Noticias Deportivas
            </NavLink>
            <span className="sidebar-link" aria-disabled="true" title="Disponible próximamente">
              <span className="material-symbols-outlined" aria-hidden="true">
                emoji_events
              </span>
              Eventos &amp; Torneos
            </span>
            <span className="sidebar-link" aria-disabled="true" title="Disponible próximamente">
              <span className="material-symbols-outlined" aria-hidden="true">
                handshake
              </span>
              Patrocinadores
            </span>

            <span className="sidebar-group-label text-label-sm">Cuenta</span>
            <NavLink to="/perfil" className={linkClass} onClick={() => setIsOpen(false)}>
              <span className="d-flex align-items-center gap-2">
                <span className="material-symbols-outlined" aria-hidden="true">
                  badge
                </span>
                Mi Perfil
              </span>
            </NavLink>
          </nav>
        </div>
      </aside>

      <div className="sidebar-backdrop" hidden={!isOpen} onClick={() => setIsOpen(false)} />

      <header className="admin-header">
        <div className="admin-header-brand">
          <button
            type="button"
            className="admin-menu-btn"
            aria-label="Abrir menú de navegación"
            aria-controls="barraLateral"
            aria-expanded={isOpen}
            onClick={() => setIsOpen((abierto) => !abierto)}
          >
            <span className="material-symbols-outlined" aria-hidden="true">
              menu
            </span>
          </button>
          <div className="admin-header-title">
            <span className="material-symbols-outlined" aria-hidden="true">
              admin_panel_settings
            </span>
            Sistema Administrativo AETEME
          </div>
        </div>

        <div className="admin-header-user">
          <div className="admin-user-meta">
            <span className="admin-user-name text-label-md">
              {nombre}
              {puedeGestionarUsuarios ? (
                <span className="material-symbols-outlined" aria-hidden="true">
                  workspace_premium
                </span>
              ) : null}
            </span>
            <span className="admin-user-role">{rol}</span>
          </div>
          <span className="admin-avatar" aria-hidden="true">
            {obtenerIniciales(nombre)}
          </span>
          <ThemeToggle inline />
          <button
            type="button"
            className="btn-logout"
            title="Cerrar sesión"
            aria-label="Cerrar sesión"
            onClick={() => void handleCerrarSesion()}
          >
            <span className="material-symbols-outlined" aria-hidden="true">
              logout
            </span>
          </button>
        </div>
      </header>

      <main className="admin-main" id="contenidoPrincipal">
        {children}
      </main>
    </div>
  );
}
