"use strict";
/* Kurumsal modüller: gelen-giden evrak, resmî yazılar ve özel günler, toplantılar ve hazırun, üyeler */

// ===================== Gelen · giden evrak =====================
Modul.ekle({
  id: "evrak", ad: "Gelen · giden evrak", ikon: "📨", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan, [id]) {
    const f = { yon: "", yil: new Date().getFullYear(), durum: "", ara: "", bana: false, geciken: false };
    let liste = [];
    alan.innerHTML = sayfaBasligi("Gelen · giden evrak", "Evrak kayıt defteri · havale, cevap takibi ve taranmış ekler", `<button class="btn ikincil" id="eGiden">＋ Giden evrak</button><button class="btn" id="eGelen">＋ Gelen evrak</button>`) + `
      <div class="tiles" id="eOzet"></div>
      <div class="araclar"><select id="eYon"><option value="">Gelen + giden</option><option value="Gelen">Gelen</option><option value="Giden">Giden</option></select>
      <select id="eYil">${[0, 1, 2, 3, 4].map(i => new Date().getFullYear() - i).map(y => `<option>${y}</option>`).join("")}<option value="">Tüm yıllar</option></select>
      <select id="eDurum"><option value="">Tüm durumlar</option>${Object.entries(ETIKET.evrakDurum).map(([k, a]) => `<option value="${k}">${a}</option>`).join("")}</select>
      <input type="search" id="eAra" placeholder="Kayıt no, kurum, konu, sayı…"><label class="kutu"><input type="checkbox" id="eBana">Bana havale edilenler</label><label class="kutu"><input type="checkbox" id="eGec">Gecikenler</label>
      <span class="bosluk"></span><button class="btn ikincil kucuk" id="eDefter">🖨️ Evrak defteri</button></div><div id="eListe"></div>`;
    const sut = [
      { b: "Kayıt no", d: x => `<b>${e(x.kayitNo)}</b><span class="alt-satir">${gun(x.kayitTarihi)}</span>`, yazdir: x => `${x.kayitNo} ${gun(x.kayitTarihi)}` },
      { b: "Yön", d: x => rozet(x.yon, x.yon === "Gelen" ? "mavi" : "gri"), yazdir: x => x.yon },
      { b: "Kurum / konu", d: x => `<b>${e(x.kurum)}</b>${x.gizli ? " 🔒" : ""}<span class="alt-satir">${e(x.konu)}</span>`, yazdir: x => `${x.kurum} — ${x.konu}` },
      { b: "Belge", d: x => `${e(x.belgeSayisi || "—")}<span class="alt-satir">${gun(x.belgeTarihi)}</span>`, yazdir: x => `${x.belgeSayisi || ""} ${gun(x.belgeTarihi)}` },
      { b: "Havale", d: x => e(x.havaleEdilen || "—"), yazdir: x => x.havaleEdilen || "" },
      { b: "Ek", sag: true, d: x => x.ekSayisi ? `📎 ${x.ekSayisi}` : "", yazdir: x => x.ekSayisi || "" },
      { b: "Durum", d: x => rozet(etiket("evrakDurum", x.durum), { Kayitli: "gri", Havalede: "sari", Cevaplandi: "yesil", Kapandi: "gri" }[x.durum]) + (x.ivedilik !== "Normal" ? " " + rozet(etiket("ivedilik", x.ivedilik), "kirmizi") : "") + (x.geciken ? `<span class="alt-satir" style="color:var(--k)">⏰ cevap süresi geçti</span>` : x.cevapGerekli && x.sonCevapTarihi ? `<span class="alt-satir">son cevap: ${gun(x.sonCevapTarihi)}</span>` : ""), yazdir: x => etiket("evrakDurum", x.durum) },
    ];
    const yukle = async () => {
      const q = []; if (f.yon) q.push("yon=" + f.yon); if (f.yil) q.push("yil=" + f.yil); if (f.durum) q.push("durum=" + f.durum);
      if (f.ara) q.push("ara=" + encodeURIComponent(f.ara)); if (f.bana) q.push("bana=true"); if (f.geciken) q.push("geciken=true");
      const [l, s] = await Promise.all([apiGet("/api/evraklar" + (q.length ? "?" + q.join("&") : "")), apiGet("/api/evraklar/ozet")]);
      liste = l;
      $("#eOzet").innerHTML = tile("Bana havale", s.banaHavale, "işlem bekliyor", s.banaHavale > 0) + tile("Cevap bekleyen", s.cevapBekleyen, `${s.suresiYaklasan} tanesinin süresi yaklaşıyor`) + tile("Süresi geçen", s.geciken, "cevap verilmedi", s.geciken > 0) + tile("Bu yıl gelen", s.buYilGelen, "evrak") + tile("Bu yıl giden", s.buYilGiden, "evrak");
      tablo($("#eListe"), { sutunlar: sut, satirlar: liste, tikla: x => evrakDetay(x.id, yukle), bos: "Bu filtreye uyan evrak yok." });
      rozetleriGuncelle();
    };
    let zaman;
    $("#eYon").onchange = ev => { f.yon = ev.target.value; yukle(); };
    $("#eYil").onchange = ev => { f.yil = ev.target.value; yukle(); };
    $("#eDurum").onchange = ev => { f.durum = ev.target.value; yukle(); };
    $("#eAra").oninput = ev => { f.ara = ev.target.value.trim(); clearTimeout(zaman); zaman = setTimeout(yukle, 350); };
    $("#eBana").onchange = ev => { f.bana = ev.target.checked; yukle(); };
    $("#eGec").onchange = ev => { f.geciken = ev.target.checked; yukle(); };
    $("#eGelen").onclick = () => evrakFormu(null, "Gelen", yukle);
    $("#eGiden").onclick = () => evrakFormu(null, "Giden", yukle);
    $("#eDefter").onclick = () => tabloYazdir(`Evrak kayıt defteri ${f.yil || ""} ${f.yon ? "· " + f.yon : ""}`, sut, liste, { yatay: true });
    await yukle();
    if (id) evrakDetay(id, yukle);
  },
});
const EVRAK_ALANLARI = yon => [
  { ad: "kurum", etiket: yon === "Gelen" ? "Gönderen kurum" : "Gönderilen kurum", zorunlu: true, genis: true },
  { ad: "konu", etiket: "Konu", zorunlu: true, genis: true },
  { ad: "belgeSayisi", etiket: "Belge sayısı" }, { ad: "belgeTarihi", etiket: "Belge tarihi", tur: "tarih" },
  { ad: "ozet", etiket: "Özet", tur: "alan", genis: true },
  { ad: "dosyaKodu", etiket: "Dosya / SDP kodu" }, { ad: "teslimSekli", etiket: "Teslim şekli", tur: "secim", bosSecenek: "—", secenekler: ["Elden", "Posta", "Kargo", "KEP", "E-posta", "DETSİS / EBYS", "Faks"] },
  { ad: "ivedilik", etiket: "İvedilik", tur: "secim", secenekler: Object.entries(ETIKET.ivedilik) },
  { ad: "gizli", etiket: "Gizli (yalnızca yönetim ve havale edilen görür)", tur: "onay" },
  { ad: "cevapGerekli", etiket: "Cevap gerekli", tur: "onay" }, { ad: "sonCevapTarihi", etiket: "Son cevap tarihi", tur: "tarih" },
];
function evrakFormu(x, yon, sonra, { ilgiliEvrakId = null } = {}) {
  yon = x?.yon || yon;
  const alanlar = EVRAK_ALANLARI(yon);
  return formPenceresi({
    baslik: x ? `${x.kayitNo} · düzenle` : `Yeni ${yon.toLocaleLowerCase("tr-TR")} evrak`, alanlar,
    deger: x || { ivedilik: "Normal", belgeTarihi: bugunIso() },
    kaydet: async v => {
      const govde = { ...v, yon, ilgiliEvrakId: x?.ilgiliEvrakId ?? ilgiliEvrakId, resmiYaziId: x?.resmiYaziId ?? null };
      const s = x ? await apiPut("/api/evraklar/" + x.id, govde) : await apiPost("/api/evraklar", govde);
      balon(x ? "Kaydedildi." : `${s.kayitNo} numarasıyla kaydedildi.`); sonra?.();
      if (!x) evrakDetay(s.id, sonra);
      return s;
    },
  });
}
async function evrakDetay(id, sonra) {
  const { evrak: x, ilgili, cevaplar } = await apiGet("/api/evraklar/" + id);
  const kapali = x.durum === "Kapandi";
  const p = pencere(`<h3>${e(x.kayitNo)} · ${e(x.yon)} evrak ${rozet(etiket("evrakDurum", x.durum))}${x.gizli ? " 🔒" : ""}</h3>
    <dl class="ayr"><dt>Kurum</dt><dd>${e(x.kurum)}</dd><dt>Konu</dt><dd>${e(x.konu)}</dd>${x.ozet ? `<dt>Özet</dt><dd style="white-space:pre-line">${e(x.ozet)}</dd>` : ""}
    <dt>Belge</dt><dd>${e(x.belgeSayisi || "—")} · ${gun(x.belgeTarihi) || "—"}</dd><dt>Kayıt tarihi</dt><dd>${tarih(x.kayitTarihi)}</dd>
    <dt>Dosya kodu</dt><dd>${e(x.dosyaKodu || "—")}</dd><dt>Teslim şekli</dt><dd>${e(x.teslimSekli || "—")}</dd><dt>İvedilik</dt><dd>${e(etiket("ivedilik", x.ivedilik))}</dd>
    ${x.cevapGerekli ? `<dt>Son cevap</dt><dd>${gun(x.sonCevapTarihi) || "—"}</dd>` : ""}
    ${x.havaleEdilen ? `<dt>Havale</dt><dd>${e(x.havaleEdilen)} · ${tarih(x.havaleTarihi)}${x.havaleNotu ? `<br><small>${e(x.havaleNotu)}</small>` : ""}</dd>` : ""}
    ${x.kapanisNotu ? `<dt>Kapanış notu</dt><dd>${e(x.kapanisNotu)}</dd>` : ""}
    ${ilgili ? `<dt>İlgili evrak</dt><dd><a href="#" data-ev="${ilgili.id}">${e(ilgili.kayitNo)} · ${e(ilgili.konu)}</a></dd>` : ""}
    ${cevaplar?.length ? `<dt>Cevaplar</dt><dd>${cevaplar.map(c => `<a href="#" data-ev="${c.id}">${e(c.kayitNo)} · ${e(c.konu)}</a>`).join("<br>")}</dd>` : ""}</dl>
    <h3 style="font-size:15px">Ekler</h3>
    <div class="liste">${x.ekler?.length ? x.ekler.map(k => `<div class="s"><div class="b"><b><a href="#" data-ek="${k.id}">📎 ${e(k.ad)}</a></b><small>${sayi(k.boyut / 1024, 0)} KB · ${kisaTarih(k.yuklemeTarihi)}</small></div>${!kapali ? `<button class="btn ikincil kucuk" data-eksil="${k.id}">Sil</button>` : ""}</div>`).join("") : `<div class="bos" style="padding:10px">Ek yok.</div>`}</div>
    <div class="alt" style="flex-wrap:wrap;margin-top:12px">
      ${!kapali ? `<button class="btn ikincil" data-ekle>📎 Ek yükle</button><button class="btn ikincil" data-hv>Havale et</button>${x.yon === "Gelen" ? `<button class="btn ikincil" data-cv>Cevap yaz (giden)</button>` : ""}<button class="btn ikincil" data-d>Düzenle</button><button class="btn ikincil" data-kp>Kapat</button>`
      : Yetki.yonetici() ? `<button class="btn ikincil" data-ya>Yeniden aç</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  const yenile = () => { p.kapat(); sonra?.(); evrakDetay(id, sonra); };
  $("[data-k]", p).onclick = p.kapat;
  $$("[data-ev]", p).forEach(a => a.onclick = ev => { ev.preventDefault(); p.kapat(); evrakDetay(a.dataset.ev, sonra); });
  $$("[data-ek]", p).forEach(a => a.onclick = ev => { ev.preventDefault(); dosyaAc(`/api/evraklar/ek/${a.dataset.ek}`); });
  $$("[data-eksil]", p).forEach(b => b.onclick = async () => { if (!await onayla("Ek silinecek.")) return; try { await apiDel(`/api/evraklar/ek/${b.dataset.eksil}`); yenile(); } catch (x) { balon(x.message, "kotu"); } });
  $("[data-ekle]", p)?.addEventListener("click", async () => {
    const d = await dosyaSec(); if (!d) return;
    if (d.size > 25 * 1024 * 1024) return balon("Dosya en fazla 25 MB olabilir.", "kotu");
    try { await dosyaYukle(`/api/evraklar/${id}/ek`, d); balon("Ek yüklendi."); yenile(); } catch (x) { balon(x.message, "kotu"); }
  });
  $("[data-hv]", p)?.addEventListener("click", async () => {
    const kisiler = await apiGet("/api/evraklar/havale-kisileri");
    const s = await formPenceresi({
      baslik: "Havale et", genislik: "", dugme: "Havale et",
      alanlar: [{ ad: "kullaniciId", etiket: "Kime", tur: "secim", zorunlu: true, bosSecenek: "Seçin…", secenekler: kisiler.map(k => [k.id, `${k.adSoyad} · ${k.unvan || etiket("rol", k.rol)}`]), genis: true }, { ad: "not", etiket: "Havale notu", tur: "alan", genis: true }],
      kaydet: v => apiPost(`/api/evraklar/${id}/havale`, v),
    });
    if (s) { balon("Havale edildi, kişiye bildirim gitti."); yenile(); }
  });
  $("[data-cv]", p)?.addEventListener("click", () => { p.kapat(); evrakFormu(null, "Giden", sonra, { ilgiliEvrakId: id }); });
  $("[data-d]", p)?.addEventListener("click", () => { p.kapat(); evrakFormu(x, x.yon, () => { sonra?.(); evrakDetay(id, sonra); }); });
  $("[data-kp]", p)?.addEventListener("click", async () => {
    const n = await sor("Evrakı kapat", "Kapanış notu (isteğe bağlı)", { zorunlu: false, cokSatir: true });
    if (n === null) return;
    try { await apiPost(`/api/evraklar/${id}/kapat`, { not: n || null }); balon("Evrak kapatıldı."); yenile(); } catch (x) { balon(x.message, "kotu"); }
  });
  $("[data-ya]", p)?.addEventListener("click", async () => { try { await apiPost(`/api/evraklar/${id}/yeniden-ac`); yenile(); } catch (x) { balon(x.message, "kotu"); } });
}

// ===================== Resmî yazılar ve özel günler =====================
Modul.ekle({
  id: "yazilar", ad: "Resmî yazılar", ikon: "📝", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan) {
    icSekmeler(alan, [["yazilar", "Resmî yazılar"], ["ozel", "Özel günler takvimi"]], "yazilar", (k, a) => k === "yazilar" ? yaziListesi(a) : ozelGunler(a));
  },
});
async function yaziListesi(alan) {
  let liste = [], ara = "", durum = "";
  alan.innerHTML = `<div class="araclar"><select id="yDurum"><option value="">Tüm durumlar</option>${Object.entries(ETIKET.yaziDurum).map(([k, a]) => `<option value="${k}">${a}</option>`).join("")}</select>
    <input type="search" id="yAra" placeholder="Sayı, muhatap, konu…"><span class="bosluk"></span><button class="btn" id="yYeni">＋ Yeni yazı</button></div><div id="yListe"></div>`;
  const ciz = () => tablo($("#yListe"), {
    satirlar: liste.filter(y => icerir([y.sayiNo, y.muhatap, y.konu].join(" "), ara)), tikla: y => yaziDetay(y.id, yukle), bos: "Yazı yok.",
    sutunlar: [
      { b: "Sayı", d: y => `<b>${e(y.sayiNo)}</b><span class="alt-satir">${gun(y.yaziTarihi)}</span>` },
      { b: "Muhatap / konu", d: y => `<b>${e(y.muhatap)}</b><span class="alt-satir">${e(y.konu)}</span>` },
      { b: "Tür", d: y => e(etiket("yazi", y.tur)) + (y.otomatikHazirlandi ? `<span class="alt-satir">🤖 otomatik taslak</span>` : "") },
      { b: "Etkinlik", d: y => y.etkinlikBaslangic ? `${gun(y.etkinlikBaslangic)}${y.etkinlikBitis && y.etkinlikBitis !== y.etkinlikBaslangic ? " – " + gun(y.etkinlikBitis) : ""}` : "—" },
      { b: "Durum", d: y => rozet(etiket("yaziDurum", y.durum), { Taslak: "gri", ImzaBekliyor: "sari", Gonderildi: "mavi", IzinVerildi: "yesil", Reddedildi: "kirmizi" }[y.durum]) + (y.taramaVar ? " 📎" : "") },
    ],
  });
  const yukle = async () => { liste = await apiGet("/api/yazilar" + (durum ? "?durum=" + durum : "")); ciz(); };
  $("#yDurum").onchange = ev => { durum = ev.target.value; yukle(); };
  $("#yAra").oninput = ev => { ara = ev.target.value; ciz(); };
  $("#yYeni").onclick = async () => {
    const s = await formPenceresi({
      baslik: "Yeni resmî yazı", dugme: "Taslağı hazırla", deger: { tur: "Stant" },
      ustHtml: `<div class="mesaj i">Bilgileri girin; konu ve metin şablona göre otomatik hazırlanır, sonra düzenleyebilirsiniz.</div>`,
      alanlar: [
        { ad: "tur", etiket: "Yazı türü", tur: "secim", secenekler: Object.entries(ETIKET.yazi) },
        { ad: "muhatap", etiket: "Muhatap kurum", zorunlu: true, yerTutucu: "Örn. Çukurova Kaymakamlığı" },
        { ad: "etkinlikAdi", etiket: "Etkinlik adı", genis: true },
        { ad: "baslangic", etiket: "Başlangıç tarihi", tur: "tarih" }, { ad: "bitis", etiket: "Bitiş tarihi", tur: "tarih" },
        { ad: "saat", etiket: "Saat", yerTutucu: "10.00 - 17.00" }, { ad: "yer", etiket: "Yer" },
        { ad: "aciklama", etiket: "Ek açıklama", tur: "alan", genis: true }, { ad: "ekler", etiket: "Ekler", genis: true },
        { ad: "imzaAdSoyad", etiket: "İmza ad soyad (boşsa şube başkanı)" }, { ad: "imzaUnvan", etiket: "İmza unvanı (boşsa Şube Başkanı)" },
      ],
      kaydet: v => apiPost("/api/yazilar", v),
    });
    if (s) { await yukle(); yaziDetay(s.id, yukle); }
  };
  await yukle();
}
async function yaziDetay(id, sonra) {
  const y = await apiGet("/api/yazilar/" + id);
  const alanlar = [
    { ad: "muhatap", etiket: "Muhatap", zorunlu: true, genis: true }, { ad: "konu", etiket: "Konu", zorunlu: true, genis: true },
    { ad: "metin", etiket: "Metin", tur: "alan", satir: 12, zorunlu: true, genis: true }, { ad: "ekler", etiket: "Ekler", genis: true },
    { ad: "imzaAdSoyad", etiket: "İmza ad soyad", zorunlu: true }, { ad: "imzaUnvan", etiket: "İmza unvanı", zorunlu: true },
    { ad: "yaziTarihi", etiket: "Yazı tarihi", tur: "tarih" }, { ad: "durum", etiket: "Durum", tur: "secim", secenekler: Object.entries(ETIKET.yaziDurum) },
    { ad: "notlar", etiket: "İç notlar (yazıda görünmez)", tur: "alan", genis: true },
  ];
  formPenceresi({
    baslik: `${y.sayiNo} · ${etiket("yazi", y.tur)}`, alanlar, deger: y, genislik: "cok-genis",
    ekDugmeler: `<button type="button" class="btn ikincil" data-yz>🖨️ Yazdır</button><button type="button" class="btn ikincil" data-tr>📎 ${y.taramaVar ? "Taramayı aç" : "Islak imzalı tarama yükle"}</button>${y.taramaVar ? `<button type="button" class="btn ikincil" data-trd>Taramayı değiştir</button>` : ""}`,
    kaydet: async v => { if (v.yaziTarihi) v.yaziTarihi = v.yaziTarihi + "T09:00:00"; await apiPut("/api/yazilar/" + id, v); balon("Kaydedildi."); sonra?.(); },
  });
  const p = pencereYigini[pencereYigini.length - 1];
  const taramaYukle = async () => { const d = await dosyaSec(); if (!d) return; try { await dosyaYukle(`/api/yazilar/${id}/tarama`, d); balon("Tarama yüklendi."); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); } };
  $("[data-tr]", p).onclick = () => y.taramaVar ? dosyaAc(`/api/yazilar/${id}/tarama`) : taramaYukle();
  $("[data-trd]", p)?.addEventListener("click", taramaYukle);
  $("[data-yz]", p).onclick = () => {
    const { v } = formOku(p, alanlar);
    yazdir(`Resmî yazı ${y.sayiNo}`, `
      <div style="display:flex;justify-content:space-between"><div>Sayı: ${e(y.sayiNo)}<br>Konu: ${e(v.konu)}</div><div>${gun(v.yaziTarihi || y.yaziTarihi)}</div></div>
      <p style="text-align:center;font-weight:700;margin:28px 0 20px;text-transform:uppercase">${e(v.muhatap)}</p>
      <div class="yazi">${e(v.metin)}</div>
      <div style="margin:50px 0 0 auto;width:260px;text-align:center"><b>${e(v.imzaAdSoyad)}</b><br>${e(v.imzaUnvan)}</div>
      ${v.ekler ? `<p style="margin-top:40px"><b>Ekler:</b><br><span style="white-space:pre-line">${e(v.ekler)}</span></p>` : ""}`);
  };
}
async function ozelGunler(alan) {
  const ciz = async () => {
    const l = await apiGet("/api/ozel-gunler");
    alan.innerHTML = `<div class="araclar"><div class="not">Bu günlerden belirtilen süre önce, ilgili kuruma izin yazısı taslağı kendiliğinden hazırlanır.</div><span class="bosluk"></span><button class="btn" id="oYeni">＋ Özel gün ekle</button></div><div id="oListe"></div>`;
    tablo($("#oListe"), {
      satirlar: l, tikla: x => ozelGunFormu(x.gun, ciz), bos: "Özel gün yok.", sutunlar: [
        { b: "Gün", d: x => `<b>${e(x.gun.ad)}</b><span class="alt-satir">${e(x.gun.etkinlik)}</span>` },
        { b: "Tarih", d: x => `${x.gun.gun}.${String(x.gun.ay).padStart(2, "0")}${x.gun.yil ? "." + x.gun.yil : " (her yıl)"} · ${x.gun.sureGun} gün` },
        { b: "Sıradaki", d: x => gun(x.siradaki) || "—" }, { b: "Taslak", d: x => `${x.gun.kacGunOnce} gün önce` },
        { b: "Muhatap", d: x => e(x.gun.muhatap) }],
    });
    $("#oYeni").onclick = () => ozelGunFormu(null, ciz);
  };
  await ciz();
}
function ozelGunFormu(g, sonra) {
  return formPenceresi({
    baslik: g ? g.ad : "Yeni özel gün", deger: g || { sureGun: 1, kacGunOnce: 20, aktif: true, muhatap: "Çukurova Kaymakamlığı" },
    alanlar: [
      { ad: "ad", etiket: "Adı", zorunlu: true, yerTutucu: "Örn. Kızılay Haftası" }, { ad: "etkinlik", etiket: "Etkinlik", zorunlu: true, yerTutucu: "Stant açılması" },
      { ad: "gun", etiket: "Gün", tur: "sayi", zorunlu: true }, { ad: "ay", etiket: "Ay", tur: "secim", secenekler: ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"].map((a, i) => [i + 1, a]) },
      { ad: "yil", etiket: "Yıl (boşsa her yıl)", tur: "sayi" }, { ad: "sureGun", etiket: "Süre (gün)", tur: "sayi", zorunlu: true },
      { ad: "kacGunOnce", etiket: "Kaç gün önce taslak hazırlansın", tur: "sayi", zorunlu: true }, { ad: "yer", etiket: "Yer" },
      { ad: "muhatap", etiket: "Muhatap kurum", zorunlu: true, genis: true }, { ad: "aktif", etiket: "Aktif", tur: "onay", genis: true },
    ],
    kaydet: async v => { v.ay = +v.ay; v.gun = Math.round(v.gun); v.sureGun = Math.round(v.sureGun); v.kacGunOnce = Math.round(v.kacGunOnce); v.yil = v.yil ? Math.round(v.yil) : null; g ? await apiPut("/api/ozel-gunler/" + g.id, v) : await apiPost("/api/ozel-gunler", v); balon("Kaydedildi."); sonra?.(); },
  });
}

// ===================== Toplantılar ve hazırun =====================
Modul.ekle({
  id: "toplantilar", ad: "Toplantılar · hazırun", ikon: "🗓️", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan) {
    let tur = "";
    alan.innerHTML = sayfaBasligi("Toplantılar ve hazırun", "Kurul toplantıları · hazırun listesi, katılım ve ıslak imzalı tarama", `<button class="btn" id="tYeni">＋ Yeni toplantı</button>`) + `
      <div class="araclar"><select id="tTur"><option value="">Tüm kurullar</option>${Object.entries(ETIKET.toplanti).map(([k, a]) => `<option value="${k}">${a}</option>`).join("")}</select></div><div id="tListe"></div>`;
    const yukle = async () => {
      const l = await apiGet("/api/toplantilar" + (tur ? "?tur=" + tur : ""));
      tablo($("#tListe"), {
        satirlar: l, tikla: t => toplantiDetay(t.id, yukle), bos: "Toplantı yok.", sutunlar: [
          { b: "Toplantı", d: t => `<b>${e(etiket("toplanti", t.tur))}</b>${t.olaganustu ? " " + rozet("Olağanüstü", "sari") : ""}<span class="alt-satir">Sıra no: ${e(t.siraNo || "—")}</span>` },
          { b: "Tarih", d: t => tarih(t.tarih) }, { b: "Yer", d: t => e(t.yer) },
          { b: "Katılım", d: t => `${t.katilanSayisi} / ${t.katilimciSayisi}` }, { b: "Tarama", d: t => t.taramaVar ? "📎 var" : "—" }],
      });
    };
    $("#tTur").onchange = ev => { tur = ev.target.value; yukle(); };
    $("#tYeni").onclick = () => toplantiFormu(null, yukle);
    await yukle();
  },
});
async function toplantiFormu(t, sonra) {
  let katilimcilar = t ? t.katilimcilar.map(k => ({ adSoyad: k.adSoyad, unvan: k.unvan, uyeId: k.uyeId, kullaniciId: k.kullaniciId })) : [];
  const alanlar = [
    { ad: "tur", etiket: "Kurul", tur: "secim", secenekler: Object.entries(ETIKET.toplanti) }, { ad: "olaganustu", etiket: "Olağanüstü toplantı", tur: "onay" },
    { ad: "tarih", etiket: "Tarih ve saat", tur: "tarihSaat", zorunlu: true }, { ad: "siraNo", etiket: "Sıra no (boşsa otomatik)" },
    { ad: "yer", etiket: "Yer", zorunlu: true, genis: true }, { ad: "gundem", etiket: "Gündem (her satıra bir madde)", tur: "alan", satir: 5, genis: true },
    { ad: "notlar", etiket: "Notlar", tur: "alan", genis: true },
  ];
  const deger = t ? { ...t, gundem: (t.gundem || []).join("\n") } : { tur: "YonetimKurulu", yer: "Şube hizmet binası", tarih: new Date().toISOString() };
  const p0 = formPenceresi({
    baslik: t ? "Toplantıyı düzenle" : "Yeni toplantı", alanlar, deger, genislik: "cok-genis",
    ustHtml: "",
    kaydet: async v => {
      v.gundem = (v.gundem || "").split("\n").map(s => s.trim()).filter(Boolean);
      v.katilimcilar = katilimcilar;
      t ? await apiPut("/api/toplantilar/" + t.id, v) : await apiPost("/api/toplantilar", v);
      balon("Kaydedildi."); sonra?.();
    },
  });
  const p = pencereYigini[pencereYigini.length - 1];
  const kutu = document.createElement("div");
  kutu.innerHTML = `<div class="form-baslik" style="display:flex;align-items:center;gap:10px">Hazırun listesi <span style="flex:1"></span><button type="button" class="btn ikincil kucuk" data-on>Kurul üyelerini getir</button><button type="button" class="btn ikincil kucuk" data-ek>＋ Kişi ekle</button></div><div id="kl"></div>`;
  $(".alt", p.form).before(kutu);
  const ciz = () => {
    $("#kl", p).innerHTML = katilimcilar.length ? `<table><tbody>${katilimcilar.map((k, i) => `<tr><td style="width:30px">${i + 1}</td><td>${e(k.adSoyad)}</td><td>${e(k.unvan || "")}</td><td style="width:40px"><button type="button" class="btn ikincil kucuk" data-sil="${i}">✕</button></td></tr>`).join("")}</tbody></table>` : `<div class="bos" style="padding:10px">Henüz kişi yok.</div>`;
    $$("[data-sil]", p).forEach(b => b.onclick = () => { katilimcilar.splice(+b.dataset.sil, 1); ciz(); });
  };
  ciz();
  $("[data-on]", kutu).onclick = async () => {
    const tur = $("[name=tur]", p).value;
    try { const l = await apiGet("/api/uyeler/hazirun-onerisi?tur=" + tur); const var_ = new Set(katilimcilar.map(k => k.adSoyad)); l.forEach(k => { if (!var_.has(k.adSoyad)) katilimcilar.push(k); }); ciz(); balon(`${l.length} kişi listelendi.`); }
    catch (x) { balon(x.message, "kotu"); }
  };
  $("[data-ek]", kutu).onclick = async () => { const a = await sor("Kişi ekle", "Ad soyad"); if (!a) return; const u = await sor("Kişi ekle", "Unvan / görev", { zorunlu: false }); katilimcilar.push({ adSoyad: a, unvan: u || null }); ciz(); };
  return p0;
}
async function toplantiDetay(id, sonra) {
  const { toplanti: t, taramaVar } = await apiGet("/api/toplantilar/" + id);
  const p = pencere(`<h3>${e(etiket("toplanti", t.tur))}${t.olaganustu ? " (olağanüstü)" : ""} · ${e(t.siraNo || "")}</h3>
    <dl class="ayr"><dt>Tarih</dt><dd>${tarih(t.tarih)}</dd><dt>Yer</dt><dd>${e(t.yer)}</dd>${t.notlar ? `<dt>Notlar</dt><dd>${e(t.notlar)}</dd>` : ""}</dl>
    ${(t.gundem || []).length ? `<h3 style="font-size:15px">Gündem</h3><ol>${t.gundem.map(g => `<li>${e(g)}</li>`).join("")}</ol>` : ""}
    <h3 style="font-size:15px">Hazırun · katılım</h3>
    ${t.katilimcilar.length ? `<table><thead><tr><th>#</th><th>Ad soyad</th><th>Unvan</th><th>Katıldı</th></tr></thead><tbody>${t.katilimcilar.map(k => `<tr><td>${k.sira}</td><td>${e(k.adSoyad)}</td><td>${e(k.unvan || "")}</td>
      <td><select data-kat="${k.id}" style="width:auto;padding:5px 8px"><option value="">—</option><option value="true" ${k.katildi === true ? "selected" : ""}>Katıldı</option><option value="false" ${k.katildi === false ? "selected" : ""}>Katılmadı</option></select></td></tr>`).join("")}</tbody></table>` : `<div class="bos">Hazırun listesi boş.</div>`}
    <div class="alt" style="flex-wrap:wrap;margin-top:12px"><button class="btn ikincil" data-hz>🖨️ Hazırun listesi</button><button class="btn ikincil" data-tr>📎 ${taramaVar ? "Taramayı aç" : "Islak imzalı tarama yükle"}</button>
      <button class="btn ikincil" data-d>Düzenle</button>${t.katilimcilar.length ? `<button class="btn" data-kk>Katılımı kaydet</button>` : ""}<button class="btn ikincil" data-k>Kapat</button></div>`, { genislik: "genis" });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-d]", p).onclick = () => { p.kapat(); toplantiFormu(t, sonra); };
  $("[data-tr]", p).onclick = async () => {
    if (taramaVar) return dosyaAc(`/api/toplantilar/${id}/tarama`);
    const d = await dosyaSec(); if (!d) return;
    try { await dosyaYukle(`/api/toplantilar/${id}/tarama`, d); balon("Tarama yüklendi."); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); }
  };
  $("[data-kk]", p)?.addEventListener("click", async () => {
    const l = $$("[data-kat]", p).map(s => ({ katilimciId: s.dataset.kat, katildi: s.value === "" ? null : s.value === "true" }));
    try { await apiPost(`/api/toplantilar/${id}/katilim`, l); balon("Katılım kaydedildi."); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); }
  });
  $("[data-hz]", p).onclick = () => yazdir("Hazırun listesi", `<h1>${e(etiket("toplanti", t.tur))} Toplantısı Hazırun Listesi</h1>
    <p>Toplantı sıra no: <b>${e(t.siraNo || "")}</b>${t.olaganustu ? " (Olağanüstü)" : ""} · Tarih: <b>${tarih(t.tarih)}</b> · Yer: <b>${e(t.yer)}</b></p>
    ${(t.gundem || []).length ? `<h2>Gündem</h2><ol>${t.gundem.map(g => `<li>${e(g)}</li>`).join("")}</ol>` : ""}
    <table><thead><tr><th style="width:36px">#</th><th>Ad soyad</th><th>Unvan</th><th style="width:170px">İmza</th></tr></thead><tbody>${t.katilimcilar.map(k => `<tr style="height:34px"><td>${k.sira}</td><td>${e(k.adSoyad)}</td><td>${e(k.unvan || "")}</td><td></td></tr>`).join("")}</tbody></table>`);
}

