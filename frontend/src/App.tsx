import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { SesionProvider } from './auth/SesionProvider';
import RequireAuth from './components/RequireAuth';
import HomePage from './pages/HomePage';
import LoginPage from './pages/LoginPage';
import RegistroPage from './pages/RegistroPage';
import GestionUsuariosPage from './pages/GestionUsuariosPage';
import NoticiasPage from './pages/NoticiasPage';
import NoticiaFormPage from './pages/NoticiaFormPage';
import VerificarCorreoPage from './pages/VerificarCorreoPage';
import DashboardPage from './pages/DashboardPage';
import PerfilPage from './pages/PerfilPage';
import EventosPage from './pages/EventosPage';
import EventosPublicPage from './pages/EventosPublicPage';
import PatrocinadoresPage from './pages/PatrocinadoresPage';
import PatrocinadoresPublicPage from './pages/PatrocinadoresPublicPage';

export default function App() {
  return (
    <SesionProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/verificar" element={<VerificarCorreoPage />} />
          <Route path="/eventos-publico" element={<EventosPublicPage />} />
          <Route path="/patrocinadores-publico" element={<PatrocinadoresPublicPage />} />

          <Route
            path="/dashboard"
            element={
              <RequireAuth>
                <DashboardPage />
              </RequireAuth>
            }
          />
          <Route
            path="/noticias"
            element={
              <RequireAuth>
                <NoticiasPage />
              </RequireAuth>
            }
          />
          <Route
            path="/noticias/nueva"
            element={
              <RequireAuth>
                <NoticiaFormPage />
              </RequireAuth>
            }
          />
          <Route
            path="/noticias/:id/editar"
            element={
              <RequireAuth>
                <NoticiaFormPage />
              </RequireAuth>
            }
          />
          <Route
            path="/eventos"
            element={
              <RequireAuth>
                <EventosPage />
              </RequireAuth>
            }
          />
          <Route
            path="/patrocinadores"
            element={
              <RequireAuth>
                <PatrocinadoresPage />
              </RequireAuth>
            }
          />
          <Route
            path="/usuarios"
            element={
              <RequireAuth roles={['SuperAdministrador']}>
                <GestionUsuariosPage />
              </RequireAuth>
            }
          />
          <Route
            path="/perfil"
            element={
              <RequireAuth>
                <PerfilPage />
              </RequireAuth>
            }
          />
          <Route
            path="/registro"
            element={
              <RequireAuth roles={['SuperAdministrador']}>
                <RegistroPage />
              </RequireAuth>
            }
          />

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </SesionProvider>
  );
}
