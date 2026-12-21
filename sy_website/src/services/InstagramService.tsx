import { apiUrl } from "../config";
import type { InstagramPost } from "../models/InstagramPost";

export async function getInstagramPosts(): Promise<InstagramPost[]> {
  const response = await fetch(apiUrl("/instagram/posts"));

  if (!response.ok) {
    throw new Error("Failed to fetch Instagram posts");
  }

  const data = await response.json();

  // Handle both wrapped and direct payloads
  return data.data ?? data;
}