import { useLayoutEffect, useRef } from "react";
import { useLocation } from "react-router-dom";

/**
 * BrowserRouter keeps the previous scroll position on navigation; a visitor opening an
 * album from mid-page would land mid-grid. Start each new page at the top, unless the
 * link targets a section (#hash), which the page scrolls to itself.
 */
export default function ScrollToTop() {
  const { hash, key, state } = useLocation();
  const firstLocation = useRef(true);

  useLayoutEffect(() => {
    const scrollTarget = (state as { scrollTarget?: string } | null)?.scrollTarget;

    if (firstLocation.current) {
      firstLocation.current = false;
      if (hash) {
        window.history.replaceState(window.history.state, "", window.location.pathname + window.location.search);
      }
      window.scrollTo(0, 0);
      return;
    }

    if (!scrollTarget) {
      window.scrollTo(0, 0);
    }
  }, [hash, key, state]);

  return null;
}
