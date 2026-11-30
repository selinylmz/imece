import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import axios from 'axios';
import { contractApi } from '../api/endpoints';
import { formatDateTime } from '../format';
import { ErrorBox, InlineAction } from './ui';

/**
 * Java sözleşme servisiyle konuşan imza paneli. Sözleşme, adet atandıktan sonra RabbitMQ üzerinden
 * asenkron üretildiği için ilk birkaç saniye 404 dönebilir; bu sürede panel otomatik yeniden dener.
 */
export default function ContractPanel({ assignmentId, onSigned }: { assignmentId: string; onSigned: () => void }) {
  const [open, setOpen] = useState(false);
  const [devCode, setDevCode] = useState<string | null>(null);
  const [otpSent, setOtpSent] = useState(false);
  const [otpError, setOtpError] = useState<unknown>(null);

  const contract = useQuery({
    queryKey: ['contract', assignmentId],
    queryFn: () => contractApi.byAssignment(assignmentId),
    retry: (count, error) => axios.isAxiosError(error) && error.response?.status === 404 && count < 15,
    retryDelay: 2000,
  });

  if (contract.isPending) return <p className="muted">Sözleşme hazırlanıyor…</p>;
  if (contract.isError) return <ErrorBox error={contract.error} />;

  const c = contract.data;

  return (
    <div className="contract">
      <div className="contract-head">
        <strong>İşe özel eser sözleşmesi</strong>
        <span className="muted">
          {c.templateVersion} · SHA-256 {c.contentHash.slice(0, 12)}…
        </span>
        <button className="link" onClick={() => setOpen((o) => !o)}>
          {open ? 'Metni gizle' : 'Metni oku'}
        </button>
      </div>
      {open && <pre className="contract-text">{c.content}</pre>}

      <ul className="signatures">
        <li>Firma: {c.firmSignedAt ? `imzaladı (${formatDateTime(c.firmSignedAt)})` : 'bekleniyor'}</li>
        <li>İşçi: {c.workerSignedAt ? `imzaladı (${formatDateTime(c.workerSignedAt)})` : 'bekleniyor'}</li>
      </ul>

      {!c.iHaveSigned && (
        <div className="sign-box">
          {!otpSent ? (
            <>
              <button
                onClick={async () => {
                  setOtpError(null);
                  try {
                    const r = await contractApi.requestOtp(c.id);
                    setDevCode(r.devCode);
                    setOtpSent(true);
                  } catch (e) {
                    setOtpError(e);
                  }
                }}
              >
                Okudum, onaylıyorum — SMS kodu gönder
              </button>
              <ErrorBox error={otpError} />
            </>
          ) : (
            <>
              {devCode && (
                <p className="hint">
                  Geliştirme modu: SMS yerine kod burada gösteriliyor → <code>{devCode}</code>
                </p>
              )}
              <InlineAction
                label="İmzala"
                placeholder="6 haneli kod"
                onSubmit={async (code) => {
                  await contractApi.sign(c.id, code);
                  await contract.refetch();
                  onSigned();
                }}
              />
            </>
          )}
        </div>
      )}
      {c.iHaveSigned && c.status !== 'SIGNED' && <p className="muted">Karşı tarafın imzası bekleniyor.</p>}
    </div>
  );
}
