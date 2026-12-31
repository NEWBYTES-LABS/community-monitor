import {
  useCallback,
  useEffect,
  useId,
  useRef,
  useState,
  type CSSProperties,
  type ReactNode,
} from 'react';
import { createPortal } from 'react-dom';

export interface SelectOption {
  value: string;
  label: string;
}

interface Props {
  value: string;
  options: SelectOption[];
  onChange: (value: string) => void;
  ariaLabel: string;
  icon?: ReactNode;
  className?: string;
}

const PADDING = 8;
const GAP = 4;
const DEFAULT_MAX_HEIGHT = 256;

function computeVerticalPosition(
  rect: DOMRect,
  vh: number,
): Pick<CSSProperties, 'top' | 'bottom' | 'maxHeight'> {
  const spaceBelow = vh - rect.bottom - PADDING;
  const spaceAbove = rect.top - PADDING;
  const openUpward = spaceBelow < 180 && spaceAbove > spaceBelow;
  const availableSpace = openUpward ? spaceAbove : spaceBelow;
  const maxHeight = Math.min(DEFAULT_MAX_HEIGHT, Math.max(80, availableSpace - GAP));

  if (openUpward) {
    return {
      bottom: vh - rect.top + GAP,
      top: 'auto',
      maxHeight,
    };
  }

  return {
    top: rect.bottom + GAP,
    bottom: 'auto',
    maxHeight,
  };
}

function computeHorizontalPosition(
  rect: DOMRect,
  vw: number,
  isFormStack: boolean,
): Pick<CSSProperties, 'left' | 'right' | 'width' | 'minWidth' | 'maxWidth'> {
  const width = isFormStack && rect.width > 0 ? rect.width : undefined;
  const minWidth = rect.width > 0 ? rect.width : undefined;
  const maxWidth = Math.min(vw - PADDING * 2, Math.max(rect.width > 0 ? rect.width : 200, 320));

  const expectedWidth = width ?? minWidth ?? 160;
  const alignRight =
    rect.left + expectedWidth > vw - PADDING || (vw - rect.left < 200 && !isFormStack);

  return {
    width,
    minWidth,
    maxWidth,
    left: alignRight ? 'auto' : Math.max(PADDING, rect.left),
    right: alignRight ? Math.max(PADDING, vw - rect.right) : 'auto',
  };
}

function computeDropdownStyle(trigger: HTMLElement, isFormStack: boolean): CSSProperties {
  const rect = trigger.getBoundingClientRect();
  return {
    position: 'fixed',
    zIndex: 1000,
    boxSizing: 'border-box',
    ...computeVerticalPosition(rect, window.innerHeight),
    ...computeHorizontalPosition(rect, window.innerWidth, isFormStack),
  };
}

function isScrolledOutOfView(rect: DOMRect): boolean {
  return (
    rect.bottom < 0 ||
    rect.top > window.innerHeight ||
    rect.right < 0 ||
    rect.left > window.innerWidth
  );
}

function getOptionClassName(isSelected: boolean, isActive: boolean): string {
  if (isSelected && isActive) {
    return 'select-option selected active';
  }
  if (isSelected) {
    return 'select-option selected';
  }
  if (isActive) {
    return 'select-option active';
  }
  return 'select-option';
}

