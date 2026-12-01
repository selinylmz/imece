/**
 * imece logosu — "Birlik": iç içe üç halka (firma, üretici, platform).
 * tone="light" koyu zemin (örn. kiremit bant) üzerinde kullanılır.
 */
export default function Logo({ height = 30, tone = 'default' }: { height?: number; tone?: 'default' | 'light' }) {
  const ink = tone === 'light' ? '#ffffff' : '#2b2420';
  const ring1 = tone === 'light' ? '#ffffff' : '#b4532a';
  const ring3 = tone === 'light' ? '#fbe6c4' : '#7a3418';
  return (
    <svg height={height} viewBox="0 0 300 90" role="img" aria-label="imece" style={{ display: 'block' }}>
      <g fill="none" strokeWidth="6.5">
        <circle cx="26" cy="46" r="16" stroke={ring1} />
        <circle cx="46" cy="46" r="16" stroke="#e0a030" />
        <circle cx="66" cy="46" r="16" stroke={ring3} />
      </g>
      <text
        x="96"
        y="62"
        fontFamily="system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif"
        fontSize="46"
        fontWeight="800"
        letterSpacing="-2"
        fill={ink}
      >
        imece
      </text>
    </svg>
  );
}
