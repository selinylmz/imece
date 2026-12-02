import { Navigate, Route, Routes, useLocation } from 'react-router-dom';
import type { ReactNode } from 'react';
import type { Role } from './api/types';
import { useTranslation } from 'react-i18next';
import { useAuth } from './auth/AuthContext';
import { useSeo } from './seo';
import Layout from './components/Layout';
import LoginPage from './pages/LoginPage';
import RegisterPage from './pages/RegisterPage';
import ListingsPage from './pages/ListingsPage';
import ListingDetailPage from './pages/ListingDetailPage';
import WorkerAssignmentsPage from './pages/WorkerAssignmentsPage';
import FirmListingsPage from './pages/FirmListingsPage';
import CreateListingPage from './pages/CreateListingPage';
import ManageListingPage from './pages/ManageListingPage';
import AdminPage from './pages/AdminPage';
import ForgotPasswordPage from './pages/ForgotPasswordPage';
import LegalPage from './pages/LegalPage';
import LandingPage from './pages/LandingPage';
import WaitlistPage from './pages/WaitlistPage';
import FirmLeadPage from './pages/FirmLeadPage';

function RequireRole({ role, children }: { role: Role; children: ReactNode }) {
  const { t } = useTranslation();
  useSeo({ page: 'private', noindex: true });
  const { user, loading } = useAuth();
  const location = useLocation();
  if (loading) return <p className="muted">{t('common.loading')}</p>;
  // Girişten sonra kullanıcı gitmek istediği sayfaya geri döner.
  if (!user) return <Navigate to="/giris" replace state={{ from: location.pathname }} />;
  if (user.role !== role) return <Navigate to="/" replace />;
  return <>{children}</>;
}

/** Ziyaretçiye tanıtım sayfası, giriş yapmış kullanıcıya kendi çalışma ekranı. */
function Home() {
  const { user, loading } = useAuth();
  if (loading) return null;
  if (!user) return <LandingPage />;
  if (user.role === 'Firm') return <Navigate to="/firma/ilanlar" replace />;
  if (user.role === 'Admin') return <Navigate to="/yonetim" replace />;
  return <Navigate to="/ilanlar" replace />;
}

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Home />} />
        <Route path="giris" element={<LoginPage />} />
        <Route path="kayit" element={<RegisterPage />} />
        <Route path="sifremi-unuttum" element={<ForgotPasswordPage />} />
        <Route path="on-kayit" element={<WaitlistPage />} />
        <Route path="firma-talep" element={<FirmLeadPage />} />
        <Route path="kvkk" element={<LegalPage doc="kvkk" />} />
        <Route path="kullanim-sozlesmesi" element={<LegalPage doc="terms" />} />
        <Route path="ilanlar" element={<ListingsPage />} />
        <Route path="ilanlar/:id" element={<ListingDetailPage />} />
        <Route path="islerim" element={<RequireRole role="Worker"><WorkerAssignmentsPage /></RequireRole>} />
        <Route path="firma/ilanlar" element={<RequireRole role="Firm"><FirmListingsPage /></RequireRole>} />
        <Route path="firma/ilanlar/yeni" element={<RequireRole role="Firm"><CreateListingPage /></RequireRole>} />
        <Route path="firma/ilanlar/:id" element={<RequireRole role="Firm"><ManageListingPage /></RequireRole>} />
        <Route path="yonetim" element={<RequireRole role="Admin"><AdminPage /></RequireRole>} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  );
}
