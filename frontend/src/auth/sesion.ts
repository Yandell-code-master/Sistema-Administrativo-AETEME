import { createContext, useContext } from 'react';
import type { Rol } from '../lib/roles';

export interface UsuarioSesion {
  idUsuario: number;
  rol: Rol;
  nombreCompleto: string;
  correo: string;
}

export type EstadoSesion = 'cargando' | 'autenticado' | 'anonimo' | 'error';

export interface SesionContextValue {
  estado: EstadoSesion;
  usuario: UsuarioSesion | null;
  iniciarSesion: (usuario: UsuarioSesion) => void;
  actualizarUsuario: (usuario: UsuarioSesion) => void;
  cerrarSesion: () => Promise<void>;
  reintentar: () => void;
}

export const SesionContext = createContext<SesionContextValue | null>(null);

export function useSesion(): SesionContextValue {
  const context = useContext(SesionContext);
  if (!context) {
    throw new Error('useSesion debe usarse dentro de SesionProvider.');
  }
  return context;
}
