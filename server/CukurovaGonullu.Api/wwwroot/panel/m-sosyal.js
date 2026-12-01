"use strict";
/* Kızılay sosyal yardım belgeleri: hane dosyasında doldur, sakla, Kızılay düzeninde yazdır. Ay Yazılım
   Bölüm türleri: alanlar | coklu (onay kutuları) | tek (tek seçim) | tablo | metin (sabit yazı) */

const YARDIM_TURLERI = ["AFET/ACİL DURUM YARDIMI", "ASGARİ GEÇİM DESTEĞİ", "AŞEVİ YARDIMI", "BAĞIŞÇI YARDIMI", "BARINMA YARDIMI", "BURS VE EĞİTİM YARDIMI",
  "DOĞUM YARDIMI", "ENGELLİ YARDIMI", "GEÇİCİ KONAK. VE YOL YARDIMI", "GIDA YARDIMI", "GİYİM YARDIMI", "PROGRAM DIŞI YARDIM", "RAMAZAN AYI YARDIMI",
  "SAĞLIK YARDIMI", "TEMİZLİK VE HİJYEN YARDIMI"];
const CALISMA = ["Çalışıyor", "Çalışmıyor"];
const ESYALAR = ["Buzdolabı", "Çamaşır makinesi", "Bulaşık makinesi", "Fırın", "Elektrikli süpürge", "TV", "Bilgisayar", "Yatak", "Koltuk-kanepe", "Halı-kilim"];

