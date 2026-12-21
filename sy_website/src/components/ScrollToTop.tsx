import { useEffect } from "react";
import { useLocation } from "react-router-dom";

/**
 * BrowserRouter keeps the previous scroll position on navigation; a visitor opening an
 * album from mid-page would land mid-grid. Start each new page at the top, unless the
 * link targets a section (#hash), which the page scrolls to itself.
 */
export default function ScrollToTop() {
  const { pathname, hash } = useLocation();

  useEffect(() => {
    if (!hash) {
      window.scrollTo(0, 0);
    }
    // Only page changes should reset the position.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pathname]);

  return null;
}
