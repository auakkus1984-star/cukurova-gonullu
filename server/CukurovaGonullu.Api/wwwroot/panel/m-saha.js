"use strict";
/* Saha modülleri: pano, gönüllü başvuruları, görevler, depo, ihtiyaç sahipleri, çağrılar, bağışçılar, kullanıcılar, kayan yazı */

// ===================== Pano =====================
Modul.ekle({
  id: "pano", ad: "Pano", ikon: "🏠", grup: "Genel",
  async ac(alan) {
    const ciz = async ilk => {
      let v;
      try { v = await apiGet("/api/pano"); } catch (x) { if (ilk) throw x; return; }
      if (aktifModul !== "pano") return;
      const o = v.ozet;
      alan.innerHTML = sayfaBasligi("Bugün şubede", `Her 20 saniyede kendiliğinden yenilenir · son: ${new Date().toLocaleTimeString("tr-TR")}`) + `
        <div class="tiles">
          ${tile("Aktif gönüllü", o.aktifGonullu, o.ayBasindanBeriGonullu ? `bu ay +${o.ayBasindanBeriGonullu} yeni` : "saha personeli")}
          ${tile("Bugünkü görev", o.bugunGorev, `${o.bugunTamamlanan} tamamlandı`)}
          ${tile("Bu ay teslimat", o.buAyTeslimat, "imzalı, fotoğraflı")}
          ${tile("Bekleyen başvuru", o.bekleyenBasvuru, "incelenmeyi bekliyor", o.bekleyenBasvuru > 0)}
          ${tile("Kritik stok", o.kritikStok, "ürün kritik seviyede", o.kritikStok > 0)}
        </div>
        <div class="izgara">
          <div class="kart"><h3>Canlı görevler</h3><div class="liste">${v.canliGorevler.length ? v.canliGorevler.map(g => `
            <div class="s tik" data-g="${g.id}" style="cursor:pointer"><div class="b"><b>${e(g.gorevNo)} · ${e(g.personel)}</b><small>${e([g.mahalle, g.ilce].filter(Boolean).join(", "))} — ${e(g.ozet)}</small></div>
            ${rozet(etiket("gorev", g.durum), ETIKET.gorevRenk[g.durum])}</div>`).join("") : `<div class="bos">Şu an açık görev yok.</div>`}</div></div>
          <div style="display:flex;flex-direction:column;gap:14px">
            <div class="kart"><h3>Son teslimatlar</h3><div class="liste">${v.sonTamamlananlar.length ? v.sonTamamlananlar.map(g => `
              <div class="s" data-g="${g.id}" style="cursor:pointer"><div class="b"><b>${e(g.personel)} · ${e(g.mahalle)}</b><small>${e(g.ozet)}</small>
              <small>${g.imzaVar ? "✍️ imza " : ""}${g.fotoSayisi ? `📷 ${g.fotoSayisi} ` : ""}${g.videoSayisi ? `🎥 ${g.videoSayisi} ` : ""}${g.konumVar ? "📍 konum" : ""}</small></div>
              <span class="saat">${kisaTarih(g.tamamlanmaTarihi)}</span></div>`).join("") : `<div class="bos">Henüz teslimat yok.</div>`}</div></div>
            <div class="kart"><h3>Kritik stok</h3><div class="liste">${v.kritikUrunler.length ? v.kritikUrunler.map(u => `
              <div class="s"><div class="b"><b>${e(u.ad)}</b><small>kritik seviye: ${sayi(u.kritikSeviye)} ${e(u.birim)}</small></div>
              ${rozet(`${sayi(u.stokMiktari)} ${u.birim}`, "kirmizi")}</div>`).join("") : `<div class="bos">Tüm stoklar yeterli 👍</div>`}</div></div>
          </div>
        </div>`;
      $$("[data-g]", alan).forEach(d => d.onclick = () => gorevDetay(d.dataset.g));
      if (!ilk) rozetleriGuncelle();
    };
    await ciz(true);
    yenilemeKur(() => ciz(false), 20000);
  },
});