const SOSYAL_FORMLAR = {
  Basvuru: {
    ad: "Sosyal Yardım Başvuru Formu", kisa: "Başvuru formu", ikon: "📝",
    ustBaslik: "SOSYAL YARDIM BAŞVURU FORMU", ustAlt: "TÜRKİYE KIZILAY DERNEĞİNE",
    formNo: "Form No: FRM.043; İlk Yür. Tar.: 28.10.2019; Rev. No: 02; Rev. Tarihi: 01.04.2022; Sahibi: Sosyal Hizmetler Direktörlüğü",
    bolumler: [
      { metin: "Aşağıda verdiğim bilgilerimin doğruluğunu beyan ediyor, hakkımda gerekli inceleme ve araştırmaların yapılmasını kabul ediyorum. Kurumunuz tarafından uygun görülen yardımlardan faydalanmak istiyorum." },
      { b: "1. Başvuru Sahibinin Kimlik / İletişim Bilgileri", alanlar: [["adSoyad", "Adı soyadı"], ["tc", "T.C. kimlik no"], ["adres", "Açık adresi", "a", 1], ["tel", "Telefon"], ["basvuruTarihi", "Başvuru tarihi", "t"]] },
      { b: "2. Başvuru Sahibinin Aile Bilgileri", tablo: "aile", satir: 8, sutunlar: [["adSoyad", "Adı soyadı"], ["tc", "T.C. kimlik no"], ["dogum", "Doğum tarihi"], ["calisma", "Çalışma durumu", "sec", CALISMA], ["saglik", "Sağlık / engel durumu"], ["yakinlik", "Başvurana yakınlığı"]] },
      { b: "3. Talep Edilen Yardım Türü", tablo: "talep", satirEtiketleri: YARDIM_TURLERI, sutunlar: [["ayni", "Ayni", "onay"], ["nakdi", "Nakdi", "onay"]] },
      { b: "4. Ekler", alanlar: [["ekler", "Ekler", "a", 1]] },
    ],
    ozet: v => { const t = (v.talep || []).map((r, i) => r.ayni || r.nakdi ? YARDIM_TURLERI[i].replace(" YARDIMI", "").toLocaleLowerCase("tr-TR") : null).filter(Boolean); return t.length ? "Talep: " + t.join(", ") : ""; },
  },
  AcikRiza: {
    ad: "Açık Rıza Formu", kisa: "Açık rıza", ikon: "✍️", ustBaslik: "AÇIK RIZA FORMU",
    formNo: "Doküman No: FRM.006; İlk Yür. Tar.: 28.10.2019; Rev. No: 02; Rev. Tarihi: 25.10.2023; Sahibi: Sosyal Hizmetler Direktörlüğü",
    bolumler: [
      { metin: "Türkiye Kızılay Derneği tarafından gerçekleştirilen yardım faaliyetleri kapsamında yardımların tarafınıza ulaştırılabilmesi, gerektiğinde danışmanlarımızdan destek alabilmeniz ve taleplerinizin karşılanması amacıyla bir takım kişisel verileriniz 6698 sayılı Kişisel Verilerin Korunması Kanunu m.5/1 ve m.5/2'de yer alan (a), (ç) ve (f) hükümleri çerçevesinde fiziksel ve elektronik ortamda işlenmektedir. Kişisel verilerinizin işlenmesi ile ilgili Kanun'un 11. maddesinde yer alan bilgi edinme hakları ve detaylı bilgilere https://www.kizilay.org.tr adresinde yer alan Kişisel Verilerin Korunması Politikasından ulaşabilirsiniz." },
      { coklu: "onaylar", alt: true, secenekler: [
        "Kişisel Verilerin İşlenmesine ilişkin Türkiye Kızılay Derneği Aydınlatma Metnini okudum, anladım.",
        "6698 sayılı Kişisel Verilerin Korunması Kanunu uyarınca, Türkiye Kızılay Derneği ile paylaşmış özel nitelikli kişisel verilerimin Türkiye Kızılay Derneği tarafından işlenmesine onay veriyorum.",
        "6698 sayılı Kişisel Verilerin Korunması Kanunu uyarınca, Türkiye Kızılay Derneği'nin, kampanyalar ve diğer haberler ile ilgili tarafıma elektronik posta, telefon ve benzeri iletişim kanalları vasıtasıyla ses ve görüntü içerikli bilgilendirme iletileri gönderilmesine ve kişisel verilerimin bu amaçla işlenmesine onay veriyorum.",
        "Eğitim yardımları kapsamında Türkiye Kızılay Derneği bağışçısı tarafından yönetilen online eğitim platformlarının kullanılabilmesi için gerekli olan (eğitim bilgileri, elektronik posta, telefon numarası, ad, soyad) bilgilerimin ilgili platformlarla paylaşılmasına onay veriyorum.",
        "Kurumunuza; sosyal yardım için başvurmuş olup kişisel bilgilerimin ve muhtaçlığımın/gelir durumumun tespiti için aşağıda maddeler halinde sayılan sorgulamaların yapılmasına; elde edilen bilgilerin başvurumun değerlendirilmesi sürecinde kullanılmasına ve 13 Eylül 2014 sayılı Resmî Gazete'de yayınlanan Sosyal Yardım Verilerinin Kaydedilmesine ve Paylaşılmasına İlişkin Yönetmelik kapsamında verilerimin kaydedilmesine ve paylaşılmasına onay veriyorum.",
      ] },
      { tablo: "kisiler", satir: 6, imza: true, sutunlar: [["tc", "T.C. kimlik no"], ["adSoyad", "Ad-soyad"], ["imza", "İmza", "bos"], ["tarih", "Tarih"], ["yakinlik", "Başvurana yakınlığı"]] },
      { b: "Sorgulama Yapılan Kurumlar", kurumlar: true, metin: [
        ["İçişleri Bakanlığı Nüfus ve Vatandaşlık İşleri Genel Müdürlüğü", "Nüfus Aile Kayıt Örneği", "Aile Kayıt Örneği", "Kişi Kayıt Örneği", "Olay Bilgileri", "Adres Bilgileri"],
        ["İŞKUR Genel Müdürlüğü", "İŞKUR Kaydı", "İşsizlik Sigortası Ödeneği", "Kısa Çalışma Ödeneği", "İş Kaybı Tazminatı", "İstihdama Yönelik Faaliyet Sonucu"],
        ["Çocuk Hizmetleri Genel Müdürlüğü", "Ayni/Nakdi Yardım"],
        ["Vakıflar Genel Müdürlüğü", "Muhtaç Aylığı", "Kuru Gıda Yardımı", "Burs Hizmetleri"],
        ["Gelir İdaresi Başkanlığı", "Vergi Mükellefiyeti", "Araç Sahipliği"],
        ["Tapu ve Kadastro Genel Müdürlüğü", "Taşınmaz Sahipliği"],
        ["Engelli ve Yaşlı Hizmetleri Genel Müdürlüğü", "Evde Bakım Aylığı"],
        ["Sosyal Yardımlar Genel Müdürlüğü", "Ayni/Nakdi Yardım ve 2022 Sayılı Kanun Kapsamında Alınan Aylık Bilgileri", "Proje Bilgileri", "Gelir Testi Sonucu", "Doğum Yardımı Bilgileri"],
        ["Tarım ve Orman Bakanlığı", "Çiftçi Kayıt Sistemi Sorgulamaları", "Hayvan Bilgisi"],
        ["Sosyal Güvenlik Kurumu Başkanlığı", "Sosyal Güvenlik Bilgileri", "Sağlık Müstehaklık Bilgileri"],
        ["Sağlık Bakanlığı", "Aile Hekimliği Bilgi Sistemi Sağlık Kontrol Bilgisi", "E-Erişkinler İçin Engellilik Sağlık Kurulu Raporu", "Çocuklar İçin Özel Gereksinim Raporu (ÇÖZGER)", "Ulusal Engelliler Veri Bankası Uygulaması"],
        ["Kredi ve Yurtlar Genel Müdürlüğü", "Burs ve Kredi Bilgisi"],
        ["İçişleri Bakanlığı İller İdaresi Genel Müdürlüğü", "Terör Kaybı Tazminatı"],
        ["İçişleri Bakanlığı Bilgi İşlem Dairesi Başkanlığı", "Geçici Köy Korucusu Maaş Bilgileri", "E-Belediye Sistemi Yardım Bilgileri"],
        ["İçişleri Bakanlığı Göç İdaresi Genel Müdürlüğü", "GöçNet Sisteminde Kayıtlı Bilgiler"],
        ["Milli Eğitim Bakanlığı", "Okul Devam Bilgisi", "Okul Başarı Bilgisi", "Burs Bilgisi"],
        ["Milli Savunma Bakanlığı", "Askerlik Durum Bilgisi", "Özürlü Vatandaşların Askerlik Bilgisi"],
        ["Adalet Bakanlığı", "UYAP Nafaka Bilgisi"],
        ["Bankalar", "Kayıtlı Mevduat ve Harcama Bilgileri"],
        ["Türkiye Kızılay Derneği", "Yardım Bilgileri"],
        ["Hazine ve Maliye Bakanlığı", "Maaş Ödeme Bilgileri"],
      ] },
    ],
    ozet: v => `${(v.onaylar || []).length} / 5 madde onaylandı`,
  },
  IhtiyacTespit: {
    ad: "Sosyal İnceleme ve İhtiyaç Tespit Formu", kisa: "İhtiyaç tespit", ikon: "🔍", ustBaslik: "SOSYAL İNCELEME VE İHTİYAÇ TESPİT FORMU",
    formNo: "Form No: FRM.005; İlk Yür. Tar.: 28.10.2019; Rev. No: 02; Rev. Tarihi: 01.04.2022; Sahibi: Sosyal Hizmetler Direktörlüğü",
    ust: [["incelemeTarihi", "İnceleme tarihi", "t"], ["basvuruTarihi", "Başvuru tarihi", "t"], ["muhatapNo", "Muhatap no"], ["acilDestek", "Acil destek", "onay"], ["gizlilik", "Gizlilik kararı", "onay"]],
    bolumler: [
      { b: "1. Başvuru Kanalı", coklu: "kanal", secenekler: ["Sosyal medya", "Dilekçe/başvuru formu", "Yönlendirme", "Kamu kurum/kuruluş", "Çağrı merkezi"], diger: "kanalDiger" },
      { b: "2. İhtiyaç Sahibi Bilgileri", alanlar: [["adSoyad", "Adı soyadı"], ["meslek", "Meslek / iş"], ["tc", "T.C. kimlik no"], ["calisma", "Çalışma durumu", "sec", CALISMA], ["babaAdi", "Baba adı"], ["calismamaNedeni", "Çalışmıyorsa nedeni"], ["anaAdi", "Ana adı"], ["aylikGelir", "Aylık geliri (çalışıyorsa)"],
        ["dogumYeri", "Doğum yeri"], ["dogumTarihi", "Doğum tarihi", "t"], ["medeniDurum", "Medeni durum", "sec", ["Bekâr", "Evli", "Dul", "Boşanmış"]], ["egitim", "Eğitim durumu"], ["cinsiyet", "Cinsiyet", "sec", ["Kadın", "Erkek"]], ["uyruk", "Uyruk"], ["giyim", "Beden: giyim"], ["ayakkabi", "Beden: ayakkabı"]] },
      { b: "2.1. İletişim - Adres Bilgileri", alanlar: [["evTel", "Ev telefonu"], ["mahalle", "Mahalle"], ["cepTel", "Cep telefonu"], ["eposta", "E-posta"], ["ilIlce", "İlçe / il"], ["acikAdres", "Açık adres", "a", 1]] },
      { b: "2.2. Vasi / Veli / Kayyım Bilgileri", alanlar: [["vAdSoyad", "Adı soyadı"], ["vTc", "T.C. kimlik no"], ["vTel", "Telefon"], ["vIlIlce", "İl / ilçe"], ["vAdres", "Açık adres", "a", 1]] },
      { b: "2.3. Ulaşılamadığında İrtibat Kurulacak Kişi Bilgileri", alanlar: [["iAdSoyad", "Adı soyadı"], ["iTc", "T.C. kimlik no"], ["iTel", "Telefon"], ["iIlIlce", "İl / ilçe"], ["iAdres", "Açık adres", "a", 1]] },
      { b: "3. Hanede Yaşayan Diğer Kişi Bilgileri", tablo: "hane", satir: 10, sutunlar: [["adSoyad", "Adı soyadı"], ["tc", "T.C. kimlik no"], ["yakinlik", "Başvurana yakınlığı"], ["cinsiyet", "Cinsiyet", "sec", ["Kadın", "Erkek"]], ["dogum", "Doğum tarihi"], ["medeni", "Medeni hali"], ["egitim", "Eğitim durumu"], ["meslek", "Mesleği / işi"], ["calisma", "Çalışma durumu", "sec", CALISMA], ["gelir", "Aylık geliri"], ["beden", "Beden (giyim / ayakkabı)"]] },
      { b: "4. Hastalık ve Engellilik Durumu", tablo: "saglik", satir: 5, sutunlar: [["adSoyad", "Hasta / engelli adı soyadı"], ["teshis", "Hastalık teşhisi"], ["engelTuru", "Engellilik türü", "sec", ["Ruhsal", "Zihinsel", "Fiziksel"]], ["durum", "Hastalık durumu", "sec", ["Geçici", "Sürekli"]], ["derece", "Engellilik derecesi %"], ["ilac", "Kullanılan ilaç"], ["arac", "Kullanılan araç / cihaz"], ["malzeme", "Kullanılan malzeme"], ["aciklama", "Açıklama"]] },
      { b: "5. Sosyal Güvence Durumu", coklu: "guvence", secenekler: ["Yok", "SSK", "Bağkur", "Emekli Sandığı", "Yeşil kart"], diger: "guvenceDiger" },
      { b: "6. Hane Gelir - Gider Durumu (Aylık, TL)", alanlar: [["gMaas", "Gelir: maaş"], ["xSaglik", "Gider: sağlık"], ["gKira", "Gelir: kira"], ["xKira", "Gider: kira"], ["gDuzensiz", "Gelir: düzensiz"], ["xMutfak", "Gider: mutfak"], ["gKamu", "Gelir: kamu"], ["xEgitim", "Gider: eğitim"], ["gStk", "Gelir: STK"], ["xFatura", "Gider: fatura (doğalgaz, elektrik, su, tel., int.)"], ["gDiger", "Gelir: diğer"], ["xDiger", "Gider: diğer"], ["gToplam", "Aylık toplam gelir"], ["xToplam", "Aylık toplam gider"]] },
      { b: "Borç Durumu (TL)", tek: "borc", secenekler: ["Borç var", "Borç yok"], alanlar: [["borcBanka", "Banka"], ["borcElden", "Elden"], ["borcAylik", "Aylık borç miktarı"]] },
      { b: "7. Hane Konut Durumu", tek: "konutTuru", secenekler: ["Apartman", "Müstakil", "Gecekondu"], diger: "konutDiger", tek2: "konutKime", secenekler2: ["Kiracı", "Ev sahibi", "Kira ödemeden oturuyor"], diger2: "konutKimeDiger" },
      { b: "8. Hanede Bulunan Eşyalar", coklu: "esyaVar", secenekler: ESYALAR, diger: "esyaVarDiger" },
      { b: "9. İhtiyaç Olduğu Tespit Edilen Eşyalar", coklu: "esyaIhtiyac", secenekler: ESYALAR, diger: "esyaIhtiyacDiger", alanlar: [["esyaAciklama", "Açıklama", "a", 1]] },
      { b: "10. Diğer Kurum/Kuruluş/Dernek Yardımlarından Yararlanma Durumu", tek: "yararlanma", secenekler: ["Yararlanıyor", "Yararlanmıyor"],
        tablo: "digerKurum", satir: 2, sutunlar: [["kurum", "Yardım alınan kurum / kuruluş / dernek"], ["tur", "Yardım türü"], ["miktar", "Yardım miktarı"], ["sure", "Süresi ve aralığı"], ["kesilme", "Kesildi ise nedeni"]] },
      { b: "11.1. Görüşme Yapan Kişi Bilgileri", not: "Bu form sadece Türk Kızılay yetkilisi tarafından doldurulur.", alanlar: [["gAdSoyad", "Adı soyadı"], ["gGorev", "Görevi"], ["gGorevYeri", "Görev yeri"], ["gTarih", "Tarih", "t"], ["gYer", "Görüşme yeri"]] },
      { b: "11.2. Zorunlu Belgeler", coklu: "zorunlu", secenekler: ["Dilekçe / başvuru formu", "Kimlik belgesi", "Açık rıza formu"] },
      { b: "11.3. İhtiyaç Halinde Gerekli Diğer Belgeler", coklu: "digerBelge", secenekler: ["Sağlık raporu", "Engelli sağlık kurulu raporu", "Gelir belgesi (bordro vb.)", "Öğrenci belgesi", "Hasar tespit raporu", "Doğum raporu", "Nüfus kayıt örneği", "Yerleşim yeri ve adres belgesi", "Kira kontratı", "Fatura", "Borç belgesi"], diger: "digerBelgeDiger" },
      { b: "12. Yardım Kararı ve Gerekçesi", tek: "karar", secenekler: ["İhtiyaç sahibidir", "İhtiyaç sahibi değildir"], alanlar: [["gerekce", "Yardım kararınız, tespitlerinize ilişkin görüş ve önerilerinizi detaylı olarak açıklayınız", "a", 1]] },
      { b: "12.1. Uygun Görülen Yardım Bilgileri", tablo: "uygun", satirEtiketleri: YARDIM_TURLERI, sutunlar: [["ayni", "Ayni", "onay"], ["nakdi", "Nakdi", "onay"], ["tek", "Tek seferlik", "onay"], ["duzenli", "Düzenli", "onay"], ["sure", "Süre ve aralık (düzenli için)"]] },
      { b: "13. Yönlendirilen Kurum / Kuruluş", coklu: "yonlendirme", secenekler: ["Belediye", "Sosyal Hizmet Merkezi", "SYD Vakfı", "Türk Kızılay Toplum Merkezi", "İŞKUR", "Sağlık kuruluşu", "Polis / jandarma", "Aile ve Sosyal Hiz. İl Müd."], diger: "yonlendirmeDiger" },
    ],
    ozet: v => v.karar ? v.karar + (v.gerekce ? " · " + v.gerekce.slice(0, 80) : "") : "",
  },
  AyniTeslim: {
    ad: "Ayni Yardım Teslim Belgesi", kisa: "Ayni teslim", ikon: "📦", ozel: true,
    bolumler: [
      { b: "Belge", alanlar: [["seri", "Seri"], ["siraNo", "Sıra no"], ["dernekAdi", "Derneğin adı"], ["merkezi", "Merkezi"], ["kutukNo", "Kütük no"], ["hazirlanisTarihi", "Belge hazırlanış tarihi", "t"]] },
      { b: "Yardımı Teslim Alanın", alanlar: [["alAdSoyad", "Adı ve soyadı"], ["alTc", "T.C. kimlik no"], ["alTel", "Telefon no"]] },
      { b: "Teslim Edilen Malzemenin", tablo: "malzeme", satir: 8, sutunlar: [["cins", "Malzemenin cinsi"], ["miktar", "Miktarı / adedi"], ["bedel", "İz/rayiç bedeli (TL)"]] },
      { b: "Teslim Edenin", alanlar: [["edAdSoyad", "Adı ve soyadı"], ["edTc", "T.C. kimlik no"], ["edUnvan", "Unvanı"], ["teslimTarihi", "Teslim tarihi", "t"]] },
    ],
    ozet: v => (v.malzeme || []).filter(r => r.cins).map(r => `${r.cins}${r.miktar ? " ×" + r.miktar : ""}`).join(", "),
  },
};

