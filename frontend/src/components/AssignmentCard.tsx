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
  const run = (p: Promise<unknown>) => p.then(onChanged);
  const isFirm = viewer === 'Firm';
  const isWorker = viewer === 'Worker';

  return (
    <article className="card assignment">
      <header>
        <div>
          <h3>{isFirm ? a.workerName : a.listingTitle}</h3>
          <p className="muted">
            {isFirm ? (
              <>
                Puan: <Stars value={a.workerRating} />
              </>
            ) : (
              a.firmName
            )}
          </p>
        </div>
        <div className="badges">
          {a.isLate && <span className="badge bad">Gecikti</span>}
          <StatusBadge status={a.status} />
        </div>
      </header>

      <dl className="facts">
        <div>
          <dt>Taahhüt</dt>
          <dd>{a.requestedQuantity} adet</dd>
        </div>
        {a.assignedQuantity > 0 && (
          <div>
            <dt>Atanan</dt>
            <dd>{a.assignedQuantity} adet</dd>
          </div>
        )}
        <div>
          <dt>Birim</dt>
          <dd>{formatMoney(a.unitPrice)}</dd>
        </div>
        <div>
          <dt>Teslim</dt>
          <dd>{formatDate(a.deadline)}</dd>
        </div>
        {a.payment && (
          <div>
            <dt>Ödeme</dt>
            <dd>
              {a.payment.status === 'Held'
                ? `${formatMoney(isFirm ? a.payment.totalCharged : a.payment.grossAmount)} bloke`
                : isFirm
                  ? `İade: ${formatMoney(a.payment.refundedToFirm)}`
                  : `Ödenen: ${formatMoney(a.payment.releasedToWorker)}`}
            </dd>
          </div>
        )}
      </dl>

      <ul className="trail">
        {a.workerNote && <li>İşçi notu: {a.workerNote}</li>}
        {a.demoReference && <li>Demo: {a.demoReference} ({formatDateTime(a.demoSubmittedAt!)})</li>}
        {a.materialTrackingCode && <li>Malzeme kargo kodu: {a.materialTrackingCode}</li>}
        {a.productTrackingCode && <li>Ürün kargo kodu: {a.productTrackingCode}</li>}
        {a.status === 'Shipped' && a.shippedAt && (
          <li>
            Kabul süresi: kargodan itibaren {a.acceptanceDays} gün. Süre dolunca otomatik kabul edilir.
          </li>
        )}
        {a.acceptedQuantity > 0 && <li>Kabul edilen: {a.acceptedQuantity} adet</li>}
        {a.reviewNote && <li>Firma notu: {a.reviewNote}</li>}
        {a.disputeReason && <li>Uyuşmazlık gerekçesi: {a.disputeReason}</li>}
        {a.resolutionNote && <li>Yönetici kararı: {a.resolutionNote}</li>}
      </ul>

      <div className="actions">
        {/* ---------- Firma aksiyonları ---------- */}
        {isFirm && a.status === 'Applied' && (
          <>
            <ActionButton label="Demo iste" onClick={() => run(assignmentApi.requestDemo(a.id))} />
            <InlineAction label="Reddet" tone="danger" placeholder="Gerekçe"
              onSubmit={(r) => run(assignmentApi.rejectDemo(a.id, r))} />
          </>
        )}
        {isFirm && a.status === 'DemoRequested' && (
          a.demoSubmittedAt ? (
            <>
              <ActionButton label="Demoyu onayla" onClick={() => run(assignmentApi.approveDemo(a.id))} />
              <InlineAction label="Demoyu reddet" tone="danger" placeholder="Gerekçe"
                onSubmit={(r) => run(assignmentApi.rejectDemo(a.id, r))} />
            </>
          ) : (
            <p className="muted">İşçinin demo göndermesi bekleniyor.</p>
          )
        )}
        {isFirm && a.status === 'DemoApproved' && (
          <InlineAction label="Adet ata" type="number" defaultValue={String(a.requestedQuantity)}
            onSubmit={(q) => run(assignmentApi.assign(a.id, Number(q)))} />
        )}
        {isFirm && a.status === 'ContractSigned' && (
          <ActionButton label="Ödemeyi bloke et (escrow)"
            confirm="Tutar + platform komisyonu kartınızdan bloke edilecek. Onaylıyor musunuz?"
            onClick={() => run(assignmentApi.fund(a.id))} />
        )}
        {isFirm && a.status === 'Funded' && (
          <InlineAction label="Malzemeyi kargoladım" placeholder="Kargo takip kodu"
            onSubmit={(v) => run(assignmentApi.shipMaterial(a.id, v))} />
        )}
        {isFirm && a.status === 'Shipped' && (
          <div className="review">
            <ActionButton label={`Tamamını kabul et (${a.assignedQuantity})`}
              onClick={() => run(assignmentApi.review(a.id, a.assignedQuantity, ''))} />
            <ReviewForm assignment={a} onDone={onChanged} />
          </div>
        )}

        {/* ---------- İşçi aksiyonları ---------- */}
        {isWorker && a.status === 'DemoRequested' && !a.demoSubmittedAt && (
          <InlineAction label="Demoyu gönderdim" placeholder="Kargo kodu veya fotoğraf bağlantısı"
            onSubmit={(v) => run(assignmentApi.submitDemo(a.id, v))} />
        )}
        {isWorker && a.status === 'DemoRequested' && a.demoSubmittedAt && (
          <p className="muted">Demonuz firmada, onay bekleniyor.</p>
        )}
        {isWorker && ['Applied', 'DemoRequested', 'DemoApproved'].includes(a.status) && (
          <ActionButton label="Başvuruyu geri çek" tone="secondary" confirm="Başvurunuz kapatılacak."
            onClick={() => run(assignmentApi.withdraw(a.id))} />
        )}
        {isWorker && a.status === 'ContractSigned' && <p className="muted">Firmanın ödemeyi bloke etmesi bekleniyor.</p>}
        {isWorker && a.status === 'Funded' && (
          <p className="muted">Ödeme güvence altında. Firmanın malzemeyi göndermesi bekleniyor.</p>
        )}
        {isWorker && a.status === 'InProduction' && (
          <InlineAction label="Partiyi kargoladım" placeholder="Kargo takip kodu"
            onSubmit={(v) => run(assignmentApi.shipProduct(a.id, v))} />
        )}
        {isWorker && a.status === 'Rejected' && (
          <>
            <InlineAction label="Uyuşmazlık aç" tone="danger" placeholder="Neden itiraz ediyorsunuz?"
              onSubmit={(r) => run(assignmentApi.dispute(a.id, r))} />
            <ActionButton label="Reddi kabul et" tone="secondary"
              onClick={() => run(assignmentApi.acceptRejection(a.id))} />
          </>
        )}

        {/* ---------- Ortak ---------- */}
        {a.status === 'QuantityAssigned' && <ContractPanel assignmentId={a.id} onSigned={onChanged} />}
        {a.canRate && (
          <InlineAction label={isFirm ? 'İşçiyi puanla' : 'Firmayı puanla'} type="number" placeholder="1-5"
            onSubmit={(s) => run(assignmentApi.rate(a.id, Number(s), ''))} />
        )}
      </div>
    </article>
  );
}

function ReviewForm({ assignment: a, onDone }: { assignment: Assignment; onDone: () => void }) {
  return (
    <details>
      <summary>Kısmi kabul / red</summary>
      <InlineAction
        label="Gönder"
        tone="danger"
        placeholder="Kabul edilen adet; gerekçe (örn: 180; 20 adette ilmek kaçığı)"
        onSubmit={async (v) => {
          const [qty, ...rest] = v.split(';');
          await assignmentApi.review(a.id, Number(qty.trim()), rest.join(';').trim());
          onDone();
        }}
      />
    </details>
  );
}
