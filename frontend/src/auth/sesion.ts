import { createContext, useContext } from 'react';
import type { Rol } from '../lib/roles';

export interface UsuarioSesion {
  idUsuario: number;
  rol: Rol;
  nombreCompleto: string;
  correo: string;
}

export type EstadoSesion = 'cargando' | 'autenticado' | 'anonimo' | 'error';

/*Esto son todos los datos que son necesarios que exponga la sesión*/
export interface SesionContextValue {
  estado: EstadoSesion;
  usuario: UsuarioSesion | null;
  iniciarSesion: (usuario: UsuarioSesion) => void;
  actualizarUsuario: (usuario: UsuarioSesion) => void;
  cerrarSesion: () => Promise<void>;
  reintentar: () => void;
}

// Esto es el contexto en si
export const SesionContext = createContext<SesionContextValue | null>(null);

// Esto nos devuelve los datos que estan dentro del contexto
export function useSesion(): SesionContextValue {
  const context = useContext(SesionContext);
  if (!context) {
    throw new Error('useSesion debe usarse dentro de SesionProvider.');
  }
  
  return context;
}