// ---------- Ekran: doldurma ----------
const sId = (...p) => p.join("__");
function sfAlanHtml([ad, et, tip = "m", ek, genis], v) {
  const d = v[ad] ?? "";
  if (tip === "onay") return `<label class="onay"><input type="checkbox" name="${ad}" ${d ? "checked" : ""}><span>${e(et)}</span></label>`;
  const g = genis ? ' class="genis"' : "";
  if (tip === "sec") return `<label${g}><span>${e(et)}</span><select name="${ad}"><option value="">—</option>${ek.map(o => `<option ${o === d ? "selected" : ""}>${e(o)}</option>`).join("")}</select></label>`;
  if (tip === "a") return `<label class="genis"><span>${e(et)}</span><textarea name="${ad}" rows="3">${e(d)}</textarea></label>`;
  return `<label${g}><span>${e(et)}</span><input name="${ad}" type="${tip === "t" ? "date" : "text"}" value="${e(d)}"></label>`;
}
function sfSecimHtml(ad, secenekler, cok, v, diger) {
  const sec = cok ? (v[ad] || []) : [v[ad]];
  return `<div class="sf-secim">${secenekler.map(o => `<label class="onay"><input type="${cok ? "checkbox" : "radio"}" name="${ad}" value="${e(o)}" ${sec.includes(o) ? "checked" : ""}><span>${e(o)}</span></label>`).join("")}
    ${diger ? `<label class="onay sf-diger"><span>Diğer:</span><input name="${diger}" value="${e(v[diger] || "")}"></label>` : ""}</div>`;
}
function sfTabloHtml(b, v) {
  const satirlar = b.satirEtiketleri ? b.satirEtiketleri.length : b.satir;
  const veri = v[b.tablo] || [];
  const hucre = (c, i) => {
    const [ad, , tip, ek] = c, d = veri[i]?.[ad] ?? "";
    if (tip === "bos") return `<td class="sf-bos"></td>`;
    if (tip === "onay") return `<td class="ort"><input type="checkbox" name="${sId(b.tablo, i, ad)}" ${d ? "checked" : ""}></td>`;
    if (tip === "sec") return `<td><select name="${sId(b.tablo, i, ad)}"><option value=""></option>${ek.map(o => `<option ${o === d ? "selected" : ""}>${e(o)}</option>`).join("")}</select></td>`;
    return `<td><input name="${sId(b.tablo, i, ad)}" value="${e(d)}"></td>`;
  };
  return `<div class="sf-tablo"><table><thead><tr>${b.satirEtiketleri ? "<th></th>" : "<th>#</th>"}${b.sutunlar.map(c => `<th>${e(c[1])}</th>`).join("")}</tr></thead><tbody>
    ${Array.from({ length: satirlar }, (_, i) => `<tr><th>${b.satirEtiketleri ? e(b.satirEtiketleri[i]) : i + 1}</th>${b.sutunlar.map(c => hucre(c, i)).join("")}</tr>`).join("")}</tbody></table></div>`;
}
function sfFormHtml(tanim, v) {
  let h = tanim.ust ? `<div class="form-izgara sf-ust">${tanim.ust.map(a => sfAlanHtml(a, v)).join("")}</div>` : "";
  for (const b of tanim.bolumler) {
    if (b.kurumlar) { h += `<details class="sf-kurum"><summary>${e(b.b)} (21 kurum, 44 sorgu · çıktıda tam liste yer alır)</summary><ol>${b.metin.map(k => `<li><b>${e(k[0])}</b>: ${e(k.slice(1).join(", "))}</li>`).join("")}</ol></details>`; continue; }
    if (b.b) h += `<div class="sf-baslik">${e(b.b)}</div>`;
    if (b.not) h += `<p class="not" style="margin:-4px 0 8px">${e(b.not)}</p>`;
    if (typeof b.metin === "string") h += `<p class="sf-metin">${e(b.metin)}</p>`;
    if (b.coklu) h += b.alt ? `<div class="sf-maddeler">${b.secenekler.map(o => `<label class="onay"><input type="checkbox" name="${b.coklu}" value="${e(o)}" ${(v[b.coklu] || []).includes(o) ? "checked" : ""}><span>${e(o)}</span></label>`).join("")}</div>` : sfSecimHtml(b.coklu, b.secenekler, true, v, b.diger);
    if (b.tek) h += sfSecimHtml(b.tek, b.secenekler, false, v, b.diger);
    if (b.tek2) h += `<div class="not" style="margin:6px 0 2px">Konut kime ait / oturma durumu</div>` + sfSecimHtml(b.tek2, b.secenekler2, false, v, b.diger2);
    if (b.alanlar) h += `<div class="form-izgara">${b.alanlar.map(a => sfAlanHtml(a, v)).join("")}</div>`;
    if (b.tablo) h += sfTabloHtml(b, v);
  }
  return h;
}
function sfOku(tanim, kok) {
  const v = {};
  const alanOku = ([ad, , tip]) => { const el = $(`[name="${ad}"]`, kok); if (!el) return; const d = tip === "onay" ? el.checked : el.value.trim(); if (d !== "" && d !== false) v[ad] = d; };
  (tanim.ust || []).forEach(alanOku);
  for (const b of tanim.bolumler) {
    (b.alanlar || []).forEach(alanOku);
    for (const ad of [b.coklu].filter(Boolean)) { const l = $$(`[name="${ad}"]:checked`, kok).map(x => x.value); if (l.length) v[ad] = l; }
    for (const ad of [b.tek, b.tek2].filter(Boolean)) { const x = $(`[name="${ad}"]:checked`, kok); if (x) v[ad] = x.value; }
    for (const ad of [b.diger, b.diger2].filter(Boolean)) { const x = $(`[name="${ad}"]`, kok); if (x?.value.trim()) v[ad] = x.value.trim(); }
    if (b.tablo) {
      const n = b.satirEtiketleri ? b.satirEtiketleri.length : b.satir, rows = [];
      for (let i = 0; i < n; i++) {
        const r = {};
        for (const [ad, , tip] of b.sutunlar) { const el = $(`[name="${sId(b.tablo, i, ad)}"]`, kok); if (!el) continue; const d = tip === "onay" ? el.checked : el.value.trim(); if (d !== "" && d !== false) r[ad] = d; }
        rows.push(r);
      }
      while (rows.length && !b.satirEtiketleri && !Object.keys(rows[rows.length - 1]).length) rows.pop();
      if (rows.some(r => Object.keys(r).length)) v[b.tablo] = rows;
    }
  }
  return v;
}

