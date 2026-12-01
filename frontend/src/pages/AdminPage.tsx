import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { adminApi } from '../api/endpoints';
import GrowthDashboard from '../components/GrowthDashboard';
import { ActionButton, ErrorBox, InlineAction } from '../components/ui';
import { formatDate, formatMoney } from '../format';

type Tab = 'growth' | 'operations';

export default function AdminPage() {
  const { t } = useTranslation();
  const [tab, setTab] = useState<Tab>('growth');

  return (
    <>
      <div className="page-head">
        <h1>{t('admin.title')}</h1>
        <div className="switch-plain" role="tablist">
          <button role="tab" aria-selected={tab === 'growth'} onClick={() => setTab('growth')}>
            {t('admin.tab_growth')}
          </button>
          <button role="tab" aria-selected={tab === 'operations'} onClick={() => setTab('operations')}>
            {t('admin.tab_operations')}
          </button>
        </div>
      </div>
      {tab === 'growth' ? <GrowthDashboard /> : <Operations />}
    </>
  );
}

function Operations() {
  const { t } = useTranslation();
  const firms = useQuery({ queryKey: ['pending-firms'], queryFn: adminApi.pendingFirms });
  const disputes = useQuery({ queryKey: ['disputes'], queryFn: adminApi.disputes });

  return (
    <>
      <section>
        <h2>{t('admin.pending_firms')}</h2>
        <ErrorBox error={firms.error} />
        {firms.data?.length === 0 && <p className="muted">{t('admin.no_pending')}</p>}
        {firms.data && firms.data.length > 0 && (
          <table className="table">
            <thead>
              <tr>
                <th>{t('admin.col_firm')}</th>
                <th>{t('admin.col_contact')}</th>
                <th>{t('admin.col_tax')}</th>
                <th>{t('admin.col_phone')}</th>
                <th>{t('admin.col_registered')}</th>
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
                    <ActionButton label={t('admin.approve')} onClick={() => adminApi.approveFirm(f.id).then(() => firms.refetch())} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section>
        <h2>{t('admin.disputes')}</h2>
        <ErrorBox error={disputes.error} />
        {disputes.data?.length === 0 && <p className="muted">{t('admin.no_disputes')}</p>}
        <div className="stack">
          {disputes.data?.map((d) => (
            <article key={d.id} className="card">
              <h3>{d.listingTitle}</h3>
              <p className="muted">
                {t('admin.dispute_meta', {
                  firm: d.firmName,
                  worker: d.workerName,
                  count: d.assignedQuantity,
                  amount: formatMoney(d.assignedQuantity * d.unitPrice),
                })}
              </p>
              <p>
                <strong>{t('admin.firm_reason')}</strong> {d.reviewNote}
              </p>
              <p>
                <strong>{t('admin.worker_reason')}</strong> {d.disputeReason}
              </p>
              <div className="row">
                <InlineAction label={t('admin.worker_wins')} placeholder={t('admin.decision_note')}
                  onSubmit={(n) => adminApi.resolve(d.id, true, n).then(() => disputes.refetch())} />
                <InlineAction label={t('admin.firm_wins')} tone="danger" placeholder={t('admin.decision_note')}
                  onSubmit={(n) => adminApi.resolve(d.id, false, n).then(() => disputes.refetch())} />
              </div>
            </article>
          ))}
        </div>
      </section>
    </>
  );
}
