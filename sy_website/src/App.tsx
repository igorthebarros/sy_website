import { useState } from "react";
import { Navigate, Route, Routes, useLocation, useNavigationType } from "react-router-dom";
import { AnalyticsConsentProvider } from "./analytics/AnalyticsConsent";
import Navbar from "./components/navbar/Navbar";
import Footer from './components/footer/Footer';
import ScrollToTop from "./components/ScrollToTop";
import HomePage from "./pages/HomePage";
import AlbumsPage from "./pages/AlbumsPage";
import AlbumPage from "./pages/AlbumPage";
import PrivacyPolicy from "./pages/PrivacyPolicy";

export default function App() {
  const { key } = useLocation();
  const navigationType = useNavigationType();
  const [initialLocationKey] = useState(key);
  const canScrollToSection =
    navigationType !== "POP" || key !== initialLocationKey;

  return (
    <AnalyticsConsentProvider>
      <ScrollToTop />
      <Navbar />
      <Routes>
        <Route path="/" element={<HomePage canScrollToSection={canScrollToSection} />} />
        <Route path="/albums" element={<AlbumsPage />} />
        <Route path="/albums/:id" element={<AlbumPage />} />
        <Route path="/privacy" element={<PrivacyPolicy />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
      <Footer />
    </AnalyticsConsentProvider>
  );
}
