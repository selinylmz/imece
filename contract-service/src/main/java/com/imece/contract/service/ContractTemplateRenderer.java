package com.imece.contract.service;

import com.imece.contract.messaging.IntegrationEvents.QuantityAssigned;
import org.springframework.stereotype.Component;

import java.math.BigDecimal;
import java.text.NumberFormat;
import java.time.format.DateTimeFormatter;
import java.util.Locale;

/**
 * İşe özel eser sözleşmesi şablonu. Şablon değiştiğinde TEMPLATE_VERSION artırılır;
 * imzalanmış her sözleşme hangi sürümle üretildiğini saklar.
 * Not: Metin bir taslaktır ve yayına alınmadan önce avukat tarafından gözden geçirilmelidir.
 */
@Component
public class ContractTemplateRenderer {

    public static final String TEMPLATE_VERSION = "ESER-v1";

    private static final Locale TR = Locale.forLanguageTag("tr-TR");
    private static final DateTimeFormatter DATE = DateTimeFormatter.ofPattern("dd.MM.yyyy", TR);

    public String render(QuantityAssigned e) {
        var money = NumberFormat.getCurrencyInstance(TR);
        var shipping = "Firm".equalsIgnoreCase(e.shippingPayer()) ? "İŞ SAHİBİ" : "YÜKLENİCİ";

        return """
                İŞE ÖZEL ESER SÖZLEŞMESİ
                Şablon sürümü: %s
                Atama no: %s

                MADDE 1 - TARAFLAR
                İş sahibi : %s (VKN: %s)
                Yüklenici : %s
                Taraflar imece platformu aracılığıyla bir araya gelmiştir. Platform bu sözleşmenin tarafı değildir;
                yalnızca aracı hizmet sağlayıcıdır.

                MADDE 2 - KONU VE HUKUKİ NİTELİK
                Bu sözleşme 6098 sayılı Türk Borçlar Kanunu madde 470 ve devamı uyarınca bir eser sözleşmesidir.
                Yüklenici, aşağıda belirtilen işi kendi belirlediği zaman, yer ve yöntemle, bağımsız olarak yerine getirir.
                Taraflar arasında iş sözleşmesi veya bağımlı çalışma ilişkisi kurulmamaktadır.

                MADDE 3 - İŞİN TANIMI
                İş          : %s
                Adet        : %d
                Birim bedel : %s
                Toplam bedel: %s
                Teslim tarihi: %s

                MADDE 4 - KALİTE VE KABUL
                Kalite kriteri: %s
                Referans, iş sahibinin onayladığı demodur. İş sahibi teslimden itibaren %d gün içinde partiyi kabul,
                kısmi kabul veya gerekçeli olarak red eder. Bu süre içinde bildirim yapılmazsa parti tamamen kabul edilmiş sayılır.
                Kısmi kabul ve redde gerekçe ve fotoğraf zorunludur.

                MADDE 5 - MALZEME
                İş sahibinin gönderdiği malzemeler iş sahibinin mülkiyetindedir ve yükleniciye emaneten teslim edilir.
                Olağan fire dışında kalan kayıplardan yüklenici sorumludur.

                MADDE 6 - KARGO
                Kargo bedelini %s karşılar.

                MADDE 7 - ÖDEME
                Toplam bedel, iş sahibi tarafından lisanslı ödeme kuruluşu nezdinde önceden bloke edilir.
                Kabul edilen adet karşılığı bedel, kabulü takiben yüklenicinin hesabına aktarılır; kabul edilmeyen adede
                ait tutar iş sahibine iade edilir. Uyuşmazlık halinde tutar, platformun arabuluculuk kararına kadar bloke kalır.

                MADDE 8 - GECİKME VE İPTAL
                Teslim tarihinin aşılması halinde iş sahibi teslim edilmeyen adet için sözleşmeden dönebilir.
                Taraflar birbirinden, gerçekleşmiş zarar dışında cezai bedel talep etmez.

                MADDE 9 - ELEKTRONİK ONAY
                Taraflar bu sözleşmeyi cep telefonlarına gönderilen tek kullanımlık kod ile elektronik olarak onaylar.
                Onay anındaki zaman damgası, IP adresi, cihaz bilgisi ve bu metnin SHA-256 özeti delil olarak saklanır.
                """.formatted(
                TEMPLATE_VERSION,
                e.assignmentId(),
                e.firmName(), e.firmTaxNumber(),
                e.workerName(),
                e.listingTitle(),
                e.quantity(),
                format(money, e.unitPrice()),
                format(money, e.totalAmount()),
                e.deadline().format(DATE),
                e.qualityCriteria(),
                e.acceptanceDays(),
                shipping);
    }

    private static String format(NumberFormat money, BigDecimal value) {
        return money.format(value);
    }
}
