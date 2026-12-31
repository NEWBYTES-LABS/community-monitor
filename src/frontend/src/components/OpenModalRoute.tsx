import { useEffect, useRef } from 'react';
import { useNavigate, useParams } from 'react-router-dom';

import { useAppModals, type LegalDocKey } from './useAppModals';

const LEGAL_KEYS = new Set<LegalDocKey>(['privacy', 'terms', 'cookies']);

export function OpenModalRoute({ modal }: Readonly<{ modal: 'login' | 'register' | 'legal' }>) {
  const navigate = useNavigate();
  const { doc } = useParams();
  const { openLogin, openRegister, openLegal } = useAppModals();
  const fired = useRef(false);

  useEffect(() => {
    if (fired.current) return;
    fired.current = true;
    if (modal === 'login') openLogin();
    else if (modal === 'register') openRegister();
    else if (LEGAL_KEYS.has(doc as LegalDocKey)) openLegal(doc as LegalDocKey);
    navigate('/', { replace: true });
  }, [modal, doc, navigate, openLogin, openRegister, openLegal]);

  return null;
}
