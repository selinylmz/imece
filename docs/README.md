# Dokümanlar

- İş analizi dokümanı: https://claude.ai/artifact/Fpbq2G5kZM9gLWz5CttGV3
  (amaç, paydaşlar, uçtan uca akış, sözleşme ve ödeme akışları, durum makineleri, gereksinimler, riskler)

Koddaki durumlar analizdeki bölüm 6 "Durum makineleri" ile birebir eşleşir:

| Analiz | Kod (`AssignmentStatus`) |
| --- | --- |
| Başvuru | `Applied` |
| Demo bekleniyor | `DemoRequested` |
| Demo onaylı | `DemoApproved` |
| Adet atandı | `QuantityAssigned` |
| Sözleşme imzalandı | `ContractSigned` |
| Fonlandı | `Funded` |
| Üretimde | `InProduction` |
| Kargoda | `Shipped` |
| Kabul / kısmi kabul | `Accepted` |
| Ödendi | `Paid` |
| Reddedildi | `Rejected` |
| Uyuşmazlık | `Disputed` |
| İade edildi | `Refunded` |
| Kapandı | `Closed` |
