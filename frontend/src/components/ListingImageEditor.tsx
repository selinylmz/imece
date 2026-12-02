import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { listingApi } from '../api/endpoints';
import type { Listing } from '../api/types';
import ImagePicker from './ImagePicker';
import { ErrorBox } from './ui';

/** Yayındaki veya taslak bir ilanın görsellerini sonradan ekleme / çıkarma / kapak seçme. */
export default function ListingImageEditor({ listing, onSaved }: { listing: Listing; onSaved: () => void }) {
  const { t } = useTranslation();
  const [ids, setIds] = useState<string[]>(listing.imageIds);
  const [uploading, setUploading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [saved, setSaved] = useState(false);
  const dirty = ids.join() !== listing.imageIds.join();

  async function save() {
    setBusy(true);
    setError(null);
    setSaved(false);
    try {
      await listingApi.updateImages(listing.id, ids);
      setSaved(true);
      onSaved();
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card image-editor">
      <h2>{t('firm.manage.images_title')}</h2>
      <p className="muted small">{t('firm.create.images_hint')}</p>
      <ImagePicker initialIds={listing.imageIds} onChange={setIds} onBusyChange={setUploading} />
      <ErrorBox error={error} />
      <div className="row">
        <button type="button" disabled={!dirty || uploading || busy} onClick={save}>
          {uploading ? t('images.wait') : busy ? t('common.sending') : t('firm.manage.images_save')}
        </button>
        {saved && !dirty && <span className="muted small">{t('firm.manage.images_saved')}</span>}
      </div>
    </section>
  );
}