// ---------- Çıktı: Kızılay düzeninde A4 ----------
const kutu = x => x ? "☒" : "☐";
function sfCikti(tur, v = {}, hane = null) {
  const t = SOSYAL_FORMLAR[tur], bos = !Object.keys(v).length;
  if (tur === "AyniTeslim") return ayniTeslimCikti(v);
  const g = d => d ? e(String(d).match(/^\d{4}-\d{2}-\d{2}$/) ? gun(d) : d) : "";
  let h = `<div class="kz-bas"><img src="${location.origin}/logo.png"><div><h1>${e(t.ustBaslik)}</h1>${t.ustAlt ? `<div class="kz-alt">${e(t.ustAlt)}</div>` : ""}</div>
    ${t.ust ? `<table class="kz-ust">${t.ust.map(([ad, et, tip]) => `<tr><th>${e(et)}</th><td>${tip === "onay" ? kutu(v[ad]) : g(v[ad])}</td></tr>`).join("")}</table>` : ""}</div>`;
  if (tur === "Basvuru") h += `<div class="kz-sag">Başvuru Sahibinin Adı Soyadı: <b>${g(v.adSoyad) || "...................................."}</b><br>Başvuru Tarihi: <b>${g(v.basvuruTarihi) || "...../...../........"}</b><br>İmza: ....................................</div>`;
  for (const b of t.bolumler) {
    if (b.kurumlar) {
      h += `<div class="kz-b">Sorgulama Yapılan Kurumlar</div><div class="kz-kurum">${(() => { let n = 0; return b.metin.map((k, i) => `<div><b>${i + 1}) ${e(k[0])}</b>${k.slice(1).map(x => `<br>&nbsp;&nbsp;${++n}. ${e(x)},`).join("")}</div>`).join(""); })()}</div>`;
      continue;
    }
    if (b.b) h += `<div class="kz-b">${e(b.b)}</div>`;
    if (b.not) h += `<div class="kz-not">*${e(b.not)}</div>`;
    if (typeof b.metin === "string") h += `<p class="kz-metin">${e(b.metin)}</p>`;
    const secim = (ad, l, cok, diger) => `<div class="kz-secim">${l.map(o => `<span>${kutu(cok ? (v[ad] || []).includes(o) : v[ad] === o)} ${e(o)}</span>`).join("")}${diger ? `<span>${kutu(v[diger])} Diğer: ${g(v[diger]) || "................"}</span>` : ""}</div>`;
    if (b.coklu) h += b.alt ? `<div class="kz-madde">${b.secenekler.map(o => `<p>[${(v[b.coklu] || []).includes(o) ? "X" : "&nbsp;&nbsp;"}] ${e(o)}</p>`).join("")}</div>` : secim(b.coklu, b.secenekler, true, b.diger);
    if (b.tek) h += secim(b.tek, b.secenekler, false, b.diger);
    if (b.tek2) h += `<div class="kz-not">Konut kime ait / oturma durumu</div>` + secim(b.tek2, b.secenekler2, false, b.diger2);
    if (b.alanlar) {
      const l = b.alanlar.filter(a => a[2] !== "a"), uzun = b.alanlar.filter(a => a[2] === "a");
      if (l.length) { h += `<table class="kz-alan">`; for (let i = 0; i < l.length; i += 2) h += `<tr>${[l[i], l[i + 1]].map(a => a ? `<th>${e(a[1])}</th><td>${a[2] === "onay" ? kutu(v[a[0]]) : g(v[a[0]])}</td>` : "<th></th><td></td>").join("")}</tr>`; h += `</table>`; }
      uzun.forEach(a => { h += `<table class="kz-alan"><tr><th>${e(a[1])}</th></tr><tr><td class="kz-uzun">${g(v[a[0]]).replace(/\n/g, "<br>")}</td></tr></table>`; });
    }
    if (b.tablo) {
      const n = b.satirEtiketleri ? b.satirEtiketleri.length : b.satir, veri = v[b.tablo] || [];
      h += `<table class="kz-tablo${b.imza ? " imza" : ""}"><thead><tr><th>${b.satirEtiketleri ? "" : "No"}</th>${b.sutunlar.map(c => `<th>${e(c[1])}</th>`).join("")}</tr></thead><tbody>
        ${Array.from({ length: n }, (_, i) => `<tr><th>${b.satirEtiketleri ? e(b.satirEtiketleri[i]) : i + 1}</th>${b.sutunlar.map(([ad, , tip]) => `<td class="${tip === "onay" ? "ort" : ""}">${tip === "onay" ? kutu(veri[i]?.[ad]) : tip === "bos" ? "" : g(veri[i]?.[ad])}</td>`).join("")}</tr>`).join("")}</tbody></table>`;
    }
  }
  if (tur === "IhtiyacTespit") h += `<table class="kz-alan" style="margin-top:6px"><tr><th style="width:40%">İmza (lütfen imzalamayı unutmayınız)</th><td style="height:40px"></td></tr></table>`;
  return { baslik: t.ad + (hane ? ` · ${hane.dosyaNo}` : bos ? " (boş)" : ""), govde: h, formNo: t.formNo };
}
function ayniTeslimCikti(v) {
  const g = d => d ? e(String(d).match(/^\d{4}-\d{2}-\d{2}$/) ? gun(d) : d) : "";
  const m = v.malzeme || [];
  const govde = `<div class="kz-bas"><img src="${location.origin}/logo.png"><div><h1>AYNİ YARDIM TESLİM BELGESİ</h1></div>
    <table class="kz-ust"><tr><th>Seri</th><td>${g(v.seri)}</td></tr><tr><th>Sıra No</th><td style="color:#B3122B;font-size:13pt"><b>${g(v.siraNo)}</b></td></tr></table></div>
    <table class="kz-alan"><tr><th colspan="2" class="kz-tb">Derneğin</th><th colspan="2" class="kz-tb">&nbsp;</th></tr>
      <tr><th>Adı</th><td>${g(v.dernekAdi)}</td><th rowspan="3">Belge Hazırlanış Tarihi</th><td rowspan="3">${g(v.hazirlanisTarihi)}</td></tr><tr><th>Merkezi</th><td>${g(v.merkezi)}</td></tr><tr><th>Kütük No</th><td>${g(v.kutukNo)}</td></tr></table>
    <table class="kz-alan"><tr><th colspan="2" class="kz-tb">Yardımı Teslim Alanın</th></tr><tr><th>Adı ve Soyadı</th><td>${g(v.alAdSoyad)}</td></tr><tr><th>T.C. Kimlik No</th><td>${g(v.alTc)}</td></tr><tr><th>Telefon No</th><td>${g(v.alTel)}</td></tr></table>
    <div class="kz-b" style="text-align:center">TESLİM EDİLEN MALZEMENİN</div>
    <table class="kz-tablo"><thead><tr><th style="width:44px">Sıra No</th><th>Malzemenin Cinsi</th><th style="width:120px">Miktarı/Adedi</th><th style="width:130px">İz/Rayiç Bedeli (TL)</th></tr></thead>
      <tbody>${Array.from({ length: Math.max(8, m.length) }, (_, i) => `<tr style="height:28px"><td class="ort">${m[i]?.cins ? i + 1 : ""}</td><td>${g(m[i]?.cins)}</td><td>${g(m[i]?.miktar)}</td><td class="sag">${g(m[i]?.bedel)}</td></tr>`).join("")}</tbody></table>
    <p style="font-size:10pt">Yukarıda açık dökümü belirtilmiş ayni yardım malzemelerini eksiksiz teslim aldım.</p>
    <table class="kz-alan"><tr><th colspan="2" class="kz-tb">Teslim Edenin</th><th class="kz-tb">Teslim Tarihi</th><th class="kz-tb">Yardımı Teslim Alanın İmzası</th></tr>
      <tr><th>Adı ve Soyadı</th><td>${g(v.edAdSoyad)}</td><td rowspan="3" class="ort">${g(v.teslimTarihi)}</td><td rowspan="3" style="width:190px"></td></tr><tr><th>T.C. Kimlik No</th><td>${g(v.edTc)}</td></tr><tr><th>Unvanı</th><td>${g(v.edUnvan)}</td></tr></table>`;
  return { baslik: "Ayni yardım teslim belgesi" + (v.siraNo ? " " + v.siraNo : ""), govde, formNo: "" };
}
function sfYazdir(tur, v, hane) {
  const { baslik, govde, formNo } = sfCikti(tur, v, hane);
  const w = window.open("", "_blank");
  if (!w) return balon("Açılır pencere engellendi. Tarayıcıda bu siteye izin verin.", "kotu");
  w.document.write(`<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><title>${e(baslik)}</title><style>
    @page{size:A4;margin:11mm 11mm 14mm}
    body{font-family:"Segoe UI",Arial,sans-serif;color:#111;font-size:9.5pt;margin:0}
    .kz-bas{display:flex;align-items:center;gap:14px;margin-bottom:8px}.kz-bas img{height:52px}.kz-bas h1{font-size:14pt;margin:0}.kz-alt{font-weight:700;font-size:11pt}
    .kz-ust{margin-left:auto;border-collapse:collapse;font-size:9pt}.kz-ust th,.kz-ust td{border:1px solid #333;padding:2px 6px;text-align:left}.kz-ust td{min-width:90px}
    .kz-sag{margin:0 0 8px auto;width:58%;font-size:9.5pt;line-height:1.8}
    .kz-b{background:#2B2B2B;color:#fff;font-weight:700;padding:3px 8px;margin:9px 0 4px;font-size:9.5pt;break-after:avoid}
    .kz-not{font-size:8.5pt;font-style:italic;margin:2px 0}
    .kz-metin{text-align:justify;line-height:1.45;margin:4px 0}
    .kz-madde p{margin:3px 0 3px 10px;text-align:justify;line-height:1.4}
    table{width:100%;border-collapse:collapse;break-inside:auto}tr{break-inside:avoid}
    .kz-alan th,.kz-alan td,.kz-tablo th,.kz-tablo td{border:1px solid #555;padding:3px 5px;text-align:left;vertical-align:top;font-size:8.8pt}
    .kz-alan th{background:#EDEDED;width:22%;font-weight:600}.kz-alan .kz-tb{background:#D8D8D8;font-weight:700}
    .kz-uzun{height:44px;white-space:pre-wrap}
    .kz-tablo thead th{background:#D8D8D8;font-size:8pt}.kz-tablo tbody th{background:#F2F2F2;font-weight:600;font-size:8pt;white-space:nowrap}
    .kz-tablo td{height:16px}.kz-tablo.imza td{height:26px}.ort{text-align:center}.sag{text-align:right}
    .kz-secim{display:flex;flex-wrap:wrap;gap:4px 16px;padding:3px 4px}
    .kz-kurum{columns:2;column-gap:20px;font-size:8.3pt;line-height:1.35}.kz-kurum div{break-inside:avoid;margin-bottom:5px}
    .kz-alt-bilgi{position:fixed;bottom:-9mm;left:0;right:0;font-size:7.5pt;font-style:italic;color:#444;text-align:center}
  </style></head><body>${govde}${formNo ? `<div class="kz-alt-bilgi">(${e(formNo)})</div>` : ""}
  <script>window.onload=()=>setTimeout(()=>print(),300)<\/script></body></html>`);
  w.document.close();
}

