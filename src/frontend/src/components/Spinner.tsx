import { Loader2 } from 'lucide-react';

export function Spinner({
  size = 16,
  className = '',
}: Readonly<{ size?: number; className?: string }>) {
  return (
    <Loader2
      size={size}
      strokeWidth={2.25}
      className={className ? `spinner ${className}` : 'spinner'}
      aria-hidden="true"
    />
  );
}

export function LoadingBlock({ label }: Readonly<{ label?: string }>) {
  return (
    <output className="loading-block" aria-live="polite">
      <Spinner size={18} />
      {label && <span>{label}</span>}
    </output>
  );
}