// ===================== Gönüllü başvuruları =====================
Modul.ekle({
  id: "basvurular", ad: "Gönüllü başvuruları", ikon: "🙋", grup: "Saha", gorunur: () => !Yetki.sayman(),
  async ac(alan) {
    let durum = "Bekliyor", ara = "";
    alan.innerHTML = sayfaBasligi("Gönüllü başvuruları", "T.C. kimlik numaraları listede maskelidir; ayrıntıya girince tam görünür ve kayıt altına alınır.") + `
      <div class="kart" id="oto" style="margin-bottom:14px;display:flex;gap:12px;align-items:center;flex-wrap:wrap"></div>
      <div class="araclar"><select id="bDurum"><option value="Bekliyor">Bekleyenler</option><option value="Onaylandi">Onaylananlar</option><option value="otomatik">Otomatik onaylananlar</option><option value="Reddedildi">Reddedilenler</option><option value="">Tümü</option></select>
      <input type="search" id="bAra" placeholder="Ad, telefon, yetenek ara…"><span class="bosluk"></span><button class="btn ikincil kucuk" id="bYaz">🖨️ Yazdır</button></div><div id="bListe"></div>`;
    let liste = [];
    const sut = [
      { b: "Ad soyad", d: b => `<b>${e(b.adSoyad)}</b><span class="alt-satir">${e(b.tcKimlikNo)} · ${b.basvuruTipi === "DisPersonel" ? "Dış personel" : "Gönüllü"}</span>`, yazdir: b => b.adSoyad },
      { b: "İletişim", d: b => `${e(b.telefon)}<span class="alt-satir">${e([b.mahalle, b.ilce].filter(Boolean).join(", "))}</span>`, yazdir: b => `${b.telefon} ${b.ilce || ""}` },
      { b: "Yetenekler", d: b => `<div class="cipler">${(b.yetenekler || []).map(y => `<span class="cip">${e(y)}</span>`).join("") || "—"}</div>`, yazdir: b => (b.yetenekler || []).join(", ") },
      { b: "Müsaitlik", d: b => e(b.musaitlik || "—"), yazdir: b => b.musaitlik || "" },
      { b: "Başvuru", d: b => `<span class="saat">${kisaTarih(b.basvuruTarihi)}</span>`, yazdir: b => tarih(b.basvuruTarihi) },
      { b: "Durum", d: b => rozet(etiket("basvuru", b.durum), { Bekliyor: "sari", Onaylandi: "yesil", Reddedildi: "kirmizi" }[b.durum]) + (b.otomatik ? " " + rozet("⚡ otomatik", "mavi") : ""), yazdir: b => etiket("basvuru", b.durum) + (b.otomatik ? " (otomatik)" : "") },
    ];
    const otoCiz = async () => {
      let acik;
      try { acik = (await apiGet("/api/ayarlar/otomatik-onay")).acik; } catch { $("#oto").remove(); return; }
      $("#oto").innerHTML = `<div style="flex:1;min-width:240px"><b>⚡ Otomatik onay ${acik ? "açık" : "kapalı"}</b><div class="not">${acik
        ? "E-postasını doğrulayan gönüllü (saha) başvuruları anında onaylanır; size bildirim ve e-posta gelir. Dış personel ve ofis rolleri her zaman elle onaylanır."
        : "Tüm başvurular sizin onayınızı bekler."}</div></div>${Yetki.yonetici() ? `<button class="btn ${acik ? "ikincil" : ""} kucuk" id="otoD">${acik ? "Kapat" : "Aç"}</button>` : ""}`;
      $("#otoD")?.addEventListener("click", async () => {
        try { await apiPut("/api/ayarlar/otomatik-onay", { acik: !acik }); balon(`Otomatik onay ${!acik ? "açıldı" : "kapatıldı"}.`); otoCiz(); } catch (x) { balon(x.message, "kotu"); }
      });
    };
    otoCiz();
    const ciz = () => {
      const f = liste.filter(b => icerir([b.adSoyad, b.telefon, b.meslek, b.ilce, b.mahalle, ...(b.yetenekler || [])].join(" "), ara));
      tablo($("#bListe"), { sutunlar: sut, satirlar: f, tikla: b => basvuruDetay(b.id, yukle), bos: durum === "Bekliyor" ? "Bekleyen başvuru yok. 🎉" : "Başvuru yok." });
      return f;
    };
    const yukle = async () => {
      liste = await apiGet("/api/basvurular" + (durum ? "?durum=" + (durum === "otomatik" ? "Onaylandi" : durum) : ""));
      if (durum === "otomatik") liste = liste.filter(b => b.otomatik);
      ciz(); rozetleriGuncelle();
    };
    $("#bDurum").onchange = ev => { durum = ev.target.value; yukle(); };
    $("#bAra").oninput = ev => { ara = ev.target.value; ciz(); };
    $("#bYaz").onclick = () => tabloYazdir("Gönüllü başvuruları", sut, ciz());
    await yukle();
  },
});
async function basvuruDetay(id, sonra) {
  const b = await apiGet("/api/basvurular/" + id);
  const yon = Yetki.gorevYonetim() && b.durum === "Bekliyor";
  const p = pencere(`<h3>${e(b.adSoyad)}</h3>
    <dl class="ayr"><dt>T.C. kimlik no</dt><dd>${e(b.tcKimlikNo)}</dd><dt>Telefon</dt><dd>${e(b.telefon)}</dd><dt>E-posta</dt><dd>${e(b.eposta || "—")}</dd>
    <dt>Doğum tarihi</dt><dd>${gun(b.dogumTarihi) || "—"}</dd><dt>Kan grubu</dt><dd>${e(b.kanGrubu || "—")}</dd><dt>Meslek</dt><dd>${e(b.meslek || "—")}</dd>
    <dt>Adres</dt><dd>${e([b.mahalle, b.ilce].filter(Boolean).join(", ") || "—")}</dd><dt>Başvuru türü</dt><dd>${b.basvuruTipi === "DisPersonel" ? "Dış personel" : "Gönüllü"}</dd>
    <dt>Müsaitlik</dt><dd>${e(b.musaitlik || "—")}</dd><dt>Yetenekler</dt><dd>${e((b.yetenekler || []).join(", ") || "—")}</dd>
    <dt>Başvuru tarihi</dt><dd>${tarih(b.basvuruTarihi)}</dd><dt>Durum</dt><dd>${e(etiket("basvuru", b.durum))}</dd>${b.incelemeNotu ? `<dt>İnceleme notu</dt><dd>${e(b.incelemeNotu)}</dd>` : ""}</dl>
    ${b.durum === "Onaylandi" && !b.inceleyenId && b.kullaniciId ? `<div class="mesaj i">⚡ Bu başvuru e-posta doğrulamasıyla otomatik onaylandı.</div>` : ""}
    <div class="alt">${yon ? `<button class="btn ikincil" data-r>Reddet</button><button class="btn yesil" data-o>Onayla ve hesap aç</button>`
      : `${b.durum === "Onaylandi" && b.kullaniciId && Yetki.gorevYonetim() ? `<button class="btn ikincil" data-hk>🚫 Hesabı kapat</button>` : ""}<button class="btn" data-k>Kapat</button>`}</div>`, { genislik: "genis" });
  $("[data-hk]", p)?.addEventListener("click", async () => {
    const n = await sor("Hesabı kapat", "Neden (isteğe bağlı, kayda geçer)", { zorunlu: false, cokSatir: true, aciklama: `${b.adSoyad} uygulamaya artık giriş yapamayacak; başvuru "reddedildi" olarak işaretlenecek. Geçmiş kayıtları silinmez.` });
    if (n === null) return;
    try {
      const s = await apiPost(`/api/basvurular/${id}/hesabi-kapat`, { not: n || null });
      p.kapat(); balon("Hesap kapatıldı.");
      if (s.acikGorev) bilgiKutusu("Açık görev var", `Bu kişinin ${s.acikGorev} açık görevi var. "Saha görevleri"nden başka personele atayın.`);
      sonra?.();
    } catch (x) { balon(x.message, "kotu"); }
  });
  $("[data-k]", p)?.addEventListener("click", p.kapat);
  $("[data-o]", p)?.addEventListener("click", async () => {
    p.kapat();
    const s = await formPenceresi({
      baslik: "Başvuruyu onayla", genislik: "", dugme: "Onayla ve hesap aç",
      alanlar: [{ ad: "kullaniciAdi", etiket: "Kullanıcı adı (boş bırakılırsa otomatik)", genis: true }, { ad: "not", etiket: "Not (isteğe bağlı)", genis: true }],
      kaydet: v => apiPost(`/api/basvurular/${id}/onayla`, v),
    });
    if (!s) return;
    geciciSifreGoster(b.adSoyad, s.kullaniciAdi, s.geciciSifre, s.kartNo);
    sonra?.();
  });
  $("[data-r]", p)?.addEventListener("click", async () => {
    const not = await sor("Başvuruyu reddet", "Gerekçe", { zorunlu: false, cokSatir: true });
    if (not === null) return;
    try { await apiPost(`/api/basvurular/${id}/reddet`, { not: not || null }); p.kapat(); balon("Başvuru reddedildi."); sonra?.(); }
    catch (x) { balon(x.message, "kotu"); }
  });
}
function geciciSifreGoster(ad, kadi, sifre, kartNo) {
  const s = pencere(`<h3>✅ Hesap hazır</h3>
    <p>Aşağıdaki bilgileri <b>${e(ad)}</b> ile paylaşın. Geçici şifre yalnızca şimdi gösterilir; ilk girişte değiştirmesi istenecek.</p>
    <dl class="ayr"><dt>Kullanıcı adı</dt><dd>${e(kadi)}</dd>${kartNo ? `<dt>Gönüllü kart no</dt><dd>${e(kartNo)}</dd>` : ""}</dl>
    <div class="sifre">${e(sifre)}</div>
    <div class="alt" style="margin-top:14px"><button class="btn ikincil" data-c>Kopyala</button><button class="btn" data-t>Tamam</button></div>`, { kapatilir: false });
  $("[data-c]", s).onclick = () => { navigator.clipboard?.writeText(`Kullanıcı adı: ${kadi}\nGeçici şifre: ${sifre}\nAndroid: ${location.origin}/#uygulama\niPhone: ${location.origin}/uygulama/`); balon("Kopyalandı."); };
  $("[data-t]", s).onclick = s.kapat;
}

