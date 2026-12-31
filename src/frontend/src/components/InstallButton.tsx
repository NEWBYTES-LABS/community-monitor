import { useTranslation } from 'react-i18next';

import { useInstallPrompt } from '../pwa/useInstallPrompt';

const DownloadIcon = (
  <svg width="20" height="20" viewBox="0 0 20 20" aria-hidden="true">
    <path
      d="M10 3v9m0 0l-3.5-3.5M10 12l3.5-3.5M4 15.5h12"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
      fill="none"
    />
  </svg>
);

interface InstallButtonProps {
  className?: string;
  iconOnly?: boolean;
  withIcon?: boolean;
  onClick?: () => void;
}

export function InstallButton({
  className = 'btn btn-ghost',
  iconOnly = false,
  withIcon = false,
  onClick,
}: Readonly<InstallButtonProps>) {
  const { t } = useTranslation();
  const { canInstall, promptInstall } = useInstallPrompt();

  if (!canInstall) return null;

  return (
    <button
      type="button"
      className={className}
      aria-label={t('nav.installApp')}
      title={iconOnly ? t('nav.installApp') : undefined}
      onClick={() => {
        void promptInstall();
        onClick?.();
      }}
    >
      {(iconOnly || withIcon) && DownloadIcon}
      {!iconOnly && t('nav.installApp')}
    </button>
  );
}
