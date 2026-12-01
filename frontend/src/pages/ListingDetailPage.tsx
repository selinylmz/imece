import { useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { listingApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ErrorBox, Field, Stars } from '../components/ui';
import { formatDate, formatMoney } from '../format';
import { usePlatform } from '../platform';

export default function ListingDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();
  const listing = useQuery({ queryKey: ['listing', id], queryFn: () => listingApi.get(id!) });
  const { preLaunch } = usePlatform();

  const [quantity, setQuantity] = useState(0);
  const [note, setNote] = useState('');
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  if (listing.isPending) return <p className="muted">Yükleniyor…</p>;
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
        <span className="tag">{l.category}</span>
        <h1>{l.title}</h1>
        <p className="muted">
          {preLaunch ? 'Örnek firma' : l.firmName} · <Stars value={preLaunch ? null : l.firmRating} />{' '}
          {l.city && `· ${l.city}`}
        </p>
        <p>{l.description}</p>

        <dl className="facts">
          <div>
            <dt>Birim ücret</dt>
            <dd>{formatMoney(l.unitPrice)}</dd>
          </div>
          <div>
            <dt>Açık adet</dt>
            <dd>
              {l.remainingQuantity} / {l.totalQuantity}
            </dd>
          </div>
          <div>
            <dt>Kişi başı</dt>
            <dd>
              {l.minPerWorker}–{l.maxPerWorker} adet
            </dd>
          </div>
          <div>
            <dt>Teslim</dt>
            <dd>{formatDate(l.deadline)}</dd>
          </div>
          <div>
            <dt>Kargo</dt>
            <dd>{l.shippingPayer === 'Firm' ? 'Firma öder' : 'Üretici öder'}</dd>
          </div>
          <div>
            <dt>Kabul süresi</dt>
            <dd>{l.acceptanceDays} gün</dd>
          </div>
        </dl>

        <h3>Kalite kriteri</h3>
        <p>{l.qualityCriteria}</p>
        {l.recipeUrl && (
          <p>
            <a href={l.recipeUrl} target="_blank" rel="noreferrer">
              Tarif / reçete dosyası
            </a>
          </p>
        )}
      </section>

      {preLaunch ? (
        <aside className="card">
          <span className="tag sample">Örnek ilan</span>
          <h2>Bu evde iş imkanı ilgini çekiyor mu?</h2>
          <p className="muted small">
            Bu bir örnek ilandır; platform açılış hazırlığında. Ön kayıt olursan bölgende bu tür bir iş açıldığında sana
            SMS veya WhatsApp ile ilk biz haber veririz. Ücretsizdir, seni hiçbir şeye bağlamaz.
          </p>
          <Link
            className="button"
            to={`/on-kayit?ilan=${l.id}&kategori=${encodeURIComponent(l.category)}`}
          >
            Ön kayıt ol
          </Link>
        </aside>
      ) : (
      <aside className="card">
        <h2>Başvur</h2>
        <p className="muted small">
          Başvurunuzdan sonra firma sizden bir demo isteyebilir. Demo onaylanınca adet atanır ve sözleşmeyi SMS
          koduyla imzalarsınız. Ödeme, siz üretime başlamadan önce güvence altına alınır.
        </p>
        {!user && (
          <p>
            Başvurmak için <Link to="/giris">giriş yapın</Link>.
          </p>
        )}
        {user?.role === 'Worker' && (
          <form className="form" onSubmit={apply}>
            <Field label="Kaç adet yapabilirsiniz?">
              <input
                type="number"
                min={l.minPerWorker}
                max={Math.min(l.maxPerWorker, l.remainingQuantity)}
                value={qty}
                onChange={(e) => setQuantity(Number(e.target.value))}
              />
            </Field>
            <p className="price">Tahmini kazanç: {formatMoney(qty * l.unitPrice)}</p>
            <Field label="Not (isteğe bağlı)">
              <textarea value={note} onChange={(e) => setNote(e.target.value)} rows={3} />
            </Field>
            <ErrorBox error={error} />
            <button disabled={busy}>{busy ? 'Gönderiliyor…' : 'Başvur'}</button>
          </form>
        )}
      </aside>
      )}
    </div>
  );
}