// ===================== Saha görevleri =====================
Modul.ekle({
  id: "gorevler", ad: "Saha görevleri", ikon: "📦", grup: "Saha", gorunur: () => !Yetki.sayman(),
  async ac(alan, [id]) {
    let durum = "", tarihF = "", ara = "", liste = [];
    alan.innerHTML = sayfaBasligi("Saha görevleri", "Yardım teslimatları · imza, fotoğraf ve konumla belgeli", Yetki.gorevYonetim() ? `<button class="btn" id="gYeni">＋ Yeni görev</button>` : "") + `
      <div class="araclar"><select id="gDurum"><option value="">Tüm durumlar</option>${Object.entries(ETIKET.gorev).map(([k, a]) => `<option value="${k}">${a}</option>`).join("")}</select>
      <input type="date" id="gTarih" title="Tarih"><input type="search" id="gAra" placeholder="Görev no, kişi, mahalle, ürün…">
      <span class="bosluk"></span><button class="btn ikincil kucuk" id="gYaz">🖨️ Yazdır</button><button class="btn ikincil kucuk" id="gCsv">⬇ Excel (CSV)</button></div><div id="gListe"></div>`;
    const sut = [
      { b: "Görev", d: g => `<b>${e(g.gorevNo)}</b><span class="alt-satir">${kisaTarih(g.olusturmaTarihi)}</span>`, yazdir: g => g.gorevNo },
      { b: "Hane", d: g => `${e(g.hane?.dosyaNo || "")}<span class="alt-satir">${e([g.hane?.mahalle, g.hane?.ilce].filter(Boolean).join(", "))}</span>`, yazdir: g => `${g.hane?.dosyaNo || ""} ${g.hane?.mahalle || ""}` },
      { b: "Personel", d: g => e(g.personel?.adSoyad || "—"), yazdir: g => g.personel?.adSoyad || "" },
      { b: "Kalemler", d: g => e((g.kalemler || []).map(k => `${k.ad} ×${sayi(k.miktar)}`).join(", ")), yazdir: g => (g.kalemler || []).map(k => `${k.ad} x${sayi(k.miktar)}`).join(", ") },
      { b: "Kanıt", d: g => `${g.imzaVar ? "✍️" : ""}${g.fotoSayisi ? ` 📷${g.fotoSayisi}` : ""}${g.videoSayisi ? ` 🎥${g.videoSayisi}` : ""}`, yazdir: g => `${g.imzaVar ? "imza " : ""}${g.fotoSayisi || 0} foto` },
      { b: "Durum", d: g => rozet(etiket("gorev", g.durum), ETIKET.gorevRenk[g.durum]) + (g.tamamlanmaTarihi ? `<span class="alt-satir">${kisaTarih(g.tamamlanmaTarihi)}</span>` : ""), yazdir: g => etiket("gorev", g.durum) },
    ];
    const ciz = () => {
      const f = liste.filter(g => icerir([g.gorevNo, g.personel?.adSoyad, g.hane?.dosyaNo, g.hane?.mahalle, g.hane?.ilce, ...(g.kalemler || []).map(k => k.ad)].join(" "), ara));
      tablo($("#gListe"), { sutunlar: sut, satirlar: f, tikla: g => gorevDetay(g.id, yukle), bos: "Bu filtreye uyan görev yok." });
      return f;
    };
    const yukle = async () => {
      const q = []; if (durum) q.push("durum=" + durum); if (tarihF) q.push("tarih=" + tarihF);
      liste = await apiGet("/api/gorevler" + (q.length ? "?" + q.join("&") : "")); ciz();
    };
    $("#gDurum").onchange = ev => { durum = ev.target.value; yukle(); };
    $("#gTarih").onchange = ev => { tarihF = ev.target.value; yukle(); };
    $("#gAra").oninput = ev => { ara = ev.target.value; ciz(); };
    $("#gYaz").onclick = () => tabloYazdir("Saha görevleri", sut, ciz());
    $("#gCsv").onclick = () => csvIndir("saha-gorevleri", sut, ciz());
    $("#gYeni")?.addEventListener("click", () => gorevOlustur(yukle));
    await yukle();
    if (id) gorevDetay(id, yukle);
  },
});
async function gorevDetay(id, sonra) {
  const g = await apiGet("/api/gorevler/" + id);
  const t = g.teslim || {};
  const acik = ["Atandi", "Ustlenildi", "Basladi"].includes(g.durum);
  const p = pencere(`<h3>${e(g.gorevNo)} ${rozet(etiket("gorev", g.durum), ETIKET.gorevRenk[g.durum])}</h3>
    <div class="iki-sutun">
      <dl class="ayr"><dt>Hane</dt><dd>${e(g.hane?.dosyaNo)} · ${e(g.hane?.basvuranAdSoyad)}</dd><dt>Adres</dt><dd>${e([g.hane?.adres, g.hane?.mahalle, g.hane?.ilce].filter(Boolean).join(", "))}</dd>
      <dt>Telefon</dt><dd>${e(g.hane?.telefon || "—")}</dd><dt>Kişi sayısı</dt><dd>${sayi(g.hane?.kisiSayisi)}</dd>
      <dt>Personel</dt><dd>${e(g.personel?.adSoyad || "—")} ${g.personel?.telefon ? "· " + e(g.personel.telefon) : ""}</dd>${g.not ? `<dt>Not</dt><dd>${e(g.not)}</dd>` : ""}</dl>
      <dl class="ayr"><dt>Oluşturma</dt><dd>${tarih(g.olusturmaTarihi)}</dd><dt>Üstlenme</dt><dd>${tarih(g.ustlenmeTarihi) || "—"}</dd><dt>Yola çıkış</dt><dd>${tarih(g.baslamaTarihi) || "—"}</dd>
      <dt>Teslim</dt><dd>${tarih(g.tamamlanmaTarihi) || "—"}</dd>${g.iptalNedeni ? `<dt>İptal nedeni</dt><dd>${e(g.iptalNedeni)}</dd>` : ""}
      ${t.teslimAlanAdSoyad ? `<dt>Teslim alan</dt><dd>${e(t.teslimAlanAdSoyad)} ${t.teslimKvkkOnay ? "· KVKK onaylı" : ""}</dd>` : ""}
      ${t.teslimEnlem ? `<dt>Konum</dt><dd><a href="https://www.google.com/maps?q=${t.teslimEnlem},${t.teslimBoylam}" target="_blank" rel="noopener">Haritada aç</a> (±${sayi(t.teslimKonumHassasiyetMetre, 0)} m)</dd>` : ""}</dl>
    </div>
    <h3 style="font-size:15px;margin-top:6px">Kalemler</h3>
    <table><thead><tr><th>Ürün</th><th class="sag">Miktar</th><th>Durum</th></tr></thead><tbody>${(g.kalemler || []).map(k => `<tr><td>${e(k.ad)}</td><td class="sag">${sayi(k.miktar)} ${e(k.birim)}</td><td>${k.teslimEdildi ? "✅ teslim" : "—"}</td></tr>`).join("")}</tbody></table>
    ${g.medyalar?.length ? `<h3 style="font-size:15px;margin-top:14px">Kanıtlar</h3><div class="medya-izgara" id="medya">${g.medyalar.map(m => `<a href="#" data-m="${e(m.adres)}" data-t="${e(m.icerikTipi)}"><span>${{ Foto: "📷 Fotoğraf", Video: "🎥 Video", Imza: "✍️ İmza" }[m.tip] || m.tip}</span></a>`).join("")}</div>` : ""}
    <div class="alt" style="margin-top:16px">${g.durum === "Tamamlandi" ? `<button class="btn ikincil" data-tut>🖨️ Teslim tutanağı</button>` : ""}
      ${acik && Yetki.gorevYonetim() ? `<button class="btn ikincil" data-ya>Başka personele ata</button><button class="btn ikincil" data-ip>Görevi iptal et</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "cok-genis" });
  $("[data-k]", p).onclick = p.kapat;
  // Kanıt önizlemeleri (oturumlu indirme)
  $$("#medya a", p).forEach(async a => {
    a.onclick = ev => { ev.preventDefault(); dosyaAc(a.dataset.m); };
    try {
      const u = await blobUrl(a.dataset.m);
      a.insertAdjacentHTML("afterbegin", a.dataset.t.startsWith("video") ? `<video src="${u}" muted></video>` : `<img src="${u}" alt="">`);
    } catch { }
  });
  $("[data-tut]", p)?.addEventListener("click", () => teslimTutanagi(g));
  $("[data-ip]", p)?.addEventListener("click", async () => {
    const n = await sor("Görevi iptal et", "İptal nedeni");
    if (!n) return;
    try { await apiPost(`/api/gorevler/${id}/iptal`, { neden: n }); p.kapat(); balon("Görev iptal edildi."); sonra?.(); } catch (x) { balon(x.message, "kotu"); }
  });
  $("[data-ya]", p)?.addEventListener("click", async () => {
    const kisi = await personelSec();
    if (!kisi) return;
    try { await apiPost(`/api/gorevler/${id}/yeniden-ata`, { personelId: kisi.id }); p.kapat(); balon(`${kisi.adSoyad} kişisine atandı.`); sonra?.(); } catch (x) { balon(x.message, "kotu"); }
  });
}
async function teslimTutanagi(g) {
  const t = g.teslim || {};
  const imza = g.medyalar?.find(m => m.tip === "Imza");
  let imzaSrc = "";
  if (imza) try { const b = await api(imza.adres, { blob: true }); imzaSrc = await new Promise(c => { const r = new FileReader(); r.onload = () => c(r.result); r.readAsDataURL(b); }); } catch { }
  yazdir("Yardım teslim tutanağı", `<h1>Yardım Teslim Tutanağı · ${e(g.gorevNo)}</h1>
    <dl><dt>Hane dosya no</dt><dd>${e(g.hane?.dosyaNo)}</dd><dt>Başvuran</dt><dd>${e(g.hane?.basvuranAdSoyad)}</dd><dt>Adres</dt><dd>${e([g.hane?.adres, g.hane?.mahalle, g.hane?.ilce].filter(Boolean).join(", "))}</dd>
    <dt>Teslim alan</dt><dd>${e(t.teslimAlanAdSoyad || "—")}</dd><dt>Teslim tarihi</dt><dd>${tarih(g.tamamlanmaTarihi)}</dd><dt>Teslim eden</dt><dd>${e(g.personel?.adSoyad || "")}</dd>
    ${t.teslimEnlem ? `<dt>Konum</dt><dd>${t.teslimEnlem.toFixed(5)}, ${t.teslimBoylam.toFixed(5)} (±${Math.round(t.teslimKonumHassasiyetMetre || 0)} m)</dd>` : ""}<dt>KVKK onayı</dt><dd>${t.teslimKvkkOnay ? "Alındı" : "—"}</dd></dl>
    <h2>Teslim edilenler</h2><table><thead><tr><th>Ürün</th><th class="sag">Miktar</th></tr></thead><tbody>${(g.kalemler || []).filter(k => k.teslimEdildi).map(k => `<tr><td>${e(k.ad)}</td><td class="sag">${sayi(k.miktar)} ${e(k.birim)}</td></tr>`).join("")}</tbody></table>
    <div class="imzalar"><div>${imzaSrc ? `<img src="${imzaSrc}" style="height:70px;display:block;margin:-74px auto 4px">` : ""}Teslim alan<br>${e(t.teslimAlanAdSoyad || "")}</div><div>Teslim eden<br>${e(g.personel?.adSoyad || "")}</div></div>`);
}
async function personelSec() {
  const l = await apiGet("/api/kullanicilar/saha");
  return new Promise(coz => {
    const p = pencere(`<h3>Personel seç</h3><input type="search" placeholder="Ad ara…" style="margin-bottom:10px"><div class="sonuc-liste" style="margin:0;max-height:360px"></div>`);
    const ciz = ara => { $(".sonuc-liste", p).innerHTML = l.filter(k => icerir(k.adSoyad, ara)).map(k => `<div data-id="${k.id}"><b>${e(k.adSoyad)}</b> <small style="color:var(--s)">${e(etiket("personel", k.personelTipi))} · açık görev: ${k.acikGorev}</small></div>`).join("") || `<div class="bos">Saha personeli yok.</div>`;
      $$(".sonuc-liste [data-id]", p).forEach(d => d.onclick = () => { p.kapat(); coz(l.find(k => k.id === d.dataset.id)); }); };
    $("input", p).oninput = ev => ciz(ev.target.value); ciz("");
    $(".kapat-x", p).addEventListener("click", () => coz(null));
  });
}
async function gorevOlustur(sonra) {
  const [personel, urunler] = await Promise.all([apiGet("/api/kullanicilar/saha"), apiGet("/api/urunler")]);
  const aktifUrun = urunler.filter(u => u.aktif);
  let hane = null;
  const p = pencere(`<h3>Yeni saha görevi</h3><div class="pm"></div>
    <label><span>İhtiyaç sahibi (hane) *</span><input id="hAra" placeholder="Dosya no, ad, telefon veya mahalle yazın…" autocomplete="off"></label><div class="sonuc-liste gizli" id="hSonuc"></div>
    <div id="hSecili"></div>
    <label><span>Görevli personel *</span><select id="per"><option value="">Seçin…</option>${personel.map(k => `<option value="${k.id}">${e(k.adSoyad)} (açık görev: ${k.acikGorev})</option>`).join("")}</select></label>
    <span style="font-size:13.5px;font-weight:600;display:block;margin-bottom:6px">Teslim edilecekler *</span><div id="kalemler"></div>
    <button class="btn ikincil kucuk" id="kEkle" type="button" style="margin-bottom:14px">＋ Kalem ekle</button>
    <label><span>Not</span><input id="not"></label>
    <div class="alt"><button class="btn ikincil" data-h>Vazgeç</button><button class="btn" data-k>Görevi oluştur</button></div>`, { genislik: "genis" });
  const kalemEkle = () => {
    const d = document.createElement("div"); d.className = "kalem-satir";
    d.innerHTML = `<select><option value="">Ürün seçin…</option>${aktifUrun.map(u => `<option value="${u.id}">${e(u.ad)} (stok: ${sayi(u.stokMiktari)} ${e(u.birim)})</option>`).join("")}</select><input inputmode="decimal" placeholder="Miktar" value="1"><button type="button" title="Sil">✕</button>`;
    $("button", d).onclick = () => d.remove();
    $("#kalemler", p).appendChild(d);
  };
  kalemEkle();
  $("#kEkle", p).onclick = kalemEkle;
  let zaman;
  $("#hAra", p).oninput = ev => {
    clearTimeout(zaman);
    const q = ev.target.value.trim();
    if (q.length < 2) { $("#hSonuc", p).classList.add("gizli"); return; }
    zaman = setTimeout(async () => {
      const l = (await apiGet("/api/haneler?ara=" + encodeURIComponent(q))).filter(h => h.aktif).slice(0, 30);
      const s = $("#hSonuc", p); s.classList.remove("gizli");
      s.innerHTML = l.map(h => `<div data-id="${h.id}"><b>${e(h.dosyaNo)}</b> · ${e(h.basvuranAdSoyad)} <small style="color:var(--s)">${e([h.mahalle, h.ilce].filter(Boolean).join(", "))}</small></div>`).join("") || `<div class="bos">Bulunamadı. Önce "İhtiyaç sahipleri"nden haneyi ekleyin.</div>`;
      $$("[data-id]", s).forEach(d => d.onclick = async () => {
        hane = l.find(h => h.id === d.dataset.id);
        s.classList.add("gizli"); $("#hAra", p).value = `${hane.dosyaNo} · ${hane.basvuranAdSoyad}`;
        $("#hSecili", p).innerHTML = "";
        try {
          const m = await apiGet(`/api/haneler/${hane.id}/mukerrer?gun=30`);
          if (m.length) $("#hSecili", p).innerHTML = `<div class="mesaj u">⚠️ Bu haneye son 30 günde ${m.length} görev var: ${m.map(x => `GT-${x.sira} (${etiket("gorev", x.durum)}, ${(x.kalemler || []).join(", ")})`).map(e).join("; ")}</div>`;
        } catch { }
      });
    }, 300);
  };
  $("[data-h]", p).onclick = p.kapat;
  $("[data-k]", p).onclick = async ev => {
    const h = [];
    if (!hane) h.push("Hane seçin.");
    const per = $("#per", p).value; if (!per) h.push("Personel seçin.");
    const kalemler = $$(".kalem-satir", p).map(d => ({ urunId: $("select", d).value, miktar: sayiCoz($("input", d).value) })).filter(k => k.urunId);
    if (!kalemler.length) h.push("En az bir ürün ekleyin.");
    if (kalemler.some(k => !(k.miktar > 0))) h.push("Miktarlar sıfırdan büyük olmalı.");
    if (h.length) return pmesaj(p, "h", h.join(" "));
    ev.target.disabled = true;
    try {
      const s = await apiPost("/api/gorevler", { haneId: hane.id, atananPersonelId: per, not: $("#not", p).value.trim() || null, kalemler });
      p.kapat(); balon(`${s.gorevNo} oluşturuldu, personele bildirim gitti.`); sonra?.();
    } catch (x) { pmesaj(p, "h", x.message); ev.target.disabled = false; }
  };
}

