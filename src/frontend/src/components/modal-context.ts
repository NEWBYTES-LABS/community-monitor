import { createContext, useContext, type ReactNode } from 'react';

export interface StackItem {
  id: number;
  node: ReactNode;
  onClose?: () => void;
}

export interface ModalContextValue {
  openModal: (node: ReactNode, onClose?: () => void) => number;
  replaceModal: (node: ReactNode, onClose?: () => void) => void;
  closeModal: (id?: number) => void;
  closeAll: () => void;
}

export const ModalContext = createContext<ModalContextValue | null>(null);

export const ModalIdContext = createContext<number | null>(null);

export function useModal() {
  const ctx = useContext(ModalContext);
  if (!ctx) throw new Error('useModal outside ModalProvider');
  return ctx;
}
