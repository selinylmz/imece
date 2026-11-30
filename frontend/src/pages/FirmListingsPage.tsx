import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { listingApi } from '../api/endpoints';
import { ErrorBox } from '../components/ui';
import { formatDate, formatMoney, listingStatusLabel } from '../format';

export default function FirmListingsPage() {
  const listings = useQuery({ queryKey: ['my-listings'], queryFn: listingApi.mine });

  return (
    <>
      <div className="page-head">
        <h1>İlanlarım</h1>
        <Link to="/firma/ilanlar/yeni" className="button">
          Yeni ilan
        </Link>
      </div>
      <ErrorBox error={listings.error} />
      {listings.data?.length === 0 && <p className="muted">Henüz ilanınız yok.</p>}

      {listings.data && listings.data.length > 0 && (
        <table className="table">
          <thead>
            <tr>
              <th>İlan</th>
              <th>Durum</th>
              <th>Atanan / toplam</th>
              <th>Birim</th>
              <th>Teslim</th>
            </tr>
          </thead>
          <tbody>
            {listings.data.map((l) => (
              <tr key={l.id}>
                <td>
                  <Link to={`/firma/ilanlar/${l.id}`}>{l.title}</Link>
                </td>
                <td>{listingStatusLabel[l.status]}</td>
                <td>
                  {l.assignedQuantity} / {l.totalQuantity}
                </td>
                <td>{formatMoney(l.unitPrice)}</td>
                <td>{formatDate(l.deadline)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}
