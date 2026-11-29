"use strict";
/* Vitrinin kurumsal yüzü: hakkımızda + tarihçe, yönetim kadrosu, gelen mesajlar. Ay Yazılım */

const KURUL_ADI = { Baskan: "Şube Başkanı", YonetimKurulu: "Yönetim Kurulu", DenetimKurulu: "Denetim Kurulu", DivanKurulu: "Divan Kurulu", Diger: "Diğer" };
const KONU_ADI = { Oneri: "Öneri", Tesekkur: "Teşekkür", Sikayet: "Şikâyet", IsBirligi: "İş birliği", Diger: "Diğer" };
const KONU_RENK = { Oneri: "mavi", Tesekkur: "yesil", Sikayet: "kirmizi", IsBirligi: "sari", Diger: "gri" };

Modul.ekle({
  id: "kurumsal", ad: "Hakkımızda ve kadro", ikon: "🏛️", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan) {
    alan.innerHTML = sayfaBasligi("Hakkımızda ve kadro", `Ana sayfadaki tanıtım, tarihçe ve yönetim kadrosu · <a href="/#hakkimizda" target="_blank">ana sayfada gör</a>`) + `<div id="kAlan"></div>`;
    icSekmeler($("#kAlan"), [["hakkimizda", "Hakkımızda"], ["tarihce", "Tarihçe"], ["kadro", "Yönetim kadrosu"]], "hakkimizda",
      (k, a) => ({ hakkimizda: hakkimizdaSekme, tarihce: tarihceSekme, kadro: kadroSekme })[k](a));
  },
});

async function hakkimizdaSekme(alan) {
  const { hakkimizda: h } = await apiGet("/api/kurumsal");
  alan.innerHTML = `<div class="kart" style="max-width:820px"><form id="hf">${formHtml([
    { ad: "baslik", etiket: "Başlık", zorunlu: true, genis: true }, { ad: "kurulusYili", etiket: "Kuruluş yılı", tur: "sayi", zorunlu: true },
    { ad: "metin", etiket: "Hikâyemiz (paragraflar arasında boş satır bırakın)", tur: "alan", satir: 10, zorunlu: true, genis: true },
  ], h)}<div style="display:flex;justify-content:flex-end"><button class="btn">Kaydet</button></div></form></div>`;
  $("#hf").onsubmit = async ev => {
    ev.preventDefault();
    const { v, h: hata } = formOku(alan, [{ ad: "baslik", etiket: "Başlık", zorunlu: true }, { ad: "kurulusYili", etiket: "Kuruluş yılı", tur: "sayi", zorunlu: true }, { ad: "metin", etiket: "Metin", zorunlu: true }]);
    if (hata.length) return balon(hata.join(" "), "kotu");
    try { await apiPut("/api/kurumsal/hakkimizda", { ...v, kurulusYili: Math.round(v.kurulusYili) }); balon("Kaydedildi, ana sayfada güncellendi."); } catch (x) { balon(x.message, "kotu"); }
  };
}

