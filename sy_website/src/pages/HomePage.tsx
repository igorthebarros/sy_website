import { useCallback, useEffect } from "react";
import { useLocation } from "react-router-dom";
import About from "../components/about/About";
import AlbumsSection from "../components/albums/AlbumsSection";
import Gallery from "../components/gallery/Gallery";
import Hero from "../components/hero/Hero";

/** Home: the work (albums) comes right after the Hero, before About. */
export default function HomePage() {
  const { hash, key } = useLocation();

  const scrollToHash = useCallback(() => {
    if (!hash) return;
    document.getElementById(hash.slice(1))?.scrollIntoView({ behavior: "smooth" });
  }, [hash]);

  useEffect(() => {
    document.title = "Syella Pinheiro — Fotografia de Casamentos, Aniversários e Infantil";
  }, []);

  // Navbar links like "/#about" arrive here from other pages: scroll to the section.
  // `key` changes on every navigation, so clicking the same link again scrolls again.
  useEffect(() => {
    scrollToHash();
  }, [scrollToHash, key]);

  return (
    <>
      <Hero />
      {/* The albums appear after their request finishes and push later sections down:
          scroll to the requested section again once they have settled. */}
      <AlbumsSection onSettled={scrollToHash} />
      <About />
      <Gallery />
    </>
  );
}