export function Select({ value, options, onChange, ariaLabel, icon, className }: Readonly<Props>) {
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(-1);
  const [dropdownStyle, setDropdownStyle] = useState<CSSProperties>({
    position: 'fixed',
    zIndex: 1000,
  });

  const rootRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const listRef = useRef<HTMLUListElement>(null);
  const listId = useId();

  const selected = options.find((o) => o.value === value);

  const getSelectedIndex = useCallback(() => {
    return Math.max(
      0,
      options.findIndex((o) => o.value === value),
    );
  }, [options, value]);

  const close = useCallback(() => {
    setOpen(false);
    setActive(-1);
  }, []);

  const pick = useCallback(
    (v: string) => {
      onChange(v);
      close();
    },
    [onChange, close],
  );

  const updatePosition = useCallback(() => {
    const trigger = triggerRef.current;
    if (!trigger?.isConnected) {
      close();
      return;
    }

    const rect = trigger.getBoundingClientRect();
    const hasDimensions = rect.width > 0 || rect.height > 0;
    if (hasDimensions && isScrolledOutOfView(rect)) {
      close();
      return;
    }

    const isFormStack = Boolean(rootRef.current?.closest('.form-stack'));
    setDropdownStyle(computeDropdownStyle(trigger, isFormStack));
  }, [close]);

  useEffect(() => {
    if (open) {
      updatePosition();
    }
  }, [open, updatePosition]);

  useEffect(() => {
    if (!open) {
      return undefined;
    }

    const onScroll = (e: Event) => {
      if (
        listRef.current &&
        e.target instanceof Node &&
        (e.target === listRef.current || listRef.current.contains(e.target))
      ) {
        return;
      }
      updatePosition();
    };

    const onResize = () => {
      updatePosition();
    };

    const onDown = (e: MouseEvent | TouchEvent) => {
      if (
        e.target instanceof Node &&
        (rootRef.current?.contains(e.target) || listRef.current?.contains(e.target))
      ) {
        return;
      }
      close();
    };

    window.addEventListener('scroll', onScroll, true);
    window.addEventListener('resize', onResize);
    document.addEventListener('mousedown', onDown);
    document.addEventListener('touchstart', onDown, { passive: true });

    return () => {
      window.removeEventListener('scroll', onScroll, true);
      window.removeEventListener('resize', onResize);
      document.removeEventListener('mousedown', onDown);
      document.removeEventListener('touchstart', onDown);
    };
  }, [open, close, updatePosition]);

  useEffect(() => {
    if (open && active >= 0) {
      listRef.current?.children[active]?.scrollIntoView?.({ block: 'nearest' });
    }
  }, [open, active]);

  const toggle = () => {
    if (open) {
      close();
    } else {
      setActive(getSelectedIndex());
      setOpen(true);
    }
  };

  const handleClosedKeyDown = (e: React.KeyboardEvent) => {
    if (['ArrowDown', 'ArrowUp', 'Enter', ' '].includes(e.key)) {
      e.preventDefault();
      setActive(getSelectedIndex());
      setOpen(true);
    }
  };

  const handleOpenKeyDown = (e: React.KeyboardEvent) => {
    switch (e.key) {
      case 'Escape':
        e.preventDefault();
        e.stopPropagation();
        close();
        break;
      case 'ArrowDown':
        e.preventDefault();
        setActive((a) => Math.min(a + 1, options.length - 1));
        break;
      case 'ArrowUp':
        e.preventDefault();
        setActive((a) => Math.max(a - 1, 0));
        break;
      case 'Enter':
      case ' ':
        e.preventDefault();
        if (active >= 0 && active < options.length) {
          pick(options[active].value);
        }
        break;
      case 'Tab':
        close();
        break;
      default:
        break;
    }
  };

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (!open) {
      handleClosedKeyDown(e);
      return;
    }
    handleOpenKeyDown(e);
  };

  return (
    <div ref={rootRef} className={className ? `select ${className}` : 'select'}>
      <button
        ref={triggerRef}
        type="button"
        className="select-trigger"
        onKeyDown={onKeyDown}
        aria-label={ariaLabel}
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={open ? listId : undefined}
        aria-activedescendant={open && active >= 0 ? `${listId}-opt-${active}` : undefined}
        onClick={toggle}
      >
        {icon}
        <span className="select-value">{selected?.label ?? value}</span>
        <svg
          className={open ? 'select-chevron up' : 'select-chevron'}
          width="10"
          height="6"
          viewBox="0 0 10 6"
          aria-hidden="true"
        >
          <path d="M1 1l4 4 4-4" stroke="currentColor" strokeWidth="1.5" fill="none" />
        </svg>
      </button>
      {open &&
        createPortal(
          <ul
            ref={listRef}
            id={listId}
            className="select-list"
            data-select-portal="true"
            role="listbox"
            aria-label={ariaLabel}
            style={dropdownStyle}
          >
            {options.map((o, i) => (
              <li
                key={o.value}
                id={`${listId}-opt-${i}`}
                role="option"
                aria-selected={o.value === value}
                className={getOptionClassName(o.value === value, i === active)}
                onMouseEnter={() => setActive(i)}
                onMouseDown={(e) => {
                  e.preventDefault();
                  pick(o.value);
                }}
                onClick={() => pick(o.value)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    pick(o.value);
                  }
                }}
              >
                {o.label}
              </li>
            ))}
          </ul>,
          document.body,
        )}
    </div>
  );
}
