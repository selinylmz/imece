import { useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Trans, useTranslation } from 'react-i18next';
import { listingApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ListingGallery } from '../components/ListingImages';
import { ErrorBox, Field, Stars } from '../components/ui';
import { imageUrl } from '../images';
import { siteUrl } from '../seo';
import { formatDate, formatMoney } from '../format';
import { usePlatform } from '../platform';
import { useSeo } from '../seo';

export default function ListingDetailPage() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();
  const listing = useQuery({ queryKey: ['listing', id], queryFn: () => listingApi.get(id!) });
  const { preLaunch } = usePlatform();

  const d = listing.data;
  useSeo({
    page: 'listing_detail',
    values: d ? { title: d.title, price: formatMoney(d.unitPrice), date: formatDate(d.deadline) } : { title: '', price: '', date: '' },
    // Ön kayıt döneminde ilanlar örnektir: arama motoruna gerçek iş ilanı gibi sunulmaz (Google bunu yanıltıcı sayar).
    noindex: preLaunch || !d,
    // Gerçek ilanlar Google'ın iş ilanı sonuçlarında çıkabilsin diye JobPosting işaretlemesi (yalnızca canlı modda).
    jsonLd:
      d && !preLaunch
        ? {
            '@context': 'https://schema.org',
            '@type': 'JobPosting',
            title: d.title,
            description: `${d.description}\n\n${d.qualityCriteria}`,
            datePosted: d.createdAt,
            validThrough: d.deadline,
            employmentType: 'CONTRACTOR',
            jobLocationType: 'TELECOMMUTE',
            applicantLocationRequirements: { '@type': 'Country', name: 'Türkiye' },
            hiringOrganization: { '@type': 'Organization', name: d.firmName },
            ...(d.imageIds.length ? { image: d.imageIds.map((i) => siteUrl + imageUrl(i)) } : {}),
            directApply: true,
          }
        : null,
  });

  const [quantity, setQuantity] = useState(0);
  const [note, setNote] = useState('');
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  if (listing.isPending) return <p className="muted">{t('common.loading')}</p>;
  if (listing.isError) return <ErrorBox error={listing.error} />;
  const l = listing.data;
  const qty = quantity || l.minPerWorker;

  async function apply(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await listingApi.apply(l.id, qty, note);
      navigate('/islerim');
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="detail">
      <section className="card">
        <ListingGallery imageIds={l.imageIds} title={l.title} credits={l.imageCredits} />
        <span className="tag">{t(`category.${l.category}`, { defaultValue: l.category })}</span>
        <h1>{l.title}</h1>
        <p className="muted">
          {preLaunch ? t('common.sample_firm') : l.firmName} · <Stars value={preLaunch ? null : l.firmRating} />{' '}
          {l.city && `· ${l.city}`}
        </p>
        <p>{l.description}</p>

        <dl className="facts">
          <div>
            <dt>{t('listing_detail.unit_price')}</dt>
            <dd>{formatMoney(l.unitPrice)}</dd>
          </div>
          <div>
            <dt>{t('listing_detail.open_quantity')}</dt>
            <dd>
              {l.remainingQuantity} / {l.totalQuantity}
            </dd>
          </div>
          <div>
            <dt>{t('listing_detail.per_worker')}</dt>
            <dd>{t('listing_detail.per_worker_value', { min: l.minPerWorker, max: l.maxPerWorker })}</dd>
          </div>
          <div>
            <dt>{t('listing_detail.deadline')}</dt>
            <dd>{formatDate(l.deadline)}</dd>
          </div>
          <div>
            <dt>{t('listing_detail.shipping')}</dt>
            <dd>{l.shippingPayer === 'Firm' ? t('listing_detail.shipping_firm') : t('listing_detail.shipping_worker')}</dd>
          </div>
          <div>
            <dt>{t('listing_detail.acceptance')}</dt>
            <dd>{t('listing_detail.acceptance_value', { count: l.acceptanceDays })}</dd>
          </div>
        </dl>

        <h3>{t('listing_detail.quality')}</h3>
        <p>{l.qualityCriteria}</p>
        {l.recipeUrl && (
          <p>
            <a href={l.recipeUrl} target="_blank" rel="noreferrer">
              {t('listing_detail.recipe')}
            </a>
          </p>
        )}
      </section>

      {preLaunch ? (
        <aside className="card">
          <span className="tag sample">{t('common.sample_listing')}</span>
          <h2>{t('listing_detail.sample_title')}</h2>
          <p className="muted small">{t('listing_detail.sample_body')}</p>
          <Link className="button" to={`/on-kayit?ilan=${l.id}&kategori=${encodeURIComponent(l.category)}`}>
            {t('listing_detail.sample_cta')}
          </Link>
        </aside>
      ) : (
        <aside className="card">
          <h2>{t('listing_detail.apply_title')}</h2>
          <p className="muted small">{t('listing_detail.apply_body')}</p>
          {!user && (
            <p>
              <Trans i18nKey="listing_detail.login_to_apply" components={{ lnk: <Link to="/giris" /> }} />
            </p>
          )}
          {user?.role === 'Worker' && (
            <form className="form" onSubmit={apply}>
              <Field label={t('listing_detail.quantity')}>
                <input
                  type="number"
                  min={l.minPerWorker}
                  max={Math.min(l.maxPerWorker, l.remainingQuantity)}
                  value={qty}
                  onChange={(e) => setQuantity(Number(e.target.value))}
                />
              </Field>
              <p className="price">{t('listing_detail.estimated', { amount: formatMoney(qty * l.unitPrice) })}</p>
              <Field label={t('listing_detail.note')}>
                <textarea value={note} onChange={(e) => setNote(e.target.value)} rows={3} />
              </Field>
              <ErrorBox error={error} />
              <button disabled={busy}>{busy ? t('common.sending') : t('listing_detail.submit')}</button>
            </form>
          )}
        </aside>
      )}
    </div>
  );
}
