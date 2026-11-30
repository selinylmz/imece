import { Navigate, Route, Routes } from 'react-router-dom';
import type { ReactNode } from 'react';
import type { Role } from './api/types';
import { useAuth } from './auth/AuthContext';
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

function RequireRole({ role, children }: { role: Role; children: ReactNode }) {
  const { user, loading } = useAuth();
  if (loading) return <p className="muted">Yükleniyor…</p>;
  if (!user) return <Navigate to="/giris" replace />;
  if (user.role !== role) return <Navigate to="/" replace />;
  return <>{children}</>;
}

function Home() {
  const { user, loading } = useAuth();
  if (loading) return null;
  if (user?.role === 'Firm') return <Navigate to="/firma/ilanlar" replace />;
  if (user?.role === 'Admin') return <Navigate to="/yonetim" replace />;
  return <Navigate to="/ilanlar" replace />;
}

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Home />} />
        <Route path="giris" element={<LoginPage />} />
        <Route path="kayit" element={<RegisterPage />} />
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
