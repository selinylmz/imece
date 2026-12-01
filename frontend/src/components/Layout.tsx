import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';
import { useAuth } from '../auth/AuthContext';
import { usePlatform } from '../platform';
import LanguageSwitcher from './LanguageSwitcher';
import Logo from './Logo';

export default function Layout() {
  const { t } = useTranslation();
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
          <span className="announce-pill">{t('announce.pill')}</span>
          <Trans i18nKey="announce.text" components={{ lnk: <Link to="/on-kayit" /> }} />
        </div>
      )}
      <header className="topbar">
        <NavLink to="/" className="brand" aria-label="imece">
          <Logo height={40} />
        </NavLink>
        <nav>
          {!user && <a href="/#nasil-calisir">{t('nav.how_it_works')}</a>}
          {(!user || user.role === 'Worker') && <NavLink to="/ilanlar">{t('nav.listings')}</NavLink>}
          {!user && preLaunch && <NavLink to="/firma-talep">{t('nav.for_firms')}</NavLink>}
          {user?.role === 'Worker' && <NavLink to="/islerim">{t('nav.my_jobs')}</NavLink>}
          {user?.role === 'Firm' && <NavLink to="/firma/ilanlar">{t('nav.my_listings')}</NavLink>}
          {user?.role === 'Firm' && <NavLink to="/firma/ilanlar/yeni">{t('nav.new_listing')}</NavLink>}
          {user?.role === 'Admin' && <NavLink to="/yonetim">{t('nav.admin')}</NavLink>}
        </nav>
        <div className="session">
          <LanguageSwitcher />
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
                {t('nav.logout')}
              </button>
            </>
          ) : (
            <>
              <NavLink to="/giris">{t('nav.login')}</NavLink>
              <NavLink to={preLaunch ? '/on-kayit' : '/kayit'} className="button small">
                {preLaunch ? t('nav.pre_register') : t('nav.register')}
              </NavLink>
            </>
          )}
        </div>
      </header>
      {user?.role === 'Firm' && !user.isApproved && <div className="banner">{t('firm_pending_banner')}</div>}
      <main className={isLanding ? '' : 'content'}>
        <Outlet />
      </main>
      <footer className="footer">
        <div className="footer-inner">
          <div>
            <Logo height={34} />
            <p className="muted small">{t('footer.tagline')}</p>
          </div>
          <nav>
            <Link to="/ilanlar">{t('footer.listings')}</Link>
            <Link to="/kvkk">{t('footer.kvkk')}</Link>
            <Link to="/kullanim-sozlesmesi">{t('footer.terms')}</Link>
          </nav>
          <p className="muted small">{t('footer.legal')}</p>
        </div>
      </footer>
    </div>
  );
}
