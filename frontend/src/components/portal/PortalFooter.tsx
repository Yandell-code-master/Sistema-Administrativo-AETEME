import { Link } from 'react-router-dom';
import { CONTACTO, ENLACES_PORTAL } from '../../lib/portal';

/* Pie de página del portal público: identidad, enlaces rápidos,
   contacto y acceso administrativo. */
export default function PortalFooter() {
  return (
    <footer className="portal-footer">
      <div className="container">
        <div className="row g-4">
          <div className="col-12 col-lg-4">
            <span className="portal-nav__logo" aria-hidden="true">
              AETEME
            </span>
            <p className="portal-footer__lead">
              Asociación Esparzana de Tenis de Mesa. Formación, competencia y comunidad en Esparza,
              Costa Rica.
            </p>
            <div className="portal-footer__social">
              <a href="#" aria-label="Facebook de AETEME (próximamente)">
                <span className="material-symbols-outlined" aria-hidden="true">
                  thumb_up
                </span>
              </a>
              <a href="#" aria-label="Instagram de AETEME (próximamente)">
                <span className="material-symbols-outlined" aria-hidden="true">
                  photo_camera
                </span>
              </a>
              <a href="#" aria-label="Canal de videos de AETEME (próximamente)">
                <span className="material-symbols-outlined" aria-hidden="true">
                  smart_display
                </span>
              </a>
            </div>
          </div>

          <div className="col-6 col-lg-2 offset-lg-1">
            <h2 className="portal-footer__title">Portal</h2>
            <ul className="portal-footer__list">
              {ENLACES_PORTAL.map((enlace) => (
                <li key={enlace.destino}>
                  <a href={enlace.destino}>{enlace.etiqueta}</a>
                </li>
              ))}
            </ul>
          </div>

          <div className="col-6 col-lg-5">
            <h2 className="portal-footer__title">Contacto</h2>
            <ul className="portal-footer__list portal-footer__list--icons">
              <li>
                <span className="material-symbols-outlined" aria-hidden="true">
                  mail
                </span>
                <a href={`mailto:${CONTACTO.correo}`}>{CONTACTO.correo}</a>
              </li>
              <li>
                <span className="material-symbols-outlined" aria-hidden="true">
                  call
                </span>
                <span>{CONTACTO.telefono}</span>
              </li>
              <li>
                <span className="material-symbols-outlined" aria-hidden="true">
                  location_on
                </span>
                <span>{CONTACTO.direccion}</span>
              </li>
              <li>
                <span className="material-symbols-outlined" aria-hidden="true">
                  shield_person
                </span>
                <Link to="/login">Acceso administrativo</Link>
              </li>
            </ul>
          </div>
        </div>

        <p className="portal-footer__legal">
          © {new Date().getFullYear()} Asociación Esparzana de Tenis de Mesa. Todos los derechos
          reservados.
        </p>
      </div>
    </footer>
  );
}
