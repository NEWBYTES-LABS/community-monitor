import {
  useCallback,
  useContext,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';

import { ModalContext, ModalIdContext, useModal, type StackItem } from './modal-context';

function ModalBackdrop({ item, i }: Readonly<{ item: StackItem; i: number }>) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    const handleMouseDown = (e: MouseEvent) => {
      if (e.target !== el) return;
      el.firstElementChild?.animate(
        [
          { transform: 'translateX(0)' },
          { transform: 'translateX(-7px)', offset: 0.25 },
          { transform: 'translateX(6px)', offset: 0.5 },
          { transform: 'translateX(-3px)', offset: 0.75 },
          { transform: 'translateX(0)' },
        ],
        { duration: 360, easing: 'ease-out' },
      );
    };
    el.addEventListener('mousedown', handleMouseDown);
    return () => el.removeEventListener('mousedown', handleMouseDown);
  }, []);

  return (
    <div ref={ref} className="modal-backdrop" style={{ zIndex: 100 + i }}>
      <ModalIdContext.Provider value={item.id}>{item.node}</ModalIdContext.Provider>
    </div>
  );
}

export function ModalProvider({ children }: Readonly<{ children: ReactNode }>) {
  const [stack, setStack] = useState<StackItem[]>([]);
  const nextId = useRef(0);

  const stackRef = useRef(stack);
  useEffect(() => {
    stackRef.current = stack;
  }, [stack]);

  const closeModal = useCallback((id?: number) => {
    let closed: StackItem | undefined;
    setStack((s) => {
      const top = s.at(-1);
      if (!top || (id !== undefined && top.id !== id)) return s;
      closed = top;
      return s.slice(0, -1);
    });
    closed?.onClose?.();
  }, []);

  const closeAll = useCallback(() => {
    const items = stackRef.current;
    if (items.length === 0) return;
    setStack([]);
    [...items].reverse().forEach((item) => item.onClose?.());
  }, []);

  const openModal = useCallback((node: ReactNode, onClose?: () => void) => {
    const id = nextId.current++;
    setStack((s) => [...s, { id, node, onClose }]);
    return id;
  }, []);

  const replaceModal = useCallback((node: ReactNode, onClose?: () => void) => {
    const top = stackRef.current.at(-1);
    setStack((s) => [...s.slice(0, -1), { id: nextId.current++, node, onClose }]);
    top?.onClose?.();
  }, []);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && !e.defaultPrevented && stackRef.current.length > 0) closeModal();
    };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [closeModal]);

  useEffect(() => {
    document.body.style.overflow = stack.length > 0 ? 'hidden' : '';
    return () => {
      document.body.style.overflow = '';
    };
  }, [stack.length]);

  const contextValue = useMemo(
    () => ({ openModal, replaceModal, closeModal, closeAll }),
    [openModal, replaceModal, closeModal, closeAll],
  );

  return (
    <ModalContext.Provider value={contextValue}>
      {children}
      {stack.map((item, i) =>
        createPortal(<ModalBackdrop key={item.id} item={item} i={i} />, document.body),
      )}
    </ModalContext.Provider>
  );
}

interface ModalProps {
  title?: ReactNode;
  wide?: boolean;
  children: ReactNode;
}

export function Modal({ title, wide, children }: Readonly<ModalProps>) {
  const { t } = useTranslation();
  const { closeModal } = useModal();
  const modalId = useContext(ModalIdContext);
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    ref.current?.focus();
    return () => previous?.focus();
  }, []);

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key !== 'Tab' || !ref.current) return;
    const focusables = ref.current.querySelectorAll<HTMLElement>(
      'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])',
    );
    if (focusables.length === 0) return;
    const first = focusables[0];
    const last = focusables[focusables.length - 1];
    const active = document.activeElement;
    if (e.shiftKey && (active === first || !ref.current.contains(active))) {
      e.preventDefault();
      last.focus();
    } else if (!e.shiftKey && (active === last || !ref.current.contains(active))) {
      e.preventDefault();
      first.focus();
    }
  };

  return (
    <dialog
      ref={ref}
      open
      className={`modal-card${wide ? ' wide' : ''}`}
      aria-modal="true"
      aria-labelledby={title ? titleId : undefined}
      tabIndex={-1}
      onKeyDown={onKeyDown}
    >
      <div className="modal-head">
        {title ? (
          <h2 id={titleId} className="modal-title">
            {title}
          </h2>
        ) : (
          <span />
        )}
        <button
          type="button"
          className="modal-close"
          aria-label={t('modal.close')}
          onClick={() => closeModal(modalId ?? undefined)}
        >
          <svg width="14" height="14" viewBox="0 0 14 14" aria-hidden="true">
            <path
              d="M2 2l10 10M12 2L2 12"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
            />
          </svg>
        </button>
      </div>
      <div className="modal-body">{children}</div>
    </dialog>
  );
}
