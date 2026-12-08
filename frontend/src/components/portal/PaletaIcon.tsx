/* Paleta y bola de tenis de mesa (Material Symbols no trae este ícono). */
export default function PaletaIcon({ className }: { className?: string }) {
  return (
    <svg className={className} viewBox="0 0 120 120" fill="currentColor" aria-hidden="true">
      <rect x="62" y="70" width="14" height="40" rx="7" transform="rotate(-40 69 90)" />
      <circle cx="50" cy="50" r="34" />
      <circle cx="98" cy="24" r="9" />
    </svg>
  );
}
