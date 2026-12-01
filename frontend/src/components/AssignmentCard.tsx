import { useTranslation } from 'react-i18next';
import { assignmentApi } from '../api/endpoints';
import type { Assignment, Role } from '../api/types';
import { formatDate, formatDateTime, formatMoney } from '../format';
import ContractPanel from './ContractPanel';
import { ActionButton, InlineAction, StatusBadge, Stars } from './ui';

interface Props {
  assignment: Assignment;
  viewer: Role;
  onChanged: () => void;
}

/**
 * Bir atamanın özetini ve görüntüleyen tarafın o durumda yapabileceği aksiyonları gösterir.
 * Hangi aksiyonun hangi durumda görüneceği, backend'deki durum makinesini birebir izler.
 */
export default function AssignmentCard({ assignment: a, viewer, onChanged }: Props) {
  const { t } = useTranslation();
  const run = (p: Promise<unknown>) => p.then(onChanged);
  const isFirm = viewer === 'Firm';
  const isWorker = viewer === 'Worker';
  const tr = (key: string, opts: Record<string, unknown> = {}) => t(`assignment.${key}`, opts);

  return (
    <article className="card assignment">
      <header>
        <div>
          <h3>{isFirm ? a.workerName : a.listingTitle}</h3>
          <p className="muted">
            {isFirm ? (
              <>
                {tr('rating')} <Stars value={a.workerRating} />
              </>
            ) : (
              a.firmName
            )}
          </p>
        </div>
        <div className="badges">
          {a.isLate && <span className="badge bad">{tr('late')}</span>}
          <StatusBadge status={a.status} />
        </div>
      </header>

      <dl className="facts">
        <div>
          <dt>{tr('committed')}</dt>
          <dd>{t('common.units', { count: a.requestedQuantity })}</dd>
        </div>
        {a.assignedQuantity > 0 && (
          <div>
            <dt>{tr('assigned')}</dt>
            <dd>{t('common.units', { count: a.assignedQuantity })}</dd>
          </div>
        )}
        <div>
          <dt>{tr('unit')}</dt>
          <dd>{formatMoney(a.unitPrice)}</dd>
        </div>
        <div>
          <dt>{tr('deadline')}</dt>
          <dd>{formatDate(a.deadline)}</dd>
        </div>
        {a.payment && (
          <div>
            <dt>{tr('payment')}</dt>
            <dd>
              {a.payment.status === 'Held'
                ? tr('payment_held', { amount: formatMoney(isFirm ? a.payment.totalCharged : a.payment.grossAmount) })
                : isFirm
                  ? tr('payment_refund', { amount: formatMoney(a.payment.refundedToFirm) })
                  : tr('payment_paid', { amount: formatMoney(a.payment.releasedToWorker) })}
            </dd>
          </div>
        )}
      </dl>

      <ul className="trail">
        {a.workerNote && <li>{tr('trail.worker_note', { note: a.workerNote })}</li>}
        {a.demoReference && (
          <li>{tr('trail.demo', { ref: a.demoReference, date: formatDateTime(a.demoSubmittedAt!) })}</li>
        )}
        {a.materialTrackingCode && <li>{tr('trail.material', { code: a.materialTrackingCode })}</li>}
        {a.productTrackingCode && <li>{tr('trail.product', { code: a.productTrackingCode })}</li>}
        {a.status === 'Shipped' && a.shippedAt && <li>{tr('trail.acceptance', { days: a.acceptanceDays })}</li>}
        {a.acceptedQuantity > 0 && <li>{tr('trail.accepted', { count: a.acceptedQuantity })}</li>}
        {a.reviewNote && <li>{tr('trail.firm_note', { note: a.reviewNote })}</li>}
        {a.disputeReason && <li>{tr('trail.dispute', { reason: a.disputeReason })}</li>}
        {a.resolutionNote && <li>{tr('trail.resolution', { note: a.resolutionNote })}</li>}
      </ul>

      <div className="actions">
        {/* ---------- Firma aksiyonları ---------- */}
        {isFirm && a.status === 'Applied' && (
          <>
            <ActionButton label={tr('actions.request_demo')} onClick={() => run(assignmentApi.requestDemo(a.id))} />
            <InlineAction label={tr('actions.reject')} tone="danger" placeholder={tr('actions.reason')}
              onSubmit={(r) => run(assignmentApi.rejectDemo(a.id, r))} />
          </>
        )}
        {isFirm && a.status === 'DemoRequested' && (
          a.demoSubmittedAt ? (
            <>
              <ActionButton label={tr('actions.approve_demo')} onClick={() => run(assignmentApi.approveDemo(a.id))} />
              <InlineAction label={tr('actions.reject_demo')} tone="danger" placeholder={tr('actions.reason')}
                onSubmit={(r) => run(assignmentApi.rejectDemo(a.id, r))} />
            </>
          ) : (
            <p className="muted">{tr('actions.waiting_demo')}</p>
          )
        )}
        {isFirm && a.status === 'DemoApproved' && (
          <InlineAction label={tr('actions.assign')} type="number" defaultValue={String(a.requestedQuantity)}
            onSubmit={(q) => run(assignmentApi.assign(a.id, Number(q)))} />
        )}
        {isFirm && a.status === 'ContractSigned' && (
          <ActionButton label={tr('actions.fund')} confirm={tr('actions.fund_confirm')}
            onClick={() => run(assignmentApi.fund(a.id))} />
        )}
        {isFirm && a.status === 'Funded' && (
          <InlineAction label={tr('actions.ship_material')} placeholder={tr('actions.tracking_code')}
            onSubmit={(v) => run(assignmentApi.shipMaterial(a.id, v))} />
        )}
        {isFirm && a.status === 'Shipped' && (
          <div className="review">
            <ActionButton label={tr('actions.accept_all', { count: a.assignedQuantity })}
              onClick={() => run(assignmentApi.review(a.id, a.assignedQuantity, ''))} />
            <ReviewForm assignment={a} onDone={onChanged} />
          </div>
        )}

        {/* ---------- İşçi aksiyonları ---------- */}
        {isWorker && a.status === 'DemoRequested' && !a.demoSubmittedAt && (
          <InlineAction label={tr('actions.submit_demo')} placeholder={tr('actions.demo_placeholder')}
            onSubmit={(v) => run(assignmentApi.submitDemo(a.id, v))} />
        )}
        {isWorker && a.status === 'DemoRequested' && a.demoSubmittedAt && (
          <p className="muted">{tr('actions.demo_waiting_firm')}</p>
        )}
        {isWorker && ['Applied', 'DemoRequested', 'DemoApproved'].includes(a.status) && (
          <ActionButton label={tr('actions.withdraw')} tone="secondary" confirm={tr('actions.withdraw_confirm')}
            onClick={() => run(assignmentApi.withdraw(a.id))} />
        )}
        {isWorker && a.status === 'ContractSigned' && <p className="muted">{tr('actions.waiting_fund')}</p>}
        {isWorker && a.status === 'Funded' && <p className="muted">{tr('actions.funded_waiting_material')}</p>}
        {isWorker && a.status === 'InProduction' && (
          <InlineAction label={tr('actions.ship_product')} placeholder={tr('actions.tracking_code')}
            onSubmit={(v) => run(assignmentApi.shipProduct(a.id, v))} />
        )}
        {isWorker && a.status === 'Rejected' && (
          <>
            <InlineAction label={tr('actions.dispute')} tone="danger" placeholder={tr('actions.dispute_placeholder')}
              onSubmit={(r) => run(assignmentApi.dispute(a.id, r))} />
            <ActionButton label={tr('actions.accept_rejection')} tone="secondary"
              onClick={() => run(assignmentApi.acceptRejection(a.id))} />
          </>
        )}

        {/* ---------- Ortak ---------- */}
        {a.status === 'QuantityAssigned' && <ContractPanel assignmentId={a.id} onSigned={onChanged} />}
        {a.canRate && (
          <InlineAction label={isFirm ? tr('actions.rate_worker') : tr('actions.rate_firm')} type="number" placeholder="1-5"
            onSubmit={(s) => run(assignmentApi.rate(a.id, Number(s), ''))} />
        )}
      </div>
    </article>
  );
}

function ReviewForm({ assignment: a, onDone }: { assignment: Assignment; onDone: () => void }) {
  const { t } = useTranslation();
  return (
    <details>
      <summary>{t('assignment.actions.partial')}</summary>
      <InlineAction
        label={t('common.send')}
        tone="danger"
        placeholder={t('assignment.actions.partial_placeholder')}
        onSubmit={async (v) => {
          const [qty, ...rest] = v.split(';');
          await assignmentApi.review(a.id, Number(qty.trim()), rest.join(';').trim());
          onDone();
        }}
      />
    </details>
  );
}