async function tarihceSekme(alan) {
  const ciz = async () => {
    const { tarihce } = await apiGet("/api/kurumsal");
    alan.innerHTML = `<div class="araclar"><div class="not">Şubenin dönüm noktaları: kuruluş, ilk kampanya, büyük afet çalışmaları… Ana sayfada zaman çizelgesi olarak görünür.</div><span class="bosluk"></span><button class="btn" id="tYeni">＋ Olay ekle</button></div><div id="tl"></div>`;
    tablo($("#tl"), {
      satirlar: tarihce, tikla: t => form(t), bos: "Henüz tarihçe maddesi yok. Örneğin: 2018 · Şubemiz kuruldu.", sayac: false,
      sutunlar: [{ b: "Yıl", d: t => `<b>${t.yil}</b>` }, { b: "Olay", d: t => `<b>${e(t.baslik)}</b><span class="alt-satir">${e(t.metin || "")}</span>` }],
    });
    $("#tYeni").onclick = () => form(null);
  };
  const form = t => {
    formPenceresi({
      baslik: t ? "Tarihçe maddesi" : "Yeni tarihçe maddesi", genislik: "", deger: t || { yil: new Date().getFullYear(), sira: 0 },
      ekDugmeler: t ? `<button type="button" class="btn ikincil" data-sil>Sil</button>` : "",
      alanlar: [{ ad: "yil", etiket: "Yıl", tur: "sayi", zorunlu: true }, { ad: "sira", etiket: "Aynı yıl içinde sıra", tur: "sayi" },
        { ad: "baslik", etiket: "Başlık", zorunlu: true, genis: true, yerTutucu: "Şubemiz kuruldu" }, { ad: "metin", etiket: "Kısa açıklama", tur: "alan", genis: true }],
      kaydet: async v => { v.yil = Math.round(v.yil); v.sira = Math.round(v.sira || 0); t ? await apiPut("/api/kurumsal/tarihce/" + t.id, v) : await apiPost("/api/kurumsal/tarihce", v); balon("Kaydedildi."); ciz(); },
    });
    const p = pencereYigini[pencereYigini.length - 1];
    $("[data-sil]", p)?.addEventListener("click", async () => { if (!await onayla("Bu madde silinecek.")) return; try { await apiDel("/api/kurumsal/tarihce/" + t.id); p.kapat(); balon("Silindi."); ciz(); } catch (x) { balon(x.message, "kotu"); } });
  };
  await ciz();
}

async function kadroSekme(alan) {
  const ciz = async () => {
    const l = await apiGet("/api/kurumsal/kadro");
    alan.innerHTML = `<div class="mesaj u" style="font-size:13.5px">📌 Ad ve fotoğrafı ana sayfada yayınlanacak herkesin iznini alın. Fotoğrafı olmayan için Kızılay logolu kart görünür.</div>
      <div class="araclar"><span class="bosluk"></span><button class="btn" id="kYeni">＋ Kişi ekle</button></div><div class="kadro-izgara" id="kl"></div>`;
    $("#kl").innerHTML = l.length ? l.map(k => `<div class="kadro-kart ${k.aktif ? "" : "soluk"}" data-id="${k.id}"><div class="kf" data-f="${k.fotoVar ? k.id : ""}">${k.fotoVar ? "" : e(basHarf(k.adSoyad))}</div>
      <b>${e(k.adSoyad)}</b><small>${e(k.gorev)}</small>${rozet(KURUL_ADI[k.kurul] || k.kurul, k.kurul === "Baskan" ? "kirmizi" : "gri")}${k.aktif ? "" : " " + rozet("gizli")}</div>`).join("")
      : `<div class="kart bos" style="grid-column:1/-1">Kadro boş. <button class="btn kucuk" id="bEkle" style="margin-left:8px">Başkanı ekle</button></div>`;
    $$("[data-f]", alan).forEach(async d => { if (!d.dataset.f) return; try { d.innerHTML = `<img src="${await blobUrl(`/api/kurumsal/kadro/${d.dataset.f}/foto`)}" alt="">`; } catch { } });
    $$(".kadro-kart", alan).forEach(c => c.onclick = () => kisi(l.find(k => k.id === c.dataset.id)));
    $("#kYeni").onclick = () => kisi(null);
    $("#bEkle")?.addEventListener("click", () => kisi(null, { adSoyad: "Yıldıray ÖZBEK", gorev: "Şube Başkanı", kurul: "Baskan", sira: 0, aktif: true }));
  };
  const kisi = (k, varsayilan) => {
    formPenceresi({
      baslik: k ? k.adSoyad : "Kadroya kişi ekle", deger: k || varsayilan || { kurul: "YonetimKurulu", sira: 10, aktif: true },
      ekDugmeler: k ? `<button type="button" class="btn ikincil" data-foto>📷 Fotoğraf</button>${k.fotoVar ? `<button type="button" class="btn ikincil" data-fs>Fotoğrafı kaldır</button>` : ""}<button type="button" class="btn ikincil" data-sil>Sil</button>` : "",
      alanlar: [
        { ad: "adSoyad", etiket: "Ad soyad", zorunlu: true }, { ad: "gorev", etiket: "Görevi", zorunlu: true, yerTutucu: "Başkan yardımcısı, Sekreter, Sayman, Üye…" },
        { ad: "kurul", etiket: "Kurul", tur: "secim", secenekler: Object.entries(KURUL_ADI) }, { ad: "sira", etiket: "Sıra (küçük önce)", tur: "sayi" },
        { ad: "mesaj", etiket: "Mesajı (başkan için ana sayfada görünür)", tur: "alan", satir: 4, genis: true },
        { ad: "aktif", etiket: "Ana sayfada göster", tur: "onay", genis: true },
      ],
      kaydet: async v => { v.sira = Math.round(v.sira || 0); const s = k ? await apiPut("/api/kurumsal/kadro/" + k.id, v) : await apiPost("/api/kurumsal/kadro", v); balon(k ? "Kaydedildi." : "Eklendi. Şimdi fotoğraf ekleyebilirsiniz."); await ciz(); if (!k) kisi(s); },
    });
    const p = pencereYigini[pencereYigini.length - 1];
    $("[data-foto]", p)?.addEventListener("click", async () => {
      const d = await dosyaSec("image/jpeg,image/png,image/webp"); if (!d) return;
      try { const j = await vesikalikJpeg(d); await dosyaYukle(`/api/kurumsal/kadro/${k.id}/foto`, new File([j], "kadro.jpg", { type: "image/jpeg" })); blobUrlOnbellek.delete(`/api/kurumsal/kadro/${k.id}/foto`); balon("Fotoğraf yüklendi."); p.kapat(); ciz(); } catch (x) { balon(x.message, "kotu"); }
    });
    $("[data-fs]", p)?.addEventListener("click", async () => { try { await apiDel(`/api/kurumsal/kadro/${k.id}/foto`); blobUrlOnbellek.delete(`/api/kurumsal/kadro/${k.id}/foto`); p.kapat(); ciz(); } catch (x) { balon(x.message, "kotu"); } });
    $("[data-sil]", p)?.addEventListener("click", async () => { if (!await onayla(`${k.adSoyad} kadrodan çıkarılacak.`, { evet: "Çıkar" })) return; try { await apiDel("/api/kurumsal/kadro/" + k.id); p.kapat(); balon("Çıkarıldı."); ciz(); } catch (x) { balon(x.message, "kotu"); } });
  };
  await ciz();
}