// ---------- Hane dosyası ----------
async function haneDosya(h, sonra) {
  const p = pencere(`<h3>📁 ${e(h.dosyaNo)} · ${e(h.basvuranAdSoyad)}</h3>
    <div class="ozet-satir"><span>📍 ${e([h.adres, h.mahalle, h.ilce].filter(Boolean).join(", "))}</span>${h.telefon ? `<span>📞 ${e(h.telefon)}</span>` : ""}<span>👥 ${sayi(h.kisiSayisi)} kişi</span>${h.aktif ? "" : rozet("pasif")}</div>
    <div class="mesaj u" style="font-size:13px">🔒 Bu dosyada sağlık ve gelir bilgisi gibi özel nitelikli veriler bulunur. Yalnızca kurucu, başkan ve sekreter görür; her açılış kayda geçer.</div>
    <div class="ust" style="margin:6px 0 8px"><h3 style="margin:0;font-size:15px">Sosyal yardım belgeleri</h3><div class="sag" style="flex-wrap:wrap">${Object.entries(SOSYAL_FORMLAR).map(([k, t]) => `<button class="btn kucuk ${k === "Basvuru" ? "" : "ikincil"}" data-yeni="${k}">＋ ${t.kisa}</button>`).join("")}</div></div>
    <div id="sfl"></div>
    <details style="margin-top:12px"><summary class="bag" style="display:inline">🖨️ Boş form yazdır</summary><div class="araclar" style="margin-top:8px">${Object.entries(SOSYAL_FORMLAR).map(([k, t]) => `<button class="btn ikincil kucuk" data-bos="${k}">${t.ikon} ${e(t.ad)}</button>`).join("")}</div></details>
    <div class="alt" style="margin-top:14px"><button class="btn ikincil" data-d>Hane bilgilerini düzenle</button><button class="btn" data-k>Kapat</button></div>`, { genislik: "cok-genis" });
  const ciz = async () => {
    const l = await apiGet(`/api/haneler/${h.id}/formlar`);
    tablo($("#sfl", p), {
      satirlar: l, sayac: false, bos: "Bu haneye ait belge yok. Yukarıdan başvuru formuyla başlayın.", tikla: f => sfAc(h, f.tur, f.id, ciz),
      sutunlar: [{ b: "Tarih", d: f => gun(f.tarih) }, { b: "Belge", d: f => `${SOSYAL_FORMLAR[f.tur]?.ikon || ""} <b>${e(SOSYAL_FORMLAR[f.tur]?.ad || f.tur)}</b>` },
        { b: "Özet", d: f => e(f.ozet || "") }, { b: "Islak imza", d: f => f.taramaVar ? rozet("📎 taranmış", "yesil") : rozet("yok", "sari") }],
    });
  };
  $("[data-k]", p).onclick = p.kapat;
  $("[data-d]", p).onclick = () => { p.kapat(); haneFormu(h, sonra); };
  $$("[data-yeni]", p).forEach(b => b.onclick = () => sfAc(h, b.dataset.yeni, null, ciz));
  $$("[data-bos]", p).forEach(b => b.onclick = () => sfYazdir(b.dataset.bos, {}));
  await ciz();
}

