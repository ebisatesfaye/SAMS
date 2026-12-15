import { useEffect, useRef, useState } from 'react';
import Button from './Button';

/**
 * Renders a single button when there is 1 action, or a compact dropdown menu
 * positioned relative to the viewport when there are 2+ actions.
 */
export default function ActionMenu({ items = [], label = 'Actions' }) {
  const visibleItems = items.filter(Boolean);
  const [open, setOpen] = useState(false);
  const [menuPos, setMenuPos] = useState({ top: 0, right: 0, openUp: false });
  const triggerRef = useRef(null);
  const menuRef = useRef(null);

  useEffect(() => {
    if (!open) return undefined;

    function updatePosition() {
      const el = triggerRef.current;
      if (!el) return;
      const rect = el.getBoundingClientRect();
      const spaceBelow = window.innerHeight - rect.bottom;
      const estimatedHeight = Math.min(260, visibleItems.length * 40 + 16);
      const openUp = spaceBelow < estimatedHeight && rect.top > estimatedHeight;
      setMenuPos({
        top: openUp ? rect.top - 6 : rect.bottom + 6,
        right: Math.max(12, window.innerWidth - rect.right),
        openUp,
      });
    }

    updatePosition();

    function handleMouseDown(event) {
      if (
        triggerRef.current?.contains(event.target) ||
        menuRef.current?.contains(event.target)
      ) {
        return;
      }
      setOpen(false);
    }

    function handleKeyDown(event) {
      if (event.key === 'Escape') {
        setOpen(false);
      }
    }

    function handleScrollOrResize() {
      setOpen(false);
    }

    document.addEventListener('mousedown', handleMouseDown);
    window.addEventListener('keydown', handleKeyDown);
    window.addEventListener('scroll', handleScrollOrResize, true);
    window.addEventListener('resize', handleScrollOrResize);
    return () => {
      document.removeEventListener('mousedown', handleMouseDown);
      window.removeEventListener('keydown', handleKeyDown);
      window.removeEventListener('scroll', handleScrollOrResize, true);
      window.removeEventListener('resize', handleScrollOrResize);
    };
  }, [open, visibleItems.length]);

  if (visibleItems.length === 0) return null;

  if (visibleItems.length === 1) {
    const [single] = visibleItems;
    return (
      <Button
        type="button"
        variant={single.variant || 'secondary'}
        disabled={single.disabled}
        onClick={single.onClick}
      >
        {single.label}
      </Button>
    );
  }

  return (
    <div className="action-menu-wrapper">
      <button
        ref={triggerRef}
        type="button"
        className={`btn btn-secondary action-menu-trigger ${open ? 'open' : ''}`}
        aria-haspopup="menu"
        aria-expanded={open}
        onClick={() => setOpen((prev) => !prev)}
      >
        <span>{label}</span>
        <svg
          width="14"
          height="14"
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2.2"
          strokeLinecap="round"
          strokeLinejoin="round"
          aria-hidden="true"
        >
          <polyline points="6 9 12 15 18 9" />
        </svg>
      </button>

      {open && (
        <div
          ref={menuRef}
          className="action-menu-popover"
          role="menu"
          style={{
            top: `${menuPos.top}px`,
            right: `${menuPos.right}px`,
            transform: menuPos.openUp ? 'translateY(-100%)' : 'none',
          }}
        >
          {visibleItems.map((item) => (
            <button
              key={item.key || item.label}
              type="button"
              role="menuitem"
              disabled={item.disabled}
              className={`action-menu-item ${item.tone === 'primary' ? 'primary' : ''} ${item.tone === 'danger' ? 'danger' : ''}`}
              onClick={() => {
                setOpen(false);
                item.onClick?.();
              }}
            >
              {item.label}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
