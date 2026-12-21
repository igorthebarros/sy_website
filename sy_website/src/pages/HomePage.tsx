import { useEffect } from "react";
import { useLocation } from "react-router-dom";
import About from "../components/about/About";
import AlbumsSection from "../components/albums/AlbumsSection";
import Gallery from "../components/gallery/Gallery";
import Hero from "../components/hero/Hero";

/** Home: the work (albums) comes right after the Hero, before About. */
export default function HomePage() {
  const { hash } = useLocation();

  useEffect(() => {
    document.title = "Syella Pinheiro — Fotografia de Casamentos, Aniversários e Infantil";
  }, []);

  // Navbar links like "/#about" arrive here from other pages: scroll to the section.
  useEffect(() => {
    if (!hash) return;
    document.getElementById(hash.slice(1))?.scrollIntoView({ behavior: "smooth" });
  }, [hash]);

  return (
    <>
      <Hero />
      <AlbumsSection />
      <About />
      <Gallery />
    </>
  );
}
