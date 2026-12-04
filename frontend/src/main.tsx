
// StrictMode es un componente que ayuda a identificar problemas errores mientras se desarrolla
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';

// No cambiar el orden en que se importa el boostrap y luego el index.css, esto es por que el index.css tiene estilos que sobreescriben los de bootstrap, si se cambia el orden, los estilos de bootstrap no se aplicarán correctamente.
import 'bootstrap/dist/css/bootstrap.min.css';
import './index.css';

import App from './App';

// Se obtiene el contenedor que tiene el id root en este se renderizan las diferentes vistas de la aplicacion
const container = document.getElementById('root');

if (!container) {
  throw new Error('No se encontró el elemento #root en index.html');
}

createRoot(container).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