async function sfVarsayilan(h, tur) {
  const ben = oturum.kullanici, bugun = bugunIso();
  if (tur === "Basvuru") return { adSoyad: h.basvuranAdSoyad, tel: h.telefon, adres: [h.adres, h.mahalle, h.ilce, "Adana"].filter(Boolean).join(", "), basvuruTarihi: bugun };
  if (tur === "AcikRiza") return { kisiler: [{ adSoyad: h.basvuranAdSoyad, tarih: gun(bugun), yakinlik: "Kendisi" }] };
  if (tur === "IhtiyacTespit") return { incelemeTarihi: bugun, adSoyad: h.basvuranAdSoyad, cepTel: h.telefon, mahalle: h.mahalle, ilIlce: `${h.ilce || ""} / Adana`, acikAdres: h.adres, gAdSoyad: ben.adSoyad, gGorev: etiket("rol", ben.rol), gGorevYeri: "Türk Kızılay Adana Çukurova Şubesi", gTarih: bugun, gYer: "Şube" };
  return { seri: "A", dernekAdi: "Türk Kızılay Derneği", merkezi: "Adana Çukurova Şubesi", hazirlanisTarihi: bugun, alAdSoyad: h.basvuranAdSoyad, alTel: h.telefon, edAdSoyad: ben.adSoyad, edUnvan: etiket("rol", ben.rol), teslimTarihi: bugun };
}

