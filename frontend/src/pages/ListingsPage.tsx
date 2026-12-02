import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Trans, useTranslation } from 'react-i18next';
import { listingApi } from '../api/endpoints';
import { ListingCover } from '../components/ListingImages';
import { ErrorBox, Stars } from '../components/ui';
import { formatDate, formatMoney } from '../format';
import { usePlatform } from '../platform';
import { useSeo } from '../seo';

export default function ListingsPage() {
  const { t } = useTranslation();
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');
  const { preLaunch, categories } = usePlatform();
  useSeo({ page: 'listings' });

  const listings = useQuery({
    queryKey: ['listings', search, category],
    queryFn: () => listingApi.search({ search: search || undefined, category: category || undefined }),
  });

  return (
    <>
      {preLaunch && (
        <div className="hint sample-note">
          <Trans i18nKey="listings.sample_note" components={{ strong: <strong />, lnk: <Link to="/on-kayit" /> }} />
        </div>
      )}
      <div className="page-head">
        <h1>{preLaunch ? t('listings.title_sample') : t('listings.title_live')}</h1>
        <div className="filters">
          <input
            placeholder={t('listings.search_placeholder')}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select value={category} onChange={(e) => setCategory(e.target.value)}>
            <option value="">{t('category.all')}</option>
            {categories.map((c) => (
              <option key={c} value={c}>
                {t(`category.${c}`, { defaultValue: c })}
              </option>
            ))}
          </select>
        </div>
      </div>

      <ErrorBox error={listings.error} />
      {listings.isPending && <p className="muted">{t('common.loading')}</p>}
      {listings.data?.length === 0 && <p className="muted">{t('listings.empty')}</p>}

      <div className="grid">
        {listings.data?.map((l) => (
          <Link key={l.id} to={`/ilanlar/${l.id}`} className="card listing">
            <ListingCover imageIds={l.imageIds} title={l.title} category={l.category} />
            <span className="tag">{t(`category.${l.category}`, { defaultValue: l.category })}</span>
            {preLaunch && <span className="tag sample">{t('common.sample_listing')}</span>}
            <h3>{l.title}</h3>
            <p className="muted">
              {preLaunch ? t('common.sample_firm') : l.firmName} · <Stars value={preLaunch ? null : l.firmRating} />
            </p>
            <div className="price">{t('common.per_unit', { price: formatMoney(l.unitPrice) })}</div>
            <div className="progress" aria-label={t('listings.assigned_label')}>
              <span style={{ width: `${(l.assignedQuantity / l.totalQuantity) * 100}%` }} />
            </div>
            <p className="muted small">
              {t('listings.remaining_of_total', { remaining: l.remainingQuantity, total: l.totalQuantity })} ·{' '}
              {t('common.deadline_on', { date: formatDate(l.deadline) })}
            </p>
          </Link>
        ))}
      </div>
    </>
  );
}
