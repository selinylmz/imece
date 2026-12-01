import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { listingApi } from '../api/endpoints';
import { ErrorBox } from '../components/ui';
import { formatDate, formatMoney } from '../format';

export default function FirmListingsPage() {
  const { t } = useTranslation();
  const listings = useQuery({ queryKey: ['my-listings'], queryFn: listingApi.mine });

  return (
    <>
      <div className="page-head">
        <h1>{t('firm.listings.title')}</h1>
        <Link to="/firma/ilanlar/yeni" className="button">
          {t('firm.listings.new')}
        </Link>
      </div>
      <ErrorBox error={listings.error} />
      {listings.data?.length === 0 && <p className="muted">{t('firm.listings.empty')}</p>}

      {listings.data && listings.data.length > 0 && (
        <table className="table">
          <thead>
            <tr>
              <th>{t('firm.listings.col_listing')}</th>
              <th>{t('firm.listings.col_status')}</th>
              <th>{t('firm.listings.col_assigned')}</th>
              <th>{t('firm.listings.col_unit')}</th>
              <th>{t('firm.listings.col_deadline')}</th>
            </tr>
          </thead>
          <tbody>
            {listings.data.map((l) => (
              <tr key={l.id}>
                <td>
                  <Link to={`/firma/ilanlar/${l.id}`}>{l.title}</Link>
                </td>
                <td>{t(`status.listing.${l.status}`)}</td>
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