async function sfAc(h, tur, id, sonra) {
  const t = SOSYAL_FORMLAR[tur];
  let kayit = null, v;
  if (id) { kayit = await apiGet("/api/sosyal-formlar/" + id); v = kayit.veri || {}; }
  else v = await sfVarsayilan(h, tur);
  const p = pencere(`<h3>${t.ikon} ${e(t.ad)} <span class="not" style="font-weight:500">· ${e(h.dosyaNo)} ${e(h.basvuranAdSoyad)}</span></h3>
    ${tur === "AyniTeslim" ? `<div class="araclar"><button class="btn ikincil kucuk" id="gorevden">📦 Tamamlanan görevden malzemeleri doldur</button></div>` : ""}
    <form class="sf-form" novalidate><label style="max-width:240px"><span>Belge tarihi *</span><input type="date" name="__tarih" value="${e(kayit?.tarih || bugunIso())}"></label>${sfFormHtml(t, v)}</form>
    <div class="alt sf-alt" style="flex-wrap:wrap">${id ? `${Yetki.yonetici() ? `<button class="btn ikincil" data-sil>Sil</button>` : ""}<button class="btn ikincil" data-tr>📎 ${kayit.taramaVar ? "Islak imzalı taramayı aç" : "Islak imzalı tarama yükle"}</button>${kayit.taramaVar ? `<button class="btn ikincil" data-trd>Taramayı değiştir</button>` : ""}` : ""}
      <span style="flex:1"></span><button class="btn ikincil" data-y>🖨️ Yazdır</button><button class="btn" data-k>${id ? "Kaydet" : "Kaydet ve dosyaya ekle"}</button></div>`, { genislik: "cok-genis" });
  const oku = () => sfOku(t, $("form", p));
  $("[data-y]", p).onclick = () => sfYazdir(tur, oku(), h);
  $("[data-k]", p).onclick = async ev => {
    const veri = oku(), tarih = $("[name=__tarih]", p).value;
    if (!tarih) return balon("Belge tarihini girin.", "kotu");
    ev.target.disabled = true;
    try {
      const g = { haneId: h.id, tur, tarih, veri, ozet: t.ozet(veri) || null };
      if (id) await apiPut("/api/sosyal-formlar/" + id, g); else await apiPost("/api/sosyal-formlar", g);
      balon("Hane dosyasına kaydedildi."); p.kapat(); sonra?.();
    } catch (x) { balon(x.message, "kotu"); ev.target.disabled = false; }
  };
  const tarama = async () => { const d = await dosyaSec("application/pdf,image/jpeg,image/png"); if (!d) return; try { await dosyaYukle(`/api/sosyal-formlar/${id}/tarama`, d); blobUrlOnbellek.delete(`/api/sosyal-formlar/${id}/tarama`); balon("Islak imzalı tarama eklendi."); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); } };
  $("[data-tr]", p)?.addEventListener("click", () => kayit.taramaVar ? dosyaAc(`/api/sosyal-formlar/${id}/tarama`) : tarama());
  $("[data-trd]", p)?.addEventListener("click", tarama);
  $("[data-sil]", p)?.addEventListener("click", async () => { if (!await onayla("Bu belge hane dosyasından silinecek.", { evet: "Sil" })) return; try { await apiDel("/api/sosyal-formlar/" + id); p.kapat(); balon("Silindi."); sonra?.(); } catch (x) { balon(x.message, "kotu"); } });
  $("#gorevden", p)?.addEventListener("click", async () => {
    const l = (await apiGet("/api/gorevler?durum=Tamamlandi")).filter(g => g.hane?.id === h.id || g.hane?.dosyaNo === h.dosyaNo);
    if (!l.length) return balon("Bu haneye tamamlanmış görev bulunamadı.");
    const g = l[0];
    const kalemler = (g.kalemler || []).filter(k => k.teslimEdildi !== false);
    kalemler.slice(0, 8).forEach((k, i) => {
      const c = $(`[name="${sId("malzeme", i, "cins")}"]`, p), m = $(`[name="${sId("malzeme", i, "miktar")}"]`, p);
      if (c) c.value = k.ad; if (m) m.value = `${sayi(k.miktar)} ${k.birim || ""}`.trim();
    });
    if (g.tamamlanmaTarihi) $(`[name="teslimTarihi"]`, p).value = isoGun(new Date(g.tamamlanmaTarihi));
    if (g.personel?.adSoyad) $(`[name="edAdSoyad"]`, p).value = g.personel.adSoyad;
    balon(`${g.gorevNo} görevinden dolduruldu.`);
  });
}
