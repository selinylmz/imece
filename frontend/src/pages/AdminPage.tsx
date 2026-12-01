import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { adminApi } from '../api/endpoints';
import GrowthDashboard from '../components/GrowthDashboard';
import { ActionButton, ErrorBox, InlineAction } from '../components/ui';
import { formatDate, formatMoney } from '../format';

type Tab = 'growth' | 'operations';

export default function AdminPage() {
  const [tab, setTab] = useState<Tab>('growth');

  return (
    <>
      <div className="page-head">
        <h1>Yönetim</h1>
        <div className="switch-plain" role="tablist">
          <button role="tab" aria-selected={tab === 'growth'} onClick={() => setTab('growth')}>
            Talep paneli
          </button>
          <button role="tab" aria-selected={tab === 'operations'} onClick={() => setTab('operations')}>
            Operasyon
          </button>
        </div>
      </div>
      {tab === 'growth' ? <GrowthDashboard /> : <Operations />}
    </>
  );
}

function Operations() {
  const firms = useQuery({ queryKey: ['pending-firms'], queryFn: adminApi.pendingFirms });
  const disputes = useQuery({ queryKey: ['disputes'], queryFn: adminApi.disputes });

  return (
    <>
      <section>
        <h2>Onay bekleyen firmalar</h2>
        <ErrorBox error={firms.error} />
        {firms.data?.length === 0 && <p className="muted">Onay bekleyen firma yok.</p>}
        {firms.data && firms.data.length > 0 && (
          <table className="table">
            <thead>
              <tr>
                <th>Firma</th>
                <th>Yetkili</th>
                <th>VKN</th>
                <th>Telefon</th>
                <th>Kayıt</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {firms.data.map((f) => (
                <tr key={f.id}>
                  <td>{f.companyName}</td>
                  <td>{f.fullName}</td>
                  <td>{f.taxNumber}</td>
                  <td>{f.phoneNumber}</td>
                  <td>{formatDate(f.createdAt)}</td>
                  <td>
                    <ActionButton label="Onayla" onClick={() => adminApi.approveFirm(f.id).then(() => firms.refetch())} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section>
        <h2>Uyuşmazlıklar</h2>
        <ErrorBox error={disputes.error} />
        {disputes.data?.length === 0 && <p className="muted">Açık uyuşmazlık yok.</p>}
        <div className="stack">
          {disputes.data?.map((d) => (
            <article key={d.id} className="card">
              <h3>{d.listingTitle}</h3>
              <p className="muted">
                {d.firmName} ↔ {d.workerName} · {d.assignedQuantity} adet ·{' '}
                {formatMoney(d.assignedQuantity * d.unitPrice)}
              </p>
              <p>
                <strong>Firma gerekçesi:</strong> {d.reviewNote}
              </p>
              <p>
                <strong>İşçi itirazı:</strong> {d.disputeReason}
              </p>
              <div className="row">
                <InlineAction label="İşçi haklı" placeholder="Karar notu"
                  onSubmit={(n) => adminApi.resolve(d.id, true, n).then(() => disputes.refetch())} />
                <InlineAction label="Firma haklı" tone="danger" placeholder="Karar notu"
                  onSubmit={(n) => adminApi.resolve(d.id, false, n).then(() => disputes.refetch())} />
              </div>
            </article>
          ))}
        </div>
      </section>
    </>
  );
}
