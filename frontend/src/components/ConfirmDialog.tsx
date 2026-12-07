import { useEffect, useRef } from 'react';

interface ConfirmDialogProps {
  open: boolean;
  title: string;
  description?: string;
  confirmLabel?: string;
  icon?: string;
  note?: string;
  confirmIcon?: string;
  pending?: boolean;
  onConfirm: () => void;
  onClose: () => void;
}

/* Modal genérico de confirmación que usa <dialog> nativo (estilo .confirm-dialog).
   `description`, `note`, `icon` y `confirmIcon` son opcionales: la descripción y el aviso
   solo se renderizan cuando llegan por props. */
export default function ConfirmDialog({
  open,
  title,
  description,
  confirmLabel = 'Confirmar',
  icon = 'warning',
  note,
  confirmIcon = 'person_off',
  pending = false,
  onConfirm,
  onClose,
}: ConfirmDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;

    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  return (
    <dialog
      className="confirm-dialog"
      ref={dialogRef}
      aria-labelledby="tituloConfirmDialog"
      aria-describedby={description ? 'descripcionConfirmDialog' : undefined}
      onClose={onClose}
      onClick={(evento) => {
        if (evento.target === dialogRef.current) onClose();
      }}
      onCancel={(evento) => {
        if (pending) evento.preventDefault();
      }}
    >
      <div className="confirm-dialog-accent" aria-hidden="true" />
      <button
        type="button"
        className="confirm-dialog-close"
        onClick={onClose}
        disabled={pending}
        aria-label="Cerrar ventana"
      >
        <span className="material-symbols-outlined" aria-hidden="true">
          close
        </span>
      </button>

      <div className="confirm-dialog-body">
        <div className="confirm-dialog-head">
          <div className="confirm-dialog-icon">
            <span className="material-symbols-outlined" aria-hidden="true">
              {icon}
            </span>
          </div>
          <div>
            <h2 className="confirm-dialog-title text-headline-md" id="tituloConfirmDialog">
              {title}
            </h2>
            {description ? (
              <p className="confirm-dialog-desc text-body-md" id="descripcionConfirmDialog">
                {description}
              </p>
            ) : null}
          </div>
        </div>
        {note ? (
          <div className="confirm-dialog-note text-body-sm">
            <span className="material-symbols-outlined" aria-hidden="true">
              info
            </span>
            <span>{note}</span>
          </div>
        ) : null}
      </div>

      <div className="confirm-dialog-footer">
        <button
          type="button"
          className="btn-aeteme-secondary text-label-md"
          onClick={onClose}
          disabled={pending}
        >
          Cancelar
        </button>
        <button
          type="button"
          className="btn-aeteme-danger text-label-md"
          onClick={onConfirm}
          disabled={pending}
        >
          <span className="material-symbols-outlined" aria-hidden="true">
            {pending ? 'hourglass_top' : confirmIcon}
          </span>
          <span>{pending ? 'Procesando…' : confirmLabel}</span>
        </button>
      </div>
    </dialog>
  );
}
