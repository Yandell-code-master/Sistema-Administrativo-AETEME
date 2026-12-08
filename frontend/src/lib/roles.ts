export type Rol = 'Administrador' | 'SuperAdministrador';

export function esSuperAdministrador(rol: Rol | null | undefined): boolean {
  return rol === 'SuperAdministrador';
}
