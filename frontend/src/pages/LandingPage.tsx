import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { listingApi } from '../api/endpoints';
import { ListingCover } from '../components/ListingImages';
import { formatDate, formatMoney } from '../format';
import { usePlatform } from '../platform';
import { organizationLd, useSeo, websiteLd } from '../seo';
import './landing.css';

type Audience = 'worker' | 'firm';
type Step = { title: string; body: string };
type CompareRow = { topic: string; before: string; after: string };
type Faq = { q: string; a: string };

// Kategori değerleri veritabanındaki anahtarlardır; ekrandaki adları dil dosyasından gelir (category.*).
const categories = [
  { key: 'Örgü', icon: '🧶' },
  { key: 'Paketleme', icon: '📦' },
  { key: 'Organizasyon', icon: '🎀' },
  { key: 'Tekstil', icon: '🧵' },
  { key: 'Montaj', icon: '🔩' },
  { key: 'El sanatı', icon: '✂️' },
];

export default function LandingPage() {
  const { t, i18n } = useTranslation();
  const [audience, setAudience] = useState<Audience>('worker');
  const listings = useQuery({ queryKey: ['landing-listings'], queryFn: () => listingApi.search({}) });
  const { preLaunch } = usePlatform();
  // Ön kayıt döneminde butonlar gerçek kayıt yerine ön kayıt ve firma talep formuna gider.
  const workerCta = preLaunch ? '/on-kayit' : '/kayit?tur=uretici';
  const firmCta = preLaunch ? '/firma-talep' : '/kayit?tur=firma';

  const steps = t(`landing.how.${audience}`, { returnObjects: true }) as Step[];
  const comparison = t('landing.compare.rows', { returnObjects: true }) as CompareRow[];
  const faqs = t('landing.faq.items', { returnObjects: true }) as Faq[];

  useSeo({
    page: 'home',
    jsonLd: {
      '@context': 'https://schema.org',
      '@graph': [
        organizationLd(),
        websiteLd(i18n.language),
        {
          '@type': 'FAQPage',
          mainEntity: faqs.map((f) => ({ '@type': 'Question', name: f.q, acceptedAnswer: { '@type': 'Answer', text: f.a } })),
        },
      ],
    },
  });

  return (
    <div className="landing">
      {/* ---------- Açık ilanlar (gerçek veri) ---------- */}
      <section className="wrap listings-top">
        <div className="section-head">
          <div>
            <h2>{preLaunch ? t('landing.listings.title_sample') : t('landing.listings.title_live')}</h2>
            <p className="muted">
              {preLaunch ? t('landing.listings.subtitle_sample') : t('landing.listings.subtitle_live')}
            </p>
          </div>
          <Link to="/ilanlar">{t('landing.listings.see_all')}</Link>
        </div>
        <div className="categories">
          {categories.map((c) => (
            <Link key={c.key} to="/ilanlar" className="category">
              <span>{c.icon}</span>
              {t(`category.${c.key}`)}
            </Link>
          ))}
        </div>
        <div className="grid">
          {listings.data?.slice(0, 3).map((l) => (
            <Link key={l.id} to={`/ilanlar/${l.id}`} className="card listing">
              <ListingCover imageIds={l.imageIds} title={l.title} category={l.category} />
              <span className="tag">{t(`category.${l.category}`, { defaultValue: l.category })}</span>
              {preLaunch && <span className="tag sample">{t('common.sample_listing')}</span>}
              <h3>{l.title}</h3>
              <p className="muted small">{preLaunch ? t('common.sample_firm') : l.firmName}</p>
              <div className="price">{t('common.per_unit', { price: formatMoney(l.unitPrice) })}</div>
              <div className="progress">
                <span style={{ width: `${(l.assignedQuantity / l.totalQuantity) * 100}%` }} />
              </div>
              <p className="muted small">
                {t('landing.listings.remaining', { count: l.remainingQuantity })} ·{' '}
                {t('common.deadline_on', { date: formatDate(l.deadline) })}
              </p>
            </Link>
          ))}
          {listings.data?.length === 0 && <p className="muted">{t('landing.listings.empty')}</p>}
        </div>
      </section>

      {/* ---------- Hero ---------- */}
      <section className="hero">
        <div className="wrap hero-grid">
          <div>
            <span className="eyebrow">{preLaunch ? t('landing.hero.eyebrow_pre') : t('landing.hero.eyebrow_live')}</span>
            <h1>
              {t('landing.hero.title_line1')}
              <br />
              <em>{t('landing.hero.title_line2')}</em>
            </h1>
            <p className="lead">{t('landing.hero.lead')}</p>
            <div className="cta-row">
              <Link to={workerCta} className="button big">
                {t('landing.hero.cta_worker')}
              </Link>
              <Link to={firmCta} className="button big secondary">
                {t('landing.hero.cta_firm')}
              </Link>
            </div>
            <p className="muted small">{preLaunch ? t('landing.hero.note_pre') : t('landing.hero.note_live')}</p>
          </div>

          <div className="hero-visual" aria-hidden="true">
            <div className="mock listing-mock">
              <span className="tag">{t('landing.hero.mock_category')}</span>
              <strong>{t('landing.hero.mock_title')}</strong>
              <span className="muted small">{t('landing.hero.mock_firm')}</span>
              <div className="mock-price">{t('landing.hero.mock_price')}</div>
              <div className="progress">
                <span style={{ width: '61%' }} />
              </div>
              <span className="muted small">{t('landing.hero.mock_progress')}</span>
            </div>
            <div className="mock chip-mock pay">
              <span className="dot good" /> {t('landing.hero.mock_paid')}
            </div>
            <div className="mock chip-mock sign">
              <span className="dot info" /> {t('landing.hero.mock_signed')}
            </div>
          </div>
        </div>
      </section>

      {/* ---------- Vaatler ---------- */}
      <section className="wrap promises">
        <div>
          <span className="promise-icon">🔒</span>
          <h3>{t('landing.promises.escrow_title')}</h3>
          <p>{t('landing.promises.escrow_body')}</p>
        </div>
        <div>
          <span className="promise-icon">✍️</span>
          <h3>{t('landing.promises.contract_title')}</h3>
          <p>{t('landing.promises.contract_body')}</p>
        </div>
        <div>
          <span className="promise-icon">⚖️</span>
          <h3>{t('landing.promises.dispute_title')}</h3>
          <p>{t('landing.promises.dispute_body')}</p>
        </div>
      </section>

      {/* ---------- Nasıl çalışır ---------- */}
      <section className="band" id="nasil-calisir">
        <div className="wrap">
          <h2>{t('landing.how.title')}</h2>
          <div className="switch" role="tablist">
            <button role="tab" aria-selected={audience === 'worker'} onClick={() => setAudience('worker')}>
              {t('landing.how.tab_worker')}
            </button>
            <button role="tab" aria-selected={audience === 'firm'} onClick={() => setAudience('firm')}>
              {t('landing.how.tab_firm')}
            </button>
          </div>
          <ol className="step-cards">
            {steps.map((s, i) => (
              <li key={s.title}>
                <span className="step-no">{i + 1}</span>
                <h3>{s.title}</h3>
                <p>{s.body}</p>
              </li>
            ))}
          </ol>
        </div>
      </section>

      {/* ---------- Karşılaştırma ---------- */}
      <section className="band">
        <div className="wrap">
          <h2>{t('landing.compare.title')}</h2>
          <p className="muted">{t('landing.compare.subtitle')}</p>
          <div className="compare">
            <div className="compare-row head">
              <span />
              <span>{t('landing.compare.col_groups')}</span>
              <span>{t('landing.compare.col_imece')}</span>
            </div>
            {comparison.map((r) => (
              <div className="compare-row" key={r.topic}>
                <strong>{r.topic}</strong>
                <span className="before">{r.before}</span>
                <span className="after">✓ {r.after}</span>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* ---------- SSS ---------- */}
      <section className="wrap faq">
        <h2>{t('landing.faq.title')}</h2>
        {faqs.map((f) => (
          <details key={f.q}>
            <summary>{f.q}</summary>
            <p>{f.a}</p>
          </details>
        ))}
      </section>

      {/* ---------- Son çağrı ---------- */}
      <section className="final-cta">
        <div className="wrap">
          <h2>{t('landing.final.title')}</h2>
          <div className="cta-row center">
            <Link to={workerCta} className="button big light">
              {t('landing.final.cta_worker')}
            </Link>
            <Link to={firmCta} className="button big outline-light">
              {t('landing.final.cta_firm')}
            </Link>
          </div>
        </div>
      </section>
    </div>
  );
}
