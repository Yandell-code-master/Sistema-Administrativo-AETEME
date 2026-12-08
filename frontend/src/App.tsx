import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { SesionProvider } from './auth/SesionProvider';
import RequireAuth from './components/RequireAuth';
import HomePage from './pages/HomePage';
import LoginPage from './pages/LoginPage';
import RegistroPage from './pages/RegistroPage';
import GestionUsuariosPage from './pages/GestionUsuariosPage';
import NoticiasPage from './pages/NoticiasPage';
import NoticiaFormPage from './pages/NoticiaFormPage';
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

      {/*
      Este otro componente lo que hace es obtiene el context o estado del BrowserRouter y mira cual es la ruta actual y dependiendo de eso 
      va a renderizar un componente u otro.
      */}
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/registro" element={<RegistroPage />} />
        <Route path="/usuarios" element={<GestionUsuariosPage />} />
        <Route path="/noticias" element={<NoticiasPage />} />
        <Route path="/noticias/nueva" element={<NoticiaFormPage />} />
        <Route path="/noticias/:id/editar" element={<NoticiaFormPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
        <Route path="/eventos" element={<EventosPage />} />
        <Route path="/eventos-publico" element={<EventosPublicPage />} />
        <Route path="/patrocinadores" element={<PatrocinadoresPage />} />
        <Route path="/patrocinadores-publico" element={<PatrocinadoresPublicPage />} />
      </Routes>
    </BrowserRouter>
  );
}
