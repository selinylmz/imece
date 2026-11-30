import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { listingApi } from '../api/endpoints';
import { ErrorBox, Stars } from '../components/ui';
import { formatDate, formatMoney } from '../format';

const categories = ['', 'Örgü', 'Paketleme', 'Organizasyon', 'Tekstil', 'Montaj', 'El sanatı'];

export default function ListingsPage() {
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');

  const listings = useQuery({
    queryKey: ['listings', search, category],
    queryFn: () => listingApi.search({ search: search || undefined, category: category || undefined }),
  });

  return (
    <>
      <div className="page-head">
        <h1>Açık işler</h1>
        <div className="filters">
          <input placeholder="Ara: patik, sabun…" value={search} onChange={(e) => setSearch(e.target.value)} />
          <select value={category} onChange={(e) => setCategory(e.target.value)}>
            {categories.map((c) => (
              <option key={c} value={c}>
                {c || 'Tüm kategoriler'}
              </option>
            ))}
          </select>
        </div>
      </div>

      <ErrorBox error={listings.error} />
      {listings.isPending && <p className="muted">Yükleniyor…</p>}
      {listings.data?.length === 0 && <p className="muted">Bu kriterlere uyan açık ilan yok.</p>}

      <div className="grid">
        {listings.data?.map((l) => (
          <Link key={l.id} to={`/ilanlar/${l.id}`} className="card listing">
            <span className="tag">{l.category}</span>
            <h3>{l.title}</h3>
            <p className="muted">
              {l.firmName} · <Stars value={l.firmRating} />
            </p>
            <div className="price">{formatMoney(l.unitPrice)} / adet</div>
            <div className="progress" aria-label="Atanan adet">
              <span style={{ width: `${(l.assignedQuantity / l.totalQuantity) * 100}%` }} />
            </div>
            <p className="muted small">
              {l.remainingQuantity} / {l.totalQuantity} adet açık · Teslim {formatDate(l.deadline)}
            </p>
          </Link>
        ))}
      </div>
    </>
  );
}
