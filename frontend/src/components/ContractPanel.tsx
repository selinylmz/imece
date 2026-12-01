import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import axios from 'axios';
import { contractApi } from '../api/endpoints';
import { formatDateTime } from '../format';
import { ErrorBox, InlineAction } from './ui';

/**
 * Java sözleşme servisiyle konuşan imza paneli. Sözleşme, adet atandıktan sonra RabbitMQ üzerinden
 * asenkron üretildiği için ilk birkaç saniye 404 dönebilir; bu sürede panel otomatik yeniden dener.
 */
export default function ContractPanel({ assignmentId, onSigned }: { assignmentId: string; onSigned: () => void }) {
  const { t } = useTranslation();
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

  if (contract.isPending) return <p className="muted">{t('contract.preparing')}</p>;
  if (contract.isError) return <ErrorBox error={contract.error} />;

  const c = contract.data;
  const signState = (at: string | null) =>
    at ? t('contract.signed_at', { date: formatDateTime(at) }) : t('contract.waiting');

  return (
    <div className="contract">
      <div className="contract-head">
        <strong>{t('contract.title')}</strong>
        <span className="muted">
          {c.templateVersion} · SHA-256 {c.contentHash.slice(0, 12)}…
        </span>
        <button className="link" onClick={() => setOpen((o) => !o)}>
          {open ? t('contract.hide') : t('contract.read')}
        </button>
      </div>
      {open && <pre className="contract-text">{c.content}</pre>}

      <ul className="signatures">
        <li>{t('contract.firm', { state: signState(c.firmSignedAt) })}</li>
        <li>{t('contract.worker', { state: signState(c.workerSignedAt) })}</li>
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
                {t('contract.request_otp')}
              </button>
              <ErrorBox error={otpError} />
            </>
          ) : (
            <>
              {devCode && (
                <p className="hint">
                  {t('contract.dev_code')} <code>{devCode}</code>
                </p>
              )}
              <InlineAction
                label={t('contract.sign')}
                placeholder={t('contract.code_placeholder')}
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
      {c.iHaveSigned && c.status !== 'SIGNED' && <p className="muted">{t('contract.waiting_other')}</p>}
    </div>
  );
}
