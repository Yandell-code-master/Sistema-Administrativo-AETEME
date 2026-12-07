import { useState } from 'react';
import { Link } from 'react-router-dom';
import ThemeToggle from '../ThemeToggle';
import { ENLACES_PORTAL } from '../../lib/portal';

/* Barra de navegación del portal público (RIE-IU-06): logotipo, menú
   principal y acceso al inicio de sesión. En pantallas pequeñas el
   menú se pliega detrás de un botón. */
export default function PortalNavbar() {
  const [abierto, setAbierto] = useState(false);

  const cerrar = () => setAbierto(false);

  return (
    <header className="portal-nav">
      <div className="container portal-nav__bar">
        <a className="portal-nav__brand" href="#inicio" onClick={cerrar}>
          <span className="portal-nav__logo" aria-hidden="true">
            AETEME
          </span>
          <span className="portal-nav__brand-text">Tenis de Mesa · Esparza</span>
        </a>

        <button
          type="button"
          className="portal-nav__toggle"
          aria-expanded={abierto}
          aria-controls="portal-menu"
          aria-label={abierto ? 'Cerrar menú' : 'Abrir menú'}
          onClick={() => setAbierto((valor) => !valor)}
        >
          <span className="material-symbols-outlined" aria-hidden="true">
            {abierto ? 'close' : 'menu'}
          </span>
        </button>

        <nav
          id="portal-menu"
          className={`portal-nav__menu${abierto ? ' is-open' : ''}`}
          aria-label="Menú principal"
        >
          <ul className="portal-nav__links">
            {ENLACES_PORTAL.map((enlace) => (
              <li key={enlace.destino}>
                <a href={enlace.destino} onClick={cerrar}>
                  {enlace.etiqueta}
                </a>
              </li>
            ))}
          </ul>

          <div className="portal-nav__actions">
            <ThemeToggle inline />
            <Link to="/login" className="home-btn home-btn--primary home-btn--sm">
              <span className="material-symbols-outlined" aria-hidden="true">
                login
              </span>
              Iniciar sesión
            </Link>
          </div>
        </nav>
      </div>
    </header>
  );
}
