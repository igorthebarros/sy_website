/**
 * Builds an absolute API URL from a path such as "/api/albums".
 * Reads VITE_API_URL at call time and tolerates a trailing slash in it.
 */
export function apiUrl(path: string): string {
  const base = String(import.meta.env.VITE_API_URL ?? "").replace(/\/+$/, "");
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  return `${base}${normalizedPath}`;
}

// Contact channels (open question O1 in markdowns/open-questions-photographer.md).
export const WHATSAPP_URL = "https://wa.me/5541988258888";
export const INSTAGRAM_URL = "https://instagram.com/syellapinheiro.co";
export const CONTACT_EMAIL = "syellapinheiro@gmail.com";
