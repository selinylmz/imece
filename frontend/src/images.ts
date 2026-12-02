/**
 * İlan görselleri için tarayıcı tarafı yardımcılar.
 *
 * Telefonla çekilen fotoğraflar 4–12 MB olabilir ve içlerinde EXIF bilgisi (çekildiği yerin GPS konumu,
 * cihaz modeli) bulunur. Atölyesi evde olan bir firma için konum bilgisinin herkese açık bir ilanda
 * yayınlanması ciddi bir mahremiyet sorunudur. Bu yüzden görsel yüklenmeden önce tarayıcıda yeniden çizilir:
 * - uzun kenarı en fazla 1600 piksele küçültülür (mobil veride hızlı açılsın),
 * - JPEG olarak yeniden kodlanır; yeniden kodlanan dosyada EXIF bilgisi bulunmaz.
 * Sunucu yine de dosyanın gerçekten görsel olduğunu ilk baytlarından kontrol eder (istemciye güvenilmez).
 */

export const MAX_IMAGES = 6;
export const ACCEPTED_TYPES = 'image/jpeg,image/png,image/webp';
const MAX_SIDE = 1600;
const QUALITY = 0.85;

/** Sunucunun görseli verdiği adres. İleride CDN'e geçilirse yalnızca burası değişir. */
export const imageUrl = (id: string) => `/api/files/${id}`;

export class UnsupportedImageError extends Error {}

export async function prepareImage(file: File): Promise<Blob> {
  if (!ACCEPTED_TYPES.split(',').includes(file.type)) throw new UnsupportedImageError(file.type);

  // createImageBitmap, telefonun kaydettiği yönlendirmeyi (dikey/yatay) uygular.
  let bitmap: ImageBitmap;
  try {
    bitmap = await createImageBitmap(file);
  } catch {
    throw new UnsupportedImageError(file.type);
  }

  const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
  const width = Math.round(bitmap.width * scale);
  const height = Math.round(bitmap.height * scale);

  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const ctx = canvas.getContext('2d')!;
  ctx.fillStyle = '#ffffff'; // şeffaf PNG'ler JPEG'de siyah görünmesin
  ctx.fillRect(0, 0, width, height);
  ctx.drawImage(bitmap, 0, 0, width, height);
  bitmap.close();

  return new Promise((resolve, reject) =>
    canvas.toBlob((blob) => (blob ? resolve(blob) : reject(new UnsupportedImageError(file.type))), 'image/jpeg', QUALITY),
  );
}
