import { useEffect } from "react";
import { useLocation } from "react-router-dom";

type PageMetadata = {
  title: string;
  description: string;
  imageUrl?: string | null;
  noindex?: boolean;
};

function setMeta(attribute: "name" | "property", key: string, content: string | null | undefined): void {
  let element = document.head.querySelector<HTMLMetaElement>(`meta[${attribute}="${key}"]`);
  if (!content) {
    element?.remove();
    return;
  }

  if (!element) {
    element = document.createElement("meta");
    element.setAttribute(attribute, key);
    document.head.append(element);
  }

  element.content = content;
}

export function usePageMetadata({ title, description, imageUrl, noindex = false }: PageMetadata): void {
  const { pathname } = useLocation();

  useEffect(() => {
    const canonicalUrl = `${window.location.origin}${pathname}`;
    document.title = title;
    setMeta("name", "description", description);
    setMeta("property", "og:title", title);
    setMeta("property", "og:description", description);
    setMeta("property", "og:type", "website");
    setMeta("property", "og:url", canonicalUrl);
    setMeta("property", "og:image", imageUrl);

    let canonical = document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (!canonical) {
      canonical = document.createElement("link");
      canonical.rel = "canonical";
      document.head.append(canonical);
    }
    canonical.href = canonicalUrl;

    if (noindex) {
      setMeta("name", "robots", "noindex,follow");
    } else {
      setMeta("name", "robots", null);
    }
  }, [description, imageUrl, noindex, pathname, title]);
}
