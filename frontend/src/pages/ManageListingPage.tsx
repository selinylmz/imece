import { useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { listingApi } from '../api/endpoints';
import AssignmentCard from '../components/AssignmentCard';
import { ActionButton, ErrorBox } from '../components/ui';
import { formatDate, formatMoney, listingStatusLabel } from '../format';

export default function ManageListingPage() {
  const { id } = useParams<{ id: string }>();
  const listing = useQuery({ queryKey: ['listing', id], queryFn: () => listingApi.get(id!) });
  const assignments = useQuery({ queryKey: ['listing-assignments', id], queryFn: () => listingApi.assignments(id!) });

  const refresh = () => {
    listing.refetch();
    assignments.refetch();
  };

  if (listing.isPending) return <p className="muted">Yükleniyor…</p>;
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
            {listingStatusLabel[l.status]} · {formatMoney(l.unitPrice)} / adet · Teslim {formatDate(l.deadline)}
          </p>
        </div>
        <div className="row">
          {l.status === 'Draft' && <ActionButton label="Yayınla" onClick={() => listingApi.publish(l.id).then(refresh)} />}
          {(l.status === 'Draft' || l.status === 'Published') && l.assignedQuantity === 0 && (
            <ActionButton label="İptal et" tone="danger" confirm="İlan iptal edilecek."
              onClick={() => listingApi.cancel(l.id).then(refresh)} />
          )}
          <button className="secondary small" onClick={refresh}>
            Yenile
          </button>
        </div>
      </div>

      <div className="progress big" aria-label="Atanan adet">
        <span style={{ width: `${(l.assignedQuantity / l.totalQuantity) * 100}%` }} />
      </div>
      <p className="muted">
        {l.assignedQuantity} / {l.totalQuantity} adet atandı · {l.remainingQuantity} adet açık
      </p>

      <ErrorBox error={assignments.error} />
      <h2>Başvurular ve atamalar ({active.length})</h2>
      {active.length === 0 && <p className="muted">Henüz başvuru yok.</p>}
      <div className="stack">
        {active.map((a) => (
          <AssignmentCard key={a.id} assignment={a} viewer="Firm" onChanged={refresh} />
        ))}
      </div>

      {closed.length > 0 && (
        <details className="closed">
          <summary>Kapanan başvurular ({closed.length})</summary>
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