// ===================== Depo =====================
Modul.ekle({
  id: "depo", ad: "Depo", ikon: "🏬", grup: "Saha", gorunur: () => !Yetki.sayman(),
  async ac(alan) {
    let liste = [], ara = "", kritik = false, pasif = false;
    const yaz = Yetki.depo();
    alan.innerHTML = sayfaBasligi("Depo", "Stok, barkod ve son kullanma takibi", yaz ? `<button class="btn" id="uYeni">＋ Yeni ürün</button>` : "") + `
      <div class="araclar"><input type="search" id="uAra" placeholder="Ürün adı veya barkod…"><label class="kutu"><input type="checkbox" id="uKritik">Yalnızca kritik / SKT yaklaşan</label><label class="kutu"><input type="checkbox" id="uPasif">Pasifleri de göster</label>
      <span class="bosluk"></span><button class="btn ikincil kucuk" id="uYaz">🖨️ Stok listesi</button><button class="btn ikincil kucuk" id="uCsv">⬇ Excel (CSV)</button></div><div id="uListe"></div>`;
    const sktGun = u => u.sonKullanmaTarihi ? Math.ceil((new Date(u.sonKullanmaTarihi + "T00:00:00") - new Date()) / 864e5) : null;
    const sut = [
      { b: "Ürün", d: u => `<b>${e(u.ad)}</b>${u.aktif ? "" : " " + rozet("pasif")}`, yazdir: u => u.ad },
      { b: "Barkod", d: u => e(u.barkod || "—"), yazdir: u => u.barkod || "" },
      { b: "Stok", sag: true, d: u => `<b>${sayi(u.stokMiktari)}</b> ${e(u.birim)}`, yazdir: u => `${sayi(u.stokMiktari)} ${u.birim}` },
      { b: "Kritik seviye", sag: true, d: u => `${sayi(u.kritikSeviye)} ${e(u.birim)}`, yazdir: u => sayi(u.kritikSeviye) },
      { b: "Son kullanma", d: u => { const g = sktGun(u); return u.sonKullanmaTarihi ? `${gun(u.sonKullanmaTarihi)} ${g < 0 ? rozet("geçti", "kirmizi") : g <= 30 ? rozet(g + " gün", "sari") : ""}` : "—"; }, yazdir: u => gun(u.sonKullanmaTarihi) },
      { b: "Durum", d: u => u.kritikSeviye > 0 && u.stokMiktari <= u.kritikSeviye ? rozet("Kritik", "kirmizi") : rozet("Yeterli", "yesil"), yazdir: u => u.kritikSeviye > 0 && u.stokMiktari <= u.kritikSeviye ? "Kritik" : "" },
      ...(yaz ? [{ b: "", d: u => `<button class="btn ikincil kucuk" data-h="${u.id}">Giriş / çıkış</button>` }] : []),
    ];
    const ciz = () => {
      const f = liste.filter(u => (pasif || u.aktif) && icerir(u.ad + " " + (u.barkod || ""), ara)
        && (!kritik || (u.kritikSeviye > 0 && u.stokMiktari <= u.kritikSeviye) || (sktGun(u) !== null && sktGun(u) <= 30)));
      tablo($("#uListe"), { sutunlar: sut, satirlar: f, tikla: u => urunDetay(u, yukle), satirSinifi: u => u.aktif ? "" : "soluk" });
      $$("[data-h]", alan).forEach(b => b.onclick = () => stokHareket(liste.find(u => u.id === b.dataset.h), yukle));
      return f;
    };
    const yukle = async () => { liste = await apiGet("/api/urunler"); ciz(); };
    $("#uAra").oninput = ev => { ara = ev.target.value; ciz(); };
    $("#uKritik").onchange = ev => { kritik = ev.target.checked; ciz(); };
    $("#uPasif").onchange = ev => { pasif = ev.target.checked; ciz(); };
    $("#uYaz").onclick = () => tabloYazdir("Depo stok listesi", sut.filter(s => s.b), ciz());
    $("#uCsv").onclick = () => csvIndir("depo-stok", sut.filter(s => s.b), ciz());
    $("#uYeni")?.addEventListener("click", () => urunFormu(null, yukle));
    await yukle();
  },
});
function urunFormu(u, sonra) {
  return formPenceresi({
    baslik: u ? "Ürünü düzenle" : "Yeni ürün", deger: u || { birim: "adet", kritikSeviye: 0, aktif: true },
    alanlar: [
      { ad: "ad", etiket: "Ürün adı", zorunlu: true, genis: true },
      { ad: "birim", etiket: "Birim", tur: "secim", secenekler: ["adet", "paket", "koli", "kg", "litre", "çift", "takım"], zorunlu: true },
      { ad: "barkod", etiket: "Barkod" },
      { ad: "kritikSeviye", etiket: "Kritik seviye", tur: "sayi", ipucu: "Stok bu miktara düşünce uyarı verilir (0 = uyarı yok)" },
      { ad: "sonKullanmaTarihi", etiket: "Son kullanma tarihi", tur: "tarih" },
      { ad: "aktif", etiket: "Aktif (listelerde görünsün)", tur: "onay", genis: true },
    ],
    kaydet: async v => { v.kritikSeviye ??= 0; u ? await apiPut("/api/urunler/" + u.id, v) : await apiPost("/api/urunler", v); balon("Kaydedildi."); sonra?.(); },
  });
}
async function stokHareket(u, sonra) {
  const bagiscilar = await apiGet("/api/bagiscilar").catch(() => []);
  return formPenceresi({
    baslik: `${u.ad} · stok hareketi`, genislik: "", deger: { tip: "Giris" },
    ustHtml: `<p style="margin-top:-6px;color:var(--s)">Şu anki stok: <b>${sayi(u.stokMiktari)} ${e(u.birim)}</b></p>`,
    alanlar: [
      { ad: "tip", etiket: "Hareket", tur: "secim", secenekler: [["Giris", "Giriş (bağış / alım)"], ["Cikis", "Çıkış (fire, devir…)"], ["Sayim", "Sayım (stoku bu miktara eşitle)"]], genis: true },
      { ad: "miktar", etiket: "Miktar", tur: "sayi", zorunlu: true, genis: true },
      { ad: "bagisciId", etiket: "Bağışçı (ayni bağışsa)", tur: "secim", bosSecenek: "—", secenekler: bagiscilar.filter(b => b.aktif).map(b => [b.id, b.ad]), genis: true },
      { ad: "aciklama", etiket: "Açıklama", genis: true },
    ],
    kaydet: async v => {
      if (!(v.miktar >= 0) || (v.tip !== "Sayim" && !(v.miktar > 0))) throw new Error("Miktar geçersiz.");
      if (v.tip !== "Giris") v.bagisciId = null;
      await apiPost(`/api/urunler/${u.id}/hareket`, v); balon("Stok güncellendi."); sonra?.();
    },
  });
}
async function urunDetay(u, sonra) {
  const h = await apiGet(`/api/urunler/${u.id}/hareketler`);
  const p = pencere(`<h3>${e(u.ad)}</h3>
    <div class="ozet-satir"><span>Stok: <b>${sayi(u.stokMiktari)} ${e(u.birim)}</b></span><span>Kritik: <b>${sayi(u.kritikSeviye)}</b></span><span>Barkod: <b>${e(u.barkod || "—")}</b></span><span>SKT: <b>${gun(u.sonKullanmaTarihi) || "—"}</b></span></div>
    <div id="hl"></div>
    <div class="alt" style="margin-top:12px">${Yetki.depo() ? `<button class="btn ikincil" data-d>Düzenle</button><button class="btn ikincil" data-s>Giriş / çıkış</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  tablo($("#hl", p), {
    satirlar: h, bos: "Henüz hareket yok.", sutunlar: [
      { b: "Tarih", d: x => tarih(x.tarih) }, { b: "Hareket", d: x => rozet(etiket("stok", x.tip), { Giris: "yesil", Cikis: "kirmizi", Sayim: "mavi" }[x.tip]) },
      { b: "Miktar", sag: true, d: x => sayi(x.miktar) }, { b: "Açıklama", d: x => e([x.aciklama, x.bagisci ? "Bağışçı: " + x.bagisci : ""].filter(Boolean).join(" · ")) }],
  });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-d]", p)?.addEventListener("click", () => { p.kapat(); urunFormu(u, sonra); });
  $("[data-s]", p)?.addEventListener("click", () => { p.kapat(); stokHareket(u, sonra); });
}