// ===================== Üyeler ve kurullar =====================
const KURUL = { YonetimKurulu: "Yönetim Kurulu", GenelKurul: "Genel Kurul", DivanDenetim: "Divan / Denetim" };
Modul.ekle({
  id: "uyeler", ad: "Üyeler ve kurullar", ikon: "🪪", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan) {
    let liste = [], ara = "", kurul = "", ayrilan = false;
    alan.innerHTML = sayfaBasligi("Üyeler ve kurullar", "Dernek üyeleri · T.C. numaraları listede maskelidir", `<button class="btn ikincil" id="uBos">🖨️ Boş üye formu</button><button class="btn" id="uYeni">＋ Yeni üye</button>`) + `
      <div class="araclar"><input type="search" id="uAra" placeholder="Ad, üye no, telefon…"><select id="uKurul"><option value="">Tüm üyeler</option>${Object.entries(KURUL).map(([k, a]) => `<option value="${k}">${a}</option>`).join("")}</select>
      <label class="kutu"><input type="checkbox" id="uAyr">Ayrılan üyeler</label><span class="bosluk"></span><button class="btn ikincil kucuk" id="uYaz">🖨️ Üye listesi</button><button class="btn ikincil kucuk" id="uCsv">⬇ Excel (CSV)</button></div><div id="uListe"></div>`;
    const sut = [
      { b: "Ad soyad", d: u => `<b>${e(u.adSoyad)}</b><span class="alt-satir">${e(u.tcKimlikNo || "")}</span>`, yazdir: u => u.adSoyad },
      { b: "Üye no", d: u => e(u.uyeNo || "—"), yazdir: u => u.uyeNo || "" },
      { b: "Unvan / kurul", d: u => `${e(u.unvan || "")}<span class="alt-satir">${e((u.kurullar || []).map(k => KURUL[k] || k).join(", "))}</span>`, yazdir: u => [u.unvan, ...(u.kurullar || []).map(k => KURUL[k] || k)].filter(Boolean).join(", ") },
      { b: "İletişim", d: u => `${e(u.telefon || "—")}<span class="alt-satir">${e(u.eposta || "")}</span>`, yazdir: u => `${u.telefon || ""} ${u.eposta || ""}` },
      { b: "YK karar", d: u => u.kararNo ? `${e(u.kararNo)}<span class="alt-satir">${gun(u.kararTarihi)}</span>` : "—", yazdir: u => u.kararNo ? `${u.kararNo} / ${gun(u.kararTarihi)}` : "" },
      { b: "Durum", d: u => u.ayrilmaTarihi ? rozet("Ayrıldı " + gun(u.ayrilmaTarihi)) : u.aktif ? rozet("Aktif", "yesil") : rozet("Pasif"), yazdir: u => u.ayrilmaTarihi ? "Ayrıldı" : u.aktif ? "Aktif" : "Pasif" },
    ];
    const ciz = () => { const f = liste.filter(u => !kurul || (u.kurullar || []).includes(kurul)); tablo($("#uListe"), { sutunlar: sut, satirlar: f, tikla: u => uyeDetay(u.id, yukle), satirSinifi: u => u.aktif ? "" : "soluk" }); return f; };
    let zaman;
    const yukle = async () => { liste = await apiGet("/api/uyeler?" + (ayrilan ? "ayrilanlar=true&" : "") + (ara ? "ara=" + encodeURIComponent(ara) : "")); ciz(); };
    $("#uAra").oninput = ev => { ara = ev.target.value.trim(); clearTimeout(zaman); zaman = setTimeout(yukle, 300); };
    $("#uKurul").onchange = ev => { kurul = ev.target.value; ciz(); };
    $("#uAyr").onchange = ev => { ayrilan = ev.target.checked; yukle(); };
    $("#uYaz").onclick = () => tabloYazdir("Üye listesi", sut, ciz());
    $("#uCsv").onclick = () => csvIndir("uyeler", sut, ciz());
    $("#uYeni").onclick = () => uyeFormu(null, yukle);
    $("#uBos").onclick = () => uyeFormuYazdir({}, null);
    await yukle();
  },
});
const UYE_ALANLARI = [
  { tur: "baslik", etiket: "Kimlik" },
  { ad: "adSoyad", etiket: "Ad soyad", zorunlu: true }, { ad: "tcKimlikNo", etiket: "T.C. kimlik no", uzunluk: 11 },
  { ad: "babaAdi", etiket: "Baba adı" }, { ad: "anaAdi", etiket: "Ana adı" },
  { ad: "dogumYeri", etiket: "Doğum yeri" }, { ad: "dogumTarihi", etiket: "Doğum tarihi", tur: "tarih" },
  { ad: "cinsiyet", etiket: "Cinsiyet", tur: "secim", bosSecenek: "—", secenekler: ["Kadın", "Erkek"] }, { ad: "medeniHal", etiket: "Medeni hal", tur: "secim", bosSecenek: "—", secenekler: ["Bekâr", "Evli", "Dul", "Boşanmış"] },
  { ad: "kanGrubu", etiket: "Kan grubu", tur: "secim", bosSecenek: "—", secenekler: KAN },
  { tur: "baslik", etiket: "Nüfus kaydı" },
  { ad: "nufusIl", etiket: "İl" }, { ad: "nufusIlce", etiket: "İlçe" }, { ad: "nufusMahalleKoy", etiket: "Mahalle / köy" },
  { ad: "ciltNo", etiket: "Cilt no" }, { ad: "aileSiraNo", etiket: "Aile sıra no" }, { ad: "siraNo", etiket: "Sıra no" },
  { tur: "baslik", etiket: "Meslek ve iletişim" },
  { ad: "meslek", etiket: "Meslek" }, { ad: "ogrenimDurumu", etiket: "Öğrenim durumu", tur: "secim", bosSecenek: "—", secenekler: ["İlkokul", "Ortaokul", "Lise", "Ön lisans", "Lisans", "Yüksek lisans", "Doktora"] },
  { ad: "isYeri", etiket: "İş yeri", genis: true },
  { ad: "telefon", etiket: "Telefon", tur: "tel" }, { ad: "eposta", etiket: "E-posta", tur: "eposta" },
  { ad: "ikametAdresi", etiket: "İkamet adresi", tur: "alan", satir: 2, genis: true }, { ad: "isAdresi", etiket: "İş adresi", tur: "alan", satir: 2, genis: true },
  { tur: "baslik", etiket: "Üyelik" },
  { ad: "uyeNo", etiket: "Üye no" }, { ad: "unvan", etiket: "Unvan / görev" },
  { ad: "tavsiyeEden1", etiket: "Tavsiye eden üye 1" }, { ad: "tavsiyeEden2", etiket: "Tavsiye eden üye 2" },
  { ad: "basvuruTarihi", etiket: "Başvuru tarihi", tur: "tarih" }, { ad: "kararTarihi", etiket: "YK karar tarihi", tur: "tarih" }, { ad: "kararNo", etiket: "YK karar no" },
  { ad: "k_YonetimKurulu", etiket: "Yönetim Kurulu üyesi", tur: "onay" }, { ad: "k_GenelKurul", etiket: "Genel Kurul üyesi", tur: "onay" }, { ad: "k_DivanDenetim", etiket: "Divan / Denetim Kurulu üyesi", tur: "onay" },
  { ad: "engelBeyani", etiket: "Üyeliğe engel hâlim olmadığını beyan ederim", tur: "onay", genis: true }, { ad: "kvkkOnay", etiket: "KVKK aydınlatma metni onaylandı", tur: "onay", genis: true },
  { ad: "aktif", etiket: "Aktif üye", tur: "onay", genis: true },
  { tur: "baslik", etiket: "Ayrılma" },
  { ad: "ayrilmaTarihi", etiket: "Ayrılma tarihi", tur: "tarih" }, { ad: "ayrilmaNedeni", etiket: "Ayrılma nedeni" },
  { ad: "notlar", etiket: "Notlar", tur: "alan", genis: true },
];
function uyeFormu(u, sonra) {
  const deger = u ? { ...u } : { aktif: true, kvkkOnay: true, engelBeyani: true, basvuruTarihi: bugunIso(), k_GenelKurul: true };
  if (u) (u.kurullar || []).forEach(k => deger["k_" + k] = true);
  return formPenceresi({
    baslik: u ? `${u.adSoyad} · üye kaydı` : "Yeni üye", alanlar: UYE_ALANLARI, deger, genislik: "cok-genis",
    kaydet: async v => {
      if (v.tcKimlikNo && !/^[1-9]\d{10}$/.test(v.tcKimlikNo)) throw new Error("T.C. kimlik numarası 11 haneli olmalı.");
      v.kurullar = Object.keys(KURUL).filter(k => v["k_" + k]); Object.keys(KURUL).forEach(k => delete v["k_" + k]);
      v.ayrintili = true;
      const s = u ? await apiPut("/api/uyeler/" + u.id, v) : await apiPost("/api/uyeler", v);
      balon("Kaydedildi."); sonra?.(); return s;
    },
  });
}
async function uyeDetay(id, sonra) {
  const u = await apiGet("/api/uyeler/" + id);
  const p = pencere(`<div style="display:flex;gap:14px;align-items:center;margin-bottom:12px"><div id="uf" style="width:84px;height:104px;border-radius:10px;background:var(--z);display:grid;place-items:center;color:var(--s);font-size:12px;overflow:hidden;flex:none">fotoğraf yok</div>
    <div><h3 style="margin:0">${e(u.adSoyad)}</h3><div class="not">${e(u.uyeNo ? "Üye no " + u.uyeNo : "")} ${e(u.unvan || "")}</div><div class="not">${e((u.kurullar || []).map(k => KURUL[k] || k).join(", "))}</div></div></div>
    <dl class="ayr"><dt>T.C. kimlik no</dt><dd>${e(u.tcKimlikNo || "—")}</dd><dt>Telefon</dt><dd>${e(u.telefon || "—")}</dd><dt>E-posta</dt><dd>${e(u.eposta || "—")}</dd>
    <dt>Doğum</dt><dd>${e(u.dogumYeri || "")} ${gun(u.dogumTarihi)}</dd><dt>Meslek</dt><dd>${e(u.meslek || "—")}</dd><dt>İkamet</dt><dd>${e(u.ikametAdresi || "—")}</dd>
    <dt>YK karar</dt><dd>${u.kararNo ? `${e(u.kararNo)} · ${gun(u.kararTarihi)}` : "—"}</dd>${u.ayrilmaTarihi ? `<dt>Ayrılma</dt><dd>${gun(u.ayrilmaTarihi)} · ${e(u.ayrilmaNedeni || "")}</dd>` : ""}</dl>
    <div class="alt" style="flex-wrap:wrap"><button class="btn ikincil" data-y>🖨️ Üye giriş bildirgesi</button><button class="btn ikincil" data-f>Vesikalık yükle</button>${u.fotoVar ? `<button class="btn ikincil" data-fs>Fotoğrafı kaldır</button>` : ""}<button class="btn ikincil" data-d>Düzenle</button><button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  let foto = null;
  if (u.fotoVar) blobUrl(`/api/uyeler/${id}/foto`).then(x => { foto = x; $("#uf", p).innerHTML = `<img src="${x}" style="width:100%;height:100%;object-fit:cover">`; }).catch(() => { });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-d]", p).onclick = () => { p.kapat(); uyeFormu(u, sonra); };
  $("[data-y]", p).onclick = () => uyeFormuYazdir(u, foto);
  $("[data-f]", p).onclick = async () => {
    const d = await dosyaSec("image/jpeg,image/png,image/webp"); if (!d) return;
    try { const j = await vesikalikJpeg(d); await dosyaYukle(`/api/uyeler/${id}/foto`, new File([j], "uye.jpg", { type: "image/jpeg" })); blobUrlOnbellek.delete(`/api/uyeler/${id}/foto`); balon("Fotoğraf yüklendi."); p.kapat(); uyeDetay(id, sonra); } catch (x) { balon(x.message, "kotu"); }
  };
  $("[data-fs]", p)?.addEventListener("click", async () => { try { await apiDel(`/api/uyeler/${id}/foto`); blobUrlOnbellek.delete(`/api/uyeler/${id}/foto`); p.kapat(); uyeDetay(id, sonra); } catch (x) { balon(x.message, "kotu"); } });
}
function vesikalikJpeg(dosya) {
  return new Promise((coz, red) => {
    const img = new Image();
    img.onload = () => {
      const oran = 35 / 45, w = 420, h = 540; let sw = img.width, sh = img.width / oran;
      if (sh > img.height) { sh = img.height; sw = sh * oran; }
      const c = document.createElement("canvas"); c.width = w; c.height = h;
      c.getContext("2d").drawImage(img, (img.width - sw) / 2, (img.height - sh) / 2, sw, sh, 0, 0, w, h);
      c.toBlob(b => b ? coz(b) : red(new Error("Fotoğraf işlenemedi.")), "image/jpeg", 0.9);
    };
    img.onerror = () => red(new Error("Fotoğraf okunamadı."));
    img.src = URL.createObjectURL(dosya);
  });
}
async function uyeFormuYazdir(u, fotoUrl) {
  let foto = "";
  if (fotoUrl) try { const b = await (await fetch(fotoUrl)).blob(); foto = await new Promise(c => { const r = new FileReader(); r.onload = () => c(r.result); r.readAsDataURL(b); }); } catch { }
  const s = (et, d) => `<tr><th style="width:34%">${e(et)}</th><td>${e(d ?? "") || "&nbsp;"}</td></tr>`;
  yazdir("Üye giriş bildirgesi", `
    <div style="display:flex;gap:16px;align-items:flex-start"><div style="flex:1"><h1>ÜYE GİRİŞ BİLDİRGESİ</h1><p style="font-size:10pt">Türk Kızılay Derneği tüzüğünü okudum, kabul ediyorum. Derneğe üye olarak kaydımın yapılmasını arz ederim.</p></div>
    <div style="width:3.5cm;height:4.5cm;border:1px solid #CFC8C5;display:grid;place-items:center;font-size:9pt;color:#6E6466;overflow:hidden">${foto ? `<img src="${foto}" style="width:100%;height:100%;object-fit:cover">` : "Fotoğraf"}</div></div>
    <h2>Kimlik bilgileri</h2><table>${s("Adı soyadı", u.adSoyad)}${s("T.C. kimlik no", u.tcKimlikNo)}${s("Baba adı / Ana adı", [u.babaAdi, u.anaAdi].filter(Boolean).join(" / "))}${s("Doğum yeri ve tarihi", [u.dogumYeri, gun(u.dogumTarihi)].filter(Boolean).join(" · "))}${s("Cinsiyeti / Medeni hali", [u.cinsiyet, u.medeniHal].filter(Boolean).join(" / "))}${s("Kan grubu", u.kanGrubu)}</table>
    <h2>Nüfusa kayıtlı olduğu yer</h2><table>${s("İl / İlçe", [u.nufusIl, u.nufusIlce].filter(Boolean).join(" / "))}${s("Mahalle / Köy", u.nufusMahalleKoy)}${s("Cilt no · Aile sıra no · Sıra no", [u.ciltNo, u.aileSiraNo, u.siraNo].filter(Boolean).join(" · "))}</table>
    <h2>Meslek ve iletişim</h2><table>${s("Mesleği / Öğrenim durumu", [u.meslek, u.ogrenimDurumu].filter(Boolean).join(" / "))}${s("İş yeri", u.isYeri)}${s("İkamet adresi", u.ikametAdresi)}${s("İş adresi", u.isAdresi)}${s("Telefon / E-posta", [u.telefon, u.eposta].filter(Boolean).join(" / "))}</table>
    <h2>Tavsiye eden üyeler</h2><table>${s("1.", u.tavsiyeEden1)}${s("2.", u.tavsiyeEden2)}</table>
    <p style="font-size:9.5pt;margin-top:12px">☐ 5253 sayılı Dernekler Kanunu ve dernek tüzüğüne göre üyeliğe engel bir hâlim bulunmadığını beyan ederim. ☐ Kişisel verilerimin 6698 sayılı KVKK kapsamında işlenmesine ilişkin aydınlatma metnini okudum.</p>
    <div class="imzalar"><div>Başvuru tarihi: ${gun(u.basvuruTarihi) || "..../..../........"}<br><br>İmza</div><div>Yönetim Kurulu kararı<br>Tarih: ${gun(u.kararTarihi) || "..../..../........"} · No: ${e(u.kararNo || "......")}</div></div>`);
}
