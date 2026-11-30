import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export default function Layout() {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  // Landing sayfası kendi tam genişlikteki bölümlerini çizer; diğer sayfalar ortalanmış içerik kutusunda.
  const isLanding = location.pathname === '/' && !user;

  return (
    <div className="shell">
      <header className="topbar">
        <NavLink to="/" className="brand">
          imece
        </NavLink>
        <nav>
          {!user && <a href="/#nasil-calisir">Nasıl çalışır</a>}
          {(!user || user.role === 'Worker') && <NavLink to="/ilanlar">İlanlar</NavLink>}
          {user?.role === 'Worker' && <NavLink to="/islerim">İşlerim</NavLink>}
          {user?.role === 'Firm' && <NavLink to="/firma/ilanlar">İlanlarım</NavLink>}
          {user?.role === 'Firm' && <NavLink to="/firma/ilanlar/yeni">Yeni ilan</NavLink>}
          {user?.role === 'Admin' && <NavLink to="/yonetim">Yönetim</NavLink>}
        </nav>
        <div className="session">
          {user ? (
            <>
              <span className="avatar" aria-hidden="true">
                {user.displayName.charAt(0)}
              </span>
              <span className="muted">{user.displayName}</span>
              <button
                className="link"
                onClick={async () => {
                  await signOut();
                  navigate('/');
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
      <main className={isLanding ? '' : 'content'}>
        <Outlet />
      </main>
      <footer className="footer">
        <div className="footer-inner">
          <div>
            <span className="brand">imece</span>
            <p className="muted small">Parça başı üretimi güvenle buluşturan platform.</p>
          </div>
          <nav>
            <Link to="/ilanlar">İlanlar</Link>
            <Link to="/kvkk">KVKK aydınlatma metni</Link>
            <Link to="/kullanim-sozlesmesi">Kullanım sözleşmesi</Link>
          </nav>
          <p className="muted small">Ödemeler lisanslı ödeme kuruluşu aracılığıyla yapılır. © 2026 imece</p>
        </div>
      </footer>
    </div>
  );
}