// ===================== İhtiyaç sahipleri (haneler) =====================
Modul.ekle({
  id: "haneler", ad: "İhtiyaç sahipleri", ikon: "🏡", grup: "Saha", gorunur: Yetki.gorevYonetim,
  async ac(alan) {
    let liste = [], ara = "", pasif = false;
    alan.innerHTML = sayfaBasligi("İhtiyaç sahipleri", "Yardım yapılan haneler · haneye tıklayınca dosyası açılır: başvuru, açık rıza, ihtiyaç tespit ve ayni teslim belgeleri", `<button class="btn" id="hYeni">＋ Yeni hane</button>`) + `
      <div class="araclar"><input type="search" id="hAra" placeholder="Dosya no, ad, telefon, mahalle…"><label class="kutu"><input type="checkbox" id="hPasif">Pasifleri de göster</label><span class="bosluk"></span><button class="btn ikincil kucuk" id="hYaz">🖨️ Yazdır</button></div><div id="hListe"></div>`;
    const sut = [
      { b: "Dosya no", d: h => `<b>${e(h.dosyaNo)}</b>`, yazdir: h => h.dosyaNo },
      { b: "Başvuran", d: h => `${e(h.basvuranAdSoyad)}${h.aktif ? "" : " " + rozet("pasif")}`, yazdir: h => h.basvuranAdSoyad },
      { b: "Telefon", d: h => e(h.telefon || "—"), yazdir: h => h.telefon || "" },
      { b: "Adres", d: h => `${e(h.adres)}<span class="alt-satir">${e([h.mahalle, h.ilce].filter(Boolean).join(", "))}</span>`, yazdir: h => [h.adres, h.mahalle, h.ilce].filter(Boolean).join(", ") },
      { b: "Kişi", sag: true, d: h => sayi(h.kisiSayisi), yazdir: h => h.kisiSayisi },
    ];
    const ciz = () => { const f = liste.filter(h => pasif || h.aktif); tablo($("#hListe"), { sutunlar: sut, satirlar: f, tikla: h => haneDosya(h, yukle), satirSinifi: h => h.aktif ? "" : "soluk" }); return f; };
    let zaman;
    const yukle = async () => { liste = await apiGet("/api/haneler" + (ara ? "?ara=" + encodeURIComponent(ara) : "")); ciz(); };
    $("#hAra").oninput = ev => { ara = ev.target.value.trim(); clearTimeout(zaman); zaman = setTimeout(yukle, 300); };
    $("#hPasif").onchange = ev => { pasif = ev.target.checked; ciz(); };
    $("#hYaz").onclick = () => tabloYazdir("İhtiyaç sahipleri", sut, ciz());
    $("#hYeni").onclick = () => haneFormu(null, yukle);
    await yukle();
  },
});
function haneFormu(h, sonra) {
  return formPenceresi({
    baslik: h ? `Hane · ${h.dosyaNo}` : "Yeni hane", deger: h || { ilce: "Çukurova", kisiSayisi: 1, aktif: true },
    alanlar: [
      { ad: "dosyaNo", etiket: "Dosya no", zorunlu: true }, { ad: "basvuranAdSoyad", etiket: "Başvuran ad soyad", zorunlu: true },
      { ad: "telefon", etiket: "Telefon", tur: "tel" }, { ad: "kisiSayisi", etiket: "Hanedeki kişi sayısı", tur: "sayi", zorunlu: true },
      { ad: "adres", etiket: "Adres", zorunlu: true, genis: true },
      { ad: "mahalle", etiket: "Mahalle" }, { ad: "ilce", etiket: "İlçe", tur: "secim", secenekler: ILCELER },
      { ad: "enlem", etiket: "Enlem (isteğe bağlı)", tur: "sayi" }, { ad: "boylam", etiket: "Boylam (isteğe bağlı)", tur: "sayi" },
      { ad: "notlar", etiket: "Notlar", tur: "alan", genis: true },
      { ad: "aktif", etiket: "Aktif", tur: "onay", genis: true },
    ],
    kaydet: async v => { v.kisiSayisi = Math.max(1, Math.round(v.kisiSayisi || 1)); h ? await apiPut("/api/haneler/" + h.id, v) : await apiPost("/api/haneler", v); balon("Kaydedildi."); sonra?.(); },
  });
}

