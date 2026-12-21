import { useEffect } from "react";
import { useLocation } from "react-router-dom";

/**
 * BrowserRouter keeps the previous scroll position on navigation; a visitor opening an
 * album from mid-page would land mid-grid. Start each new page at the top, unless the
 * link targets a section (#hash), which the page scrolls to itself.
 */
export default function ScrollToTop() {
  const { hash, key } = useLocation();

  // `key` changes on every navigation, including "/#about" -> "/" (same page, hash removed),
  // so the brand link also brings the visitor back to the top.
  useEffect(() => {
    if (!hash) {
      window.scrollTo(0, 0);
    }
  }, [hash, key]);

  return null;
}
