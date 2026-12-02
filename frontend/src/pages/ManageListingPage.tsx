import { useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { listingApi } from '../api/endpoints';
import AssignmentCard from '../components/AssignmentCard';
import ListingImageEditor from '../components/ListingImageEditor';
import { ActionButton, ErrorBox } from '../components/ui';
import { formatDate, formatMoney } from '../format';

export default function ManageListingPage() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const listing = useQuery({ queryKey: ['listing', id], queryFn: () => listingApi.get(id!) });
  const assignments = useQuery({ queryKey: ['listing-assignments', id], queryFn: () => listingApi.assignments(id!) });

  const refresh = () => {
    listing.refetch();
    assignments.refetch();
  };

  if (listing.isPending) return <p className="muted">{t('common.loading')}</p>;
  if (listing.isError) return <ErrorBox error={listing.error} />;
  const l = listing.data;

  const active = assignments.data?.filter((a) => !['Closed', 'Refunded'].includes(a.status)) ?? [];
  const closed = assignments.data?.filter((a) => ['Closed', 'Refunded'].includes(a.status)) ?? [];

  return (
    <>
      <div className="page-head">
        <div>
          <h1>{l.title}</h1>
          <p className="muted">
            {t('firm.manage.meta', {
              status: t(`status.listing.${l.status}`),
              price: formatMoney(l.unitPrice),
              date: formatDate(l.deadline),
            })}
          </p>
        </div>
        <div className="row">
          {l.status === 'Draft' && (
            <ActionButton label={t('firm.manage.publish')} onClick={() => listingApi.publish(l.id).then(refresh)} />
          )}
          {(l.status === 'Draft' || l.status === 'Published') && l.assignedQuantity === 0 && (
            <ActionButton label={t('firm.manage.cancel')} tone="danger" confirm={t('firm.manage.cancel_confirm')}
              onClick={() => listingApi.cancel(l.id).then(refresh)} />
          )}
          <button className="secondary small" onClick={refresh}>
            {t('common.refresh')}
          </button>
        </div>
      </div>

      <div className="progress big" aria-label={t('firm.manage.assigned_label')}>
        <span style={{ width: `${(l.assignedQuantity / l.totalQuantity) * 100}%` }} />
      </div>
      <p className="muted">
        {t('firm.manage.progress', { assigned: l.assignedQuantity, total: l.totalQuantity, remaining: l.remainingQuantity })}
      </p>

      {['Draft', 'Published', 'Full'].includes(l.status) && <ListingImageEditor key={l.id} listing={l} onSaved={refresh} />}

      <ErrorBox error={assignments.error} />
      <h2>{t('firm.manage.applications', { count: active.length })}</h2>
      {active.length === 0 && <p className="muted">{t('firm.manage.empty')}</p>}
      <div className="stack">
        {active.map((a) => (
          <AssignmentCard key={a.id} assignment={a} viewer="Firm" onChanged={refresh} />
        ))}
      </div>

      {closed.length > 0 && (
        <details className="closed">
          <summary>{t('firm.manage.closed', { count: closed.length })}</summary>
          <div className="stack">
            {closed.map((a) => (
              <AssignmentCard key={a.id} assignment={a} viewer="Firm" onChanged={refresh} />
            ))}
          </div>
        </details>
      )}
    </>
  );
}