// ===================== Çağrılar =====================
Modul.ekle({
  id: "cagrilar", ad: "Çağrılar (kan · afet)", ikon: "🩸", grup: "Saha", gorunur: () => !Yetki.sayman(),
  async ac(alan, [id]) {
    let sadeceAcik = false, liste = [];
    alan.innerHTML = sayfaBasligi("Kan bağışı ve afet çağrıları", "Çağrı açılınca uygun gönüllülerin telefonuna anında bildirim gider", Yetki.gorevYonetim() ? `<button class="btn" id="cYeni">＋ Çağrı aç</button>` : "") + `
      <div class="araclar"><label class="kutu"><input type="checkbox" id="cAcik">Yalnızca açık çağrılar</label></div><div id="cListe"></div>`;
    const yukle = async () => {
      liste = await apiGet("/api/cagrilar" + (sadeceAcik ? "?acik=true" : ""));
      tablo($("#cListe"), {
        satirlar: liste, tikla: c => cagriDetay(c.id, yukle), bos: "Çağrı yok.", sutunlar: [
          { b: "Çağrı", d: c => `<b>${e(c.baslik)}</b><span class="alt-satir">${e(c.yer || "")}</span>` },
          { b: "Tür", d: c => rozet(etiket("cagri", c.tip), c.tip === "Afet" ? "sari" : "kirmizi") + (c.alanKanGrubu ? ` <small>${e(c.alanKanGrubu)}</small>` : "") },
          { b: "Ulaşılan", sag: true, d: c => sayi(c.hedefSayisi) },
          { b: "Yanıt", d: c => `✅ ${c.vardi} · 🚶 ${c.geliyor} · ✖ ${c.gelemiyor}` },
          { b: "Açılış", d: c => kisaTarih(c.olusturmaTarihi) },
          { b: "Durum", d: c => c.durum === "Acik" ? rozet("Açık", "yesil") : rozet("Kapandı") },
        ],
      });
    };
    $("#cAcik").onchange = ev => { sadeceAcik = ev.target.checked; yukle(); };
    $("#cYeni")?.addEventListener("click", () => cagriAc(yukle));
    await yukle();
    if (id) cagriDetay(id, yukle);
  },
});
function cagriAc(sonra) {
  return formPenceresi({
    baslik: "Yeni çağrı", deger: { tip: "KanBagisi" }, dugme: "Çağrıyı gönder",
    ustHtml: `<div class="mesaj u">Kan bağışı çağrısında yalnızca uygun kan grubundaki gönüllülere, afet çağrısında tüm aktif gönüllülere bildirim gider.</div>`,
    alanlar: [
      { ad: "tip", etiket: "Tür", tur: "secim", secenekler: [["KanBagisi", "🩸 Kan bağışı"], ["Afet", "⚠️ Afet / acil"]] },
      { ad: "alanKanGrubu", etiket: "Alıcının kan grubu", tur: "secim", bosSecenek: "Belirtilmedi", secenekler: KAN },
      { ad: "baslik", etiket: "Başlık", zorunlu: true, genis: true, yerTutucu: "Örn. Acil A Rh- kan ihtiyacı" },
      { ad: "yer", etiket: "Yer", genis: true, yerTutucu: "Hastane / toplanma noktası" },
      { ad: "aciklama", etiket: "Açıklama", tur: "alan", genis: true },
    ],
    kaydet: async v => { if (v.tip === "Afet") v.alanKanGrubu = null; const s = await apiPost("/api/cagrilar", v); balon(`Çağrı ${s.hedefSayisi} gönüllüye gönderildi.`); sonra?.(); },
  });
}
async function cagriDetay(id, sonra) {
  const { cagri: c, yanitlar } = await apiGet("/api/cagrilar/" + id);
  const p = pencere(`<h3>${e(c.baslik)} ${c.durum === "Acik" ? rozet("Açık", "yesil") : rozet("Kapandı")}</h3>
    <dl class="ayr"><dt>Tür</dt><dd>${e(etiket("cagri", c.tip))}</dd>${c.alanKanGrubu ? `<dt>Alıcı kan grubu</dt><dd>${e(c.alanKanGrubu)} · uygun: ${e((c.uygunKanGruplari || []).join(", "))}</dd>` : ""}
    <dt>Yer</dt><dd>${e(c.yer || "—")}</dd><dt>Açıklama</dt><dd>${e(c.aciklama || "—")}</dd><dt>Açılış</dt><dd>${tarih(c.olusturmaTarihi)}</dd>${c.kapanisTarihi ? `<dt>Kapanış</dt><dd>${tarih(c.kapanisTarihi)}</dd>` : ""}
    <dt>Ulaşılan</dt><dd>${sayi(c.hedefSayisi)} gönüllü</dd></dl>
    <div id="yl"></div>
    <div class="alt" style="margin-top:12px">${c.durum === "Acik" && Yetki.gorevYonetim() ? `<button class="btn ikincil" data-kp>Çağrıyı kapat</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  tablo($("#yl", p), {
    satirlar: yanitlar, bos: "Henüz yanıt yok.", sutunlar: [
      { b: "Gönüllü", d: y => `<b>${e(y.adSoyad)}</b><span class="alt-satir">${e(y.telefon || "")} ${y.kanGrubu ? "· " + e(y.kanGrubu) : ""}</span>` },
      { b: "Yanıt", d: y => rozet(etiket("yanit", y.durum), { Geliyorum: "mavi", Yolda: "sari", Vardim: "yesil", Gelemiyorum: "gri" }[y.durum]) },
      { b: "Not", d: y => e(y.not || "") }, { b: "Zaman", d: y => kisaTarih(y.tarih) }],
  });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-kp]", p)?.addEventListener("click", async () => {
    if (!await onayla("Çağrı kapatılacak; gönüllüler artık yanıt veremeyecek.")) return;
    try { await apiPost(`/api/cagrilar/${id}/kapat`); p.kapat(); balon("Çağrı kapatıldı."); sonra?.(); } catch (x) { balon(x.message, "kotu"); }
  });
}

