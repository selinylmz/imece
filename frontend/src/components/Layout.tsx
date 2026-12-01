import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { usePlatform } from '../platform';

export default function Layout() {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  // Landing sayfası kendi tam genişlikteki bölümlerini çizer; diğer sayfalar ortalanmış içerik kutusunda.
  const isLanding = location.pathname === '/' && !user;
  const { preLaunch } = usePlatform();

  return (
    <div className="shell">
      {preLaunch && !user && (
        <div className="announce">
          <span className="announce-pill">Evde iş imkanı</span>
          imece açılışa hazırlanıyor. <Link to="/on-kayit">Ön kayıt ol</Link>, bölgende iş açılınca ilk sen haber al.
        </div>
      )}
      <header className="topbar">
        <NavLink to="/" className="brand">
          imece
        </NavLink>
        <nav>
          {!user && <a href="/#nasil-calisir">Nasıl çalışır</a>}
          {(!user || user.role === 'Worker') && <NavLink to="/ilanlar">{preLaunch ? 'Örnek ilanlar' : 'İlanlar'}</NavLink>}
          {!user && preLaunch && <NavLink to="/firma-talep">Firmalar için</NavLink>}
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
              <NavLink to={preLaunch ? '/on-kayit' : '/kayit'} className="button small">
                {preLaunch ? 'Ön kayıt ol' : 'Kayıt ol'}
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
            <p className="muted small">Evde iş imkanı ve parça başı üretimi güvenle buluşturan platform.</p>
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