// ===================== Gelen mesajlar =====================
Modul.ekle({
  id: "mesajlar", ad: "Gelen mesajlar", ikon: "💌", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan, [id]) {
    let durum = "", liste = [];
    alan.innerHTML = sayfaBasligi("Gelen mesajlar", "Web sitesindeki “Önerileriniz bizim için çok önemli” kutusundan gelenler") + `
      <div class="araclar"><select id="mD"><option value="">Arşiv dışındakiler</option><option value="Yeni">Yeni</option><option value="Okundu">Okundu</option><option value="Cevaplandi">Cevaplandı</option><option value="Arsiv">Arşiv</option></select><span class="bosluk"></span><button class="btn ikincil kucuk" id="mYaz">🖨️ Yazdır</button></div><div id="mL"></div>`;
    const sut = [
      { b: "Tarih", d: m => kisaTarih(m.tarih), yazdir: m => tarih(m.tarih) },
      { b: "Konu", d: m => rozet(KONU_ADI[m.konu] || m.konu, KONU_RENK[m.konu]), yazdir: m => KONU_ADI[m.konu] || m.konu },
      { b: "Gönderen", d: m => m.isimsiz ? "<i>İsimsiz</i>" : `${e(m.adSoyad || "—")}<span class="alt-satir">${e([m.eposta, m.telefon].filter(Boolean).join(" · "))}</span>`, yazdir: m => m.isimsiz ? "İsimsiz" : [m.adSoyad, m.eposta, m.telefon].filter(Boolean).join(" · ") },
      { b: "Mesaj", d: m => `${m.durum === "Yeni" ? "<b>" : ""}${e(m.metin.length > 140 ? m.metin.slice(0, 140) + "…" : m.metin)}${m.durum === "Yeni" ? "</b>" : ""}`, yazdir: m => m.metin },
      { b: "Durum", d: m => rozet({ Yeni: "Yeni", Okundu: "Okundu", Cevaplandi: "Cevaplandı", Arsiv: "Arşiv" }[m.durum], { Yeni: "kirmizi", Okundu: "gri", Cevaplandi: "yesil", Arsiv: "gri" }[m.durum]), yazdir: m => m.durum },
    ];
    const yukle = async () => { liste = await apiGet("/api/mesajlar" + (durum ? "?durum=" + durum : "")); tablo($("#mL"), { sutunlar: sut, satirlar: liste, tikla: m => mesajAc(m.id, yukle), bos: "Mesaj yok." }); rozetleriGuncelle(); };
    $("#mD").onchange = ev => { durum = ev.target.value; yukle(); };
    $("#mYaz").onclick = () => tabloYazdir("Gelen mesajlar", sut, liste);
    await yukle();
    if (id) mesajAc(id, yukle);
  },
});
async function mesajAc(id, sonra) {
  const m = await apiGet("/api/mesajlar/" + id);
  sonra?.();
  const p = pencere(`<h3>${rozet(KONU_ADI[m.konu] || m.konu, KONU_RENK[m.konu])} ${m.isimsiz ? "İsimsiz mesaj" : e(m.adSoyad || "Ziyaretçi")}</h3>
    <dl class="ayr"><dt>Tarih</dt><dd>${tarih(m.tarih)}</dd>${m.eposta ? `<dt>E-posta</dt><dd><a href="mailto:${e(m.eposta)}">${e(m.eposta)}</a></dd>` : ""}${m.telefon ? `<dt>Telefon</dt><dd><a href="tel:${e(m.telefon)}">${e(m.telefon)}</a></dd>` : ""}</dl>
    <div class="kart" style="white-space:pre-line;background:var(--z);border:0">${e(m.metin)}</div>
    ${m.cevap ? `<h3 style="font-size:15px;margin-top:14px">Verilen cevap · ${tarih(m.cevapTarihi)}</h3><div class="kart" style="white-space:pre-line">${e(m.cevap)}</div>` : ""}
    ${m.eposta && !m.cevap ? `<label style="margin-top:14px"><span>E-postayla cevap yaz</span><textarea id="cv" rows="5" placeholder="Değerli görüşünüz için teşekkür ederiz…"></textarea></label>` : !m.eposta ? `<p class="not" style="margin-top:10px">Gönderen e-posta bırakmadığı için e-postayla cevap verilemez.</p>` : ""}
    <div class="alt" style="flex-wrap:wrap;margin-top:12px">${m.durum !== "Arsiv" ? `<button class="btn ikincil" data-ar>Arşivle</button>` : `<button class="btn ikincil" data-ge>Arşivden çıkar</button>`}
      ${m.eposta && !m.cevap ? `<button class="btn" data-cv>📧 Cevabı gönder</button>` : ""}<button class="btn ikincil" data-k>Kapat</button></div>`, { genislik: "genis" });
  $("[data-k]", p).onclick = p.kapat;
  const durum = async d => { try { await apiPost(`/api/mesajlar/${id}/durum`, { durum: d }); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); } };
  $("[data-ar]", p)?.addEventListener("click", () => durum("Arsiv"));
  $("[data-ge]", p)?.addEventListener("click", () => durum("Okundu"));
  $("[data-cv]", p)?.addEventListener("click", async ev => {
    const t = $("#cv", p).value.trim(); if (t.length < 3) return balon("Cevabınızı yazın.", "kotu");
    ev.target.disabled = true;
    try { await apiPost(`/api/mesajlar/${id}/cevap`, { metin: t }); balon("Cevap e-postayla gönderildi."); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); ev.target.disabled = false; }
  });
}