// ===================== Bağışçılar =====================
Modul.ekle({
  id: "bagiscilar", ad: "Bağışçılar", ikon: "🤝", grup: "Saha", gorunur: () => !Yetki.sayman(),
  async ac(alan) {
    let liste = [], ara = "";
    alan.innerHTML = sayfaBasligi("Bağışçılar", "Ayni bağış yapan kişi ve kurumlar · etki raporuyla bağışının nereye ulaştığını gösterin", Yetki.depo() ? `<button class="btn" id="bgYeni">＋ Yeni bağışçı</button>` : "") + `
      <div class="araclar"><input type="search" id="bgAra" placeholder="Ad, telefon…"><span class="bosluk"></span><button class="btn ikincil kucuk" id="bgYaz">🖨️ Yazdır</button></div><div id="bgListe"></div>`;
    const sut = [
      { b: "Bağışçı", d: b => `<b>${e(b.ad)}</b>${b.aktif ? "" : " " + rozet("pasif")}`, yazdir: b => b.ad },
      { b: "Tür", d: b => b.kurumMu ? "Kurum" : "Kişi", yazdir: b => b.kurumMu ? "Kurum" : "Kişi" },
      { b: "İletişim", d: b => e([b.telefon, b.eposta].filter(Boolean).join(" · ") || "—"), yazdir: b => [b.telefon, b.eposta].filter(Boolean).join(" ") },
      { b: "Bağış", sag: true, d: b => sayi(b.bagisSayisi), yazdir: b => b.bagisSayisi },
      { b: "Son bağış", d: b => b.sonBagis ? kisaTarih(b.sonBagis) : "—", yazdir: b => tarih(b.sonBagis) },
      { b: "", d: b => `<button class="btn ikincil kucuk" data-et="${b.id}">Etki raporu</button>` },
    ];
    const ciz = () => { const f = liste.filter(b => icerir([b.ad, b.telefon, b.eposta].join(" "), ara)); tablo($("#bgListe"), { sutunlar: sut, satirlar: f, tikla: Yetki.depo() ? b => bagisciFormu(b, yukle) : null, satirSinifi: b => b.aktif ? "" : "soluk" }); $$("[data-et]", alan).forEach(x => x.onclick = () => etkiRaporu(liste.find(b => b.id === x.dataset.et))); return f; };
    const yukle = async () => { liste = await apiGet("/api/bagiscilar"); ciz(); };
    $("#bgAra").oninput = ev => { ara = ev.target.value; ciz(); };
    $("#bgYaz").onclick = () => tabloYazdir("Bağışçılar", sut.filter(s => s.b), ciz());
    $("#bgYeni")?.addEventListener("click", () => bagisciFormu(null, yukle));
    await yukle();
  },
});
function bagisciFormu(b, sonra) {
  return formPenceresi({
    baslik: b ? "Bağışçıyı düzenle" : "Yeni bağışçı", deger: b || { aktif: true },
    alanlar: [{ ad: "ad", etiket: "Ad / kurum adı", zorunlu: true, genis: true }, { ad: "kurumMu", etiket: "Kurum / firma", tur: "onay", genis: true },
      { ad: "telefon", etiket: "Telefon", tur: "tel" }, { ad: "eposta", etiket: "E-posta", tur: "eposta" }, { ad: "notlar", etiket: "Notlar", tur: "alan", genis: true }, { ad: "aktif", etiket: "Aktif", tur: "onay", genis: true }],
    kaydet: async v => { b ? await apiPut("/api/bagiscilar/" + b.id, v) : await apiPost("/api/bagiscilar", v); balon("Kaydedildi."); sonra?.(); },
  });
}
async function etkiRaporu(b) {
  const r = await apiGet(`/api/bagiscilar/${b.id}/etki?gun=365`);
  const govde = `<p>${e(r.mesaj || "")}</p>
    <h2>Bağışları (son 1 yıl)</h2><table><thead><tr><th>Tarih</th><th>Ürün</th><th class="sag">Miktar</th></tr></thead><tbody>${(r.bagislar || []).map(x => `<tr><td>${gun(x.tarih)}</td><td>${e(x.urun)}</td><td class="sag">${sayi(x.miktar)} ${e(x.birim)}</td></tr>`).join("") || `<tr><td colspan="3">Kayıt yok</td></tr>`}</tbody></table>
    <h2>Etkisi</h2><table><thead><tr><th>Ürün</th><th class="sag">Bağışlanan</th><th class="sag">Dağıtılan (toplam)</th><th class="sag">Ulaşılan hane</th></tr></thead><tbody>${(r.etki || []).map(x => `<tr><td>${e(x.urun)}</td><td class="sag">${sayi(x.bagislanan)} ${e(x.birim)}</td><td class="sag">${sayi(x.dagitilanToplam)}</td><td class="sag">${sayi(x.haneSayisi)}</td></tr>`).join("")}</tbody></table>
    <p><b>Toplam ulaşılan hane: ${sayi(r.toplamHane)}</b></p>`;
  const p = pencere(`<h3>${e(b.ad)} · etki raporu</h3>${govde.replace(/<h2>/g, '<h3 style="font-size:15px">').replace(/<\/h2>/g, "</h3>")}<div class="alt"><button class="btn ikincil" data-y>🖨️ Yazdır / teşekkür mektubu</button><button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-y]", p).onclick = () => yazdir("Bağış etki raporu", `<h1>Sayın ${e(b.ad)},</h1><p>Şubemize yaptığınız bağışlar için teşekkür ederiz. Bağışlarınızın ihtiyaç sahiplerine nasıl ulaştığını aşağıda bilgilerinize sunarız.</p>${govde}`);
}

// ===================== Kullanıcılar =====================
Modul.ekle({
  id: "kullanicilar", ad: "Kullanıcılar", ikon: "👥", grup: "Yönetim", gorunur: Yetki.yonetici,
  async ac(alan) {
    let liste = [], ara = "", filtre = "";
    alan.innerHTML = sayfaBasligi("Kullanıcılar", "Ofis kullanıcıları ve saha personeli · rol, e-posta ve şifre işlemleri", `<button class="btn" id="kYeni">＋ Yeni kullanıcı</button>`) + `
      <div class="araclar"><select id="kFiltre"><option value="">Tümü</option><option value="onay">Onay bekleyenler</option><option value="ofis">Ofis kullanıcıları</option><option value="saha">Saha personeli</option><option value="pasif">Pasifler</option><option value="epostasiz">E-postası olmayanlar</option></select>
      <input type="search" id="kAra" placeholder="Ad, kullanıcı adı, telefon…"><span class="bosluk"></span><button class="btn ikincil kucuk" id="kYaz">🖨️ Yazdır</button></div><div id="kListe"></div>`;
    const sut = [
      { b: "Ad soyad", d: k => `<b>${e(k.adSoyad)}</b><span class="alt-satir">${e(k.kullaniciAdi)}${k.kartNo ? " · " + e(k.kartNo) : ""}</span>`, yazdir: k => `${k.adSoyad} (${k.kullaniciAdi})` },
      { b: "Rol", d: k => e(etiket("rol", k.rol)) + (k.rol === "SahaPersoneli" ? `<span class="alt-satir">${e(etiket("personel", k.personelTipi))}</span>` : ""), yazdir: k => etiket("rol", k.rol) },
      { b: "İletişim", d: k => `${e(k.telefon || "—")}<span class="alt-satir">${k.eposta ? e(k.eposta) : '<span style="color:var(--k)">e-posta yok</span>'}</span>`, yazdir: k => `${k.telefon || ""} ${k.eposta || ""}` },
      { b: "Son giriş", d: k => k.sonGirisTarihi ? kisaTarih(k.sonGirisTarihi) : "—", yazdir: k => tarih(k.sonGirisTarihi) },
      { b: "Durum", d: k => k.onayBekliyor ? rozet("Onay bekliyor", "sari") : k.aktif ? rozet("Aktif", "yesil") : rozet("Pasif"), yazdir: k => k.onayBekliyor ? "Onay bekliyor" : k.aktif ? "Aktif" : "Pasif" },
    ];
    const ciz = () => {
      const f = liste.filter(k => icerir([k.adSoyad, k.kullaniciAdi, k.telefon, k.eposta, k.kartNo].join(" "), ara) && ({
        "": true, onay: k.onayBekliyor, ofis: k.rol !== "SahaPersoneli", saha: k.rol === "SahaPersoneli", pasif: !k.aktif, epostasiz: !k.eposta,
      })[filtre]);
      tablo($("#kListe"), { sutunlar: sut, satirlar: f, tikla: k => kullaniciDetay(k, yukle), satirSinifi: k => k.aktif || k.onayBekliyor ? "" : "soluk" });
      return f;
    };
    const yukle = async () => { liste = await apiGet("/api/kullanicilar"); ciz(); };
    $("#kAra").oninput = ev => { ara = ev.target.value; ciz(); };
    $("#kFiltre").onchange = ev => { filtre = ev.target.value; ciz(); };
    $("#kYaz").onclick = () => tabloYazdir("Kullanıcılar", sut, ciz());
    $("#kYeni").onclick = () => kullaniciFormu(null, yukle);
    await yukle();
  },
});
const ROL_SECENEK = () => Object.entries(ETIKET.rol).filter(([k]) => k !== "Admin" || rol() === "Admin");
function kullaniciFormu(k, sonra) {
  const alanlar = [
    ...(k ? [] : [{ ad: "kullaniciAdi", etiket: "Kullanıcı adı", zorunlu: true, ipucu: "Küçük harf, örn. ayse.kaya" }]),
    { ad: "adSoyad", etiket: "Ad soyad", zorunlu: true },
    { ad: "telefon", etiket: "Telefon", tur: "tel" }, { ad: "eposta", etiket: "E-posta (giriş kodu için)", tur: "eposta" },
    { ad: "rol", etiket: "Rol", tur: "secim", secenekler: ROL_SECENEK },
    { ad: "personelTipi", etiket: "Personel tipi", tur: "secim", secenekler: Object.entries(ETIKET.personel) },
    { ad: "kanGrubu", etiket: "Kan grubu", tur: "secim", bosSecenek: "Bilinmiyor", secenekler: KAN },
    ...(k ? [{ ad: "aktif", etiket: "Aktif (giriş yapabilir)", tur: "onay", genis: true }] : []),
  ];
  return formPenceresi({
    baslik: k ? `${k.adSoyad} · düzenle` : "Yeni kullanıcı", alanlar, deger: k || { rol: "SahaPersoneli", personelTipi: "Gonullu" },
    kaydet: async v => {
      if (k) { await apiPut("/api/kullanicilar/" + k.id, v); balon("Kaydedildi."); }
      else { v.kullaniciAdi = v.kullaniciAdi.toLowerCase(); const s = await apiPost("/api/kullanicilar", v); geciciSifreGoster(v.adSoyad, s.kullanici.kullaniciAdi, s.geciciSifre, s.kullanici.kartNo); }
      sonra?.();
    },
  });
}
async function kullaniciDetay(k, sonra) {
  const ben = k.id === oturum.kullanici.id;
  const p = pencere(`<div style="display:flex;gap:14px;align-items:center;margin-bottom:12px"><div class="av-buyuk" id="kav" style="width:72px;height:72px;border-radius:50%;background:var(--ka);color:var(--k);display:grid;place-items:center;font-weight:800;font-size:24px;overflow:hidden;flex:none">${e(basHarf(k.adSoyad))}</div>
    <div><h3 style="margin:0">${e(k.adSoyad)}</h3><div class="not">${e(k.kullaniciAdi)} · ${e(etiket("rol", k.rol))}</div></div></div>
    <dl class="ayr"><dt>Telefon</dt><dd>${e(k.telefon || "—")}</dd><dt>E-posta</dt><dd>${e(k.eposta || "— (giriş kodu gönderilemez)")}</dd><dt>Personel tipi</dt><dd>${e(etiket("personel", k.personelTipi))}</dd>
    <dt>Kart no</dt><dd>${e(k.kartNo || "—")}</dd><dt>Kan grubu</dt><dd>${e(k.kanGrubu || "—")}</dd><dt>Kayıt</dt><dd>${tarih(k.olusturmaTarihi)}</dd><dt>Son giriş</dt><dd>${tarih(k.sonGirisTarihi) || "—"}</dd></dl>
    <div class="alt" style="flex-wrap:wrap">
      ${k.onayBekliyor ? `<button class="btn yesil" data-on>Onayla</button>` : ""}
      <button class="btn ikincil" data-d>Düzenle</button><button class="btn ikincil" data-f>Fotoğraf</button>
      ${!ben ? `<button class="btn ikincil" data-s>Şifre sıfırla</button><button class="btn ikincil" data-sil>Sil</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  if (k.fotoVar) blobUrl(`/api/kullanicilar/${k.id}/foto`).then(u => { $("#kav", p).innerHTML = `<img src="${u}" style="width:100%;height:100%;object-fit:cover">`; }).catch(() => { });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-d]", p).onclick = () => { p.kapat(); kullaniciFormu(k, sonra); };
  $("[data-f]", p).onclick = async () => {
    const d = await dosyaSec("image/jpeg,image/png,image/webp");
    if (!d) return;
    try { const j = await kareJpeg(d); await dosyaYukle(`/api/kullanicilar/${k.id}/foto`, new File([j], "foto.jpg", { type: "image/jpeg" })); blobUrlOnbellek.delete(`/api/kullanicilar/${k.id}/foto`); balon("Fotoğraf yüklendi."); p.kapat(); sonra?.(); }
    catch (x) { balon(x.message, "kotu"); }
  };
  $("[data-on]", p)?.addEventListener("click", async () => { try { await apiPost(`/api/kullanicilar/${k.id}/onayla`, { rol: null }); balon("Hesap onaylandı."); p.kapat(); sonra?.(); } catch (x) { balon(x.message, "kotu"); } });
  $("[data-s]", p)?.addEventListener("click", async () => {
    if (!await onayla(`${k.adSoyad} için yeni geçici şifre üretilecek; eski şifresi geçersiz olacak.`)) return;
    try { const s = await apiPost(`/api/kullanicilar/${k.id}/sifre-sifirla`); p.kapat(); geciciSifreGoster(k.adSoyad, k.kullaniciAdi, s.geciciSifre); } catch (x) { balon(x.message, "kotu"); }
  });
  $("[data-sil]", p)?.addEventListener("click", async () => {
    if (!await onayla(`${k.adSoyad} silinecek. Geçmiş kayıtları olan kullanıcılar silinmez, pasife alınır.`, { evet: "Sil" })) return;
    try { await apiDel("/api/kullanicilar/" + k.id); p.kapat(); balon("İşlem tamam."); sonra?.(); } catch (x) { balon(x.message, "kotu"); }
  });
}
function kareJpeg(dosya, boyut = 512) {
  return new Promise((coz, red) => {
    const img = new Image();
    img.onload = () => {
      const k = Math.min(img.width, img.height), c = document.createElement("canvas"); c.width = c.height = boyut;
      c.getContext("2d").drawImage(img, (img.width - k) / 2, (img.height - k) / 2, k, k, 0, 0, boyut, boyut);
      c.toBlob(b => b ? coz(b) : red(new Error("Fotoğraf işlenemedi.")), "image/jpeg", 0.88);
      URL.revokeObjectURL(img.src);
    };
    img.onerror = () => red(new Error("Fotoğraf okunamadı."));
    img.src = URL.createObjectURL(dosya);
  });
}

// ===================== Kayan yazı =====================
Modul.ekle({
  id: "kayan", ad: "Uygulamadaki kayan yazı", ikon: "📣", grup: "Yönetim", gorunur: Yetki.yonetici,
  async ac(alan) {
    const v = await apiGet("/api/ayarlar/kayan-yazi");
    const goster = m => e(m).replace(/\*\*(.+?)\*\*/g, "<b>$1</b>");
    alan.innerHTML = sayfaBasligi("Uygulamadaki kayan yazı", "Gönüllülerin telefonunda alt bantta kayar. **kalın** yazmak için iki yıldız kullanın.") + `
      <div class="kart" style="max-width:780px"><div id="km"></div>
        <label><span>Metin</span><textarea id="kMetin" rows="3" maxlength="400">${e(v.metin)}</textarea></label>
        <label style="display:flex;gap:10px;align-items:center"><input type="checkbox" id="kAktif" style="width:20px;height:20px;accent-color:var(--k)" ${v.aktif ? "checked" : ""}><span style="margin:0">Kayan yazı açık</span></label>
        <span style="font-size:13.5px;font-weight:600">Önizleme</span><div class="onizleme" style="margin:6px 0 16px"><span id="kOn">${goster(v.metin)}</span></div>
        <div style="display:flex;justify-content:flex-end"><button class="btn" id="kKaydet">Kaydet</button></div></div>`;
    $("#kMetin").oninput = () => { $("#kOn").innerHTML = goster($("#kMetin").value); };
    $("#kKaydet").onclick = async ev => {
      ev.target.disabled = true;
      try { await apiPut("/api/ayarlar/kayan-yazi", { metin: $("#kMetin").value, aktif: $("#kAktif").checked }); balon("Kaydedildi. Telefonlarda bir sonraki açılışta görünür."); }
      catch (x) { balon(x.message, "kotu"); }
      ev.target.disabled = false;
    };
  },
});
