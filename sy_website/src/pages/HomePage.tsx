import { useCallback, useEffect, useState } from "react";
import { useLocation } from "react-router-dom";
import About from "../components/about/About";
import AlbumsSection from "../components/albums/AlbumsSection";
import Hero from "../components/hero/Hero";
import type { Album } from "../models/Album";
import { getAlbums } from "../services/AlbumService";

export default function HomePage({ canScrollToSection }: { canScrollToSection: boolean }) {
  const { hash, key, state } = useLocation();
  const [albums, setAlbums] = useState<Album[] | null>(null);

  const scrollToHash = useCallback(() => {
    if (!canScrollToSection) return;
    const scrollTarget = (state as { scrollTarget?: string } | null)?.scrollTarget;
    if (!scrollTarget) return;
    document.getElementById(scrollTarget)?.scrollIntoView({ behavior: "smooth" });
  }, [canScrollToSection, state]);

  useEffect(() => {
    document.title = "Syella Pinheiro — Fotografia de Mulheres e Famílias";

    let active = true;
    getAlbums()
      .then((result) => {
        if (active) setAlbums(result);
      })
      .catch((error: unknown) => {
        console.error(error);
        if (active) setAlbums([]);
      });

    return () => {
      active = false;
    };
  }, []);

  // Navbar links like "/#about" arrive here from other pages: scroll to the section.
  // `key` changes on every navigation, so clicking the same link again scrolls again.
  useEffect(() => {
    scrollToHash();
  }, [scrollToHash, key, hash]);

  return (
    <>
      <Hero />
      <AlbumsSection albums={albums} onSettled={scrollToHash} />
      <About />
    </>
  );
}
