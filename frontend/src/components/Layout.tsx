import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export default function Layout() {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();

  return (
    <div className="shell">
      <header className="topbar">
        <NavLink to="/" className="brand">
          imece
        </NavLink>
        <nav>
          {(!user || user.role === 'Worker') && <NavLink to="/ilanlar">İlanlar</NavLink>}
          {user?.role === 'Worker' && <NavLink to="/islerim">İşlerim</NavLink>}
          {user?.role === 'Firm' && <NavLink to="/firma/ilanlar">İlanlarım</NavLink>}
          {user?.role === 'Firm' && <NavLink to="/firma/ilanlar/yeni">Yeni ilan</NavLink>}
          {user?.role === 'Admin' && <NavLink to="/yonetim">Yönetim</NavLink>}
        </nav>
        <div className="session">
          {user ? (
            <>
              <span className="muted">{user.displayName}</span>
              <button
                className="link"
                onClick={async () => {
                  await signOut();
                  navigate('/giris');
                }}
              >
                Çıkış
              </button>
            </>
          ) : (
            <>
              <NavLink to="/giris">Giriş</NavLink>
              <NavLink to="/kayit" className="button small">
                Kayıt ol
              </NavLink>
            </>
          )}
        </div>
      </header>
      {user?.role === 'Firm' && !user.isApproved && (
        <div className="banner">Firma hesabınız yönetici onayı bekliyor. Onaydan sonra ilan açabilirsiniz.</div>
      )}
      <main className="content">
        <Outlet />
      </main>
    </div>
  );
}
