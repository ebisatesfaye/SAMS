import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * Highlights newly created/imported table rows and scrolls smoothly to the first
 * matching row once data loading completes.
 */
export function useRowHighlight(ready = true, durationMs = 3500) {
  const containerRef = useRef(null);
  const [highlightedIds, setHighlightedIds] = useState([]);
  const [pendingScrollId, setPendingScrollId] = useState(null);

  const highlightRows = useCallback((ids) => {
    const validIds = (ids ?? []).filter((id) => id !== undefined && id !== null);
    if (validIds.length === 0) return;
    setHighlightedIds(validIds);
    setPendingScrollId(validIds[0]);
  }, []);

  useEffect(() => {
    if (highlightedIds.length === 0) return undefined;
    const timer = window.setTimeout(() => setHighlightedIds([]), durationMs);
    return () => window.clearTimeout(timer);
  }, [highlightedIds, durationMs]);

  useEffect(() => {
    if (!ready || pendingScrollId === null) return undefined;

    const frame = window.requestAnimationFrame(() => {
      const container = containerRef.current;
      if (container) {
        const rowSelector = `[data-row-id="${CSS.escape(String(pendingScrollId))}"]`;
        const target = container.querySelector(rowSelector) ?? container;
        target.scrollIntoView({ behavior: 'smooth', block: 'center' });
      }
      setPendingScrollId(null);
    });

    return () => window.cancelAnimationFrame(frame);
  }, [ready, pendingScrollId]);

  return { containerRef, highlightedIds, highlightRows };
}
