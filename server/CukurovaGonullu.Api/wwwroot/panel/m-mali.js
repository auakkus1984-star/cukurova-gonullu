"use strict";
/* Mali ve rapor modülleri: muhasebe, gönüllü saatleri ve teşekkür belgesi, faaliyet raporu, şeffaflık raporu, denetim izi */

function yaziIle(tutar) {
  tutar = Math.round(Math.abs(Number(tutar) || 0) * 100) / 100;
  const lira = Math.floor(tutar), kurus = Math.round((tutar - lira) * 100);
  const B = ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"], O = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
  const uclu = n => { const y = Math.floor(n / 100), o = Math.floor(n % 100 / 10), b = n % 10; return (y ? (y === 1 ? "" : B[y]) + "yüz" : "") + O[o] + B[b]; };
  const yaz = n => {
    if (n === 0) return "sıfır";
    const bas = ["", "bin", "milyon", "milyar", "trilyon"], p = [];
    for (let i = 0; n > 0; i++, n = Math.floor(n / 1000)) { const u = n % 1000; if (u) p.unshift((i === 1 && u === 1 ? "" : uclu(u)) + bas[i]); }
    return p.join("");
  };
  return yaz(lira) + " Türk lirası" + (kurus ? " " + yaz(kurus) + " kuruş" : "");
}
function grafikCiz(yer, seri) {
  const W = 1000, H = 300, sol = 56, sag = 10, ust = 14, alt = 34;
  const enb = Math.max(1, ...seri.flatMap(x => [x.gelir, x.gider]));
  const adim = Math.pow(10, Math.floor(Math.log10(enb))), kat = [1, 2, 2.5, 5, 10].find(k => k * adim * 4 >= enb) || 10;
  const tepe = kat * adim * 4, y = v => ust + (H - ust - alt) * (1 - v / tepe);
  const gw = (W - sol - sag) / seri.length, bw = Math.min(28, gw * 0.32), bosluk = 2;
  let s = `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Gelir gider grafiği">`;
  for (let i = 0; i <= 4; i++) {
    const v = tepe * i / 4, yy = y(v);
    s += `<line x1="${sol}" x2="${W - sag}" y1="${yy}" y2="${yy}" stroke="${i ? "#EFEAE8" : "#CFC8C5"}" stroke-width="1"/><text x="${sol - 8}" y="${yy + 4}" text-anchor="end" font-size="12" fill="#6E6466">${kisaTl(v)}</text>`;
  }
  const bar = (x, v, renk) => {
    if (v <= 0) return "";
    const y0 = y(0), h = Math.max(2, y0 - y(v)), r = Math.min(4, h / 2, bw / 2);
    return `<path d="M${x},${y0} V${y0 - h + r} Q${x},${y0 - h} ${x + r},${y0 - h} H${x + bw - r} Q${x + bw},${y0 - h} ${x + bw},${y0 - h + r} V${y0} Z" fill="${renk}"/>`;
  };
  seri.forEach((d, i) => {
    const m = sol + gw * i + gw / 2;
    s += `<rect class="vurgu" data-i="${i}" x="${sol + gw * i}" y="${ust}" width="${gw}" height="${H - ust - alt}" fill="transparent"/>` + bar(m - bw - bosluk / 2, d.gelir, "#1F6FB2") + bar(m + bosluk / 2, d.gider, "#B3122B");
    if (seri.length <= 12 || i % 2 === 0) s += `<text x="${m}" y="${H - 12}" text-anchor="middle" font-size="12" fill="#6E6466">${e(d.etiket)}</text>`;
  });
  s += `<rect class="hv" x="0" y="${ust}" width="${gw}" height="${H - ust - alt}" fill="rgba(31,26,27,.05)" style="display:none;pointer-events:none"/></svg><div class="ipucu"></div>`;
  yer.innerHTML = s;
  const ip = $(".ipucu", yer), hv = $(".hv", yer);
  $$(".vurgu", yer).forEach(r => {
    r.onmouseenter = () => {
      const i = +r.dataset.i, d = seri[i];
      hv.setAttribute("x", sol + gw * i); hv.style.display = "";
      ip.innerHTML = `<b>${e(d.etiket)}</b><div class="r"><i style="width:10px;height:10px;border-radius:3px;background:#1F6FB2"></i>Gelir <b style="margin-left:auto">${tl(d.gelir)}</b></div>
        <div class="r"><i style="width:10px;height:10px;border-radius:3px;background:#B3122B"></i>Gider <b style="margin-left:auto">${tl(d.gider)}</b></div>
        <div class="r" style="border-top:1px solid #eee;margin-top:3px;padding-top:3px">Net <b style="margin-left:auto">${tl(d.gelir - d.gider)}</b></div>`;
      const k = yer.getBoundingClientRect(), o = k.width / W;
      ip.style.left = Math.min(Math.max((sol + gw * i + gw / 2) * o, 90), k.width - 90) + "px"; ip.style.top = (ust * o + 4) + "px"; ip.style.display = "block";
    };
    r.onmouseleave = () => { ip.style.display = "none"; hv.style.display = "none"; };
  });
}

// ===================== Muhasebe =====================
let MALI = { hesaplar: [], kategoriler: [] };
async function maliTemel() {
  [MALI.hesaplar, MALI.kategoriler] = await Promise.all([apiGet("/api/muhasebe/hesaplar"), apiGet("/api/muhasebe/kategoriler")]);
}
Modul.ekle({
  id: "muhasebe", ad: "Muhasebe", ikon: "💰", grup: "Mali ve raporlar", gorunur: Yetki.muhasebe,
  async ac(alan, [sekme]) {
    await maliTemel();
    alan.innerHTML = sayfaBasligi("Muhasebe", Yetki.maliOnay() ? "Kayıtları onaylama yetkiniz var" : "Girdiğiniz kayıtlar başkan onayına düşer") + `<div id="mAlan"></div>`;
    icSekmeler($("#mAlan"), [["ozet", "Özet"], ["kayitlar", "Kayıtlar"], ["makbuz", "Bağış makbuzları"], ["aidat", "Üye aidatları"], ["ekstre", "Banka ekstresi"], ["rapor", "Dönem raporu"], ["hesap", "Hesaplar · kalemler"]],
      sekme || "ozet", (k, a) => ({ ozet: maliOzet, kayitlar: maliKayitlar, makbuz: makbuzlar, aidat: aidatlar, ekstre: ekstre, rapor: donemRaporu, hesap: hesaplarKalemler })[k](a));
  },
});
let periyot = "ay";
async function maliOzet(alan) {
  const [o, seri] = await Promise.all([apiGet("/api/muhasebe/ozet"), apiGet("/api/muhasebe/seri?periyot=" + periyot)]);
  const net = o.buAyGelir - o.buAyGider, tG = seri.reduce((a, x) => a + x.gelir, 0), tC = seri.reduce((a, x) => a + x.gider, 0);
  alan.innerHTML = `<div class="tiles">${tileTl("Toplam bakiye", o.toplamBakiye, "tüm aktif hesaplar")}${tileTl("Bu ay gelir", o.buAyGelir, "bağış, aidat, diğer")}${tileTl("Bu ay gider", o.buAyGider, "onaylı + bekleyen")}${tileTl("Bu ay net", net, net >= 0 ? "fazla" : "açık", net < 0)}
    ${tile("Onay bekleyen", o.onayBekleyen, Yetki.maliOnay() ? "Kayıtlar sekmesinden onaylayın" : "başkan onayında", o.onayBekleyen > 0)}${tile("Kalemsiz kayıt", o.kategorisizKayit, "sınıflandırılmalı", o.kategorisizKayit > 0)}${tile("Bu yıl makbuz", o.buYilMakbuz, "kesildi")}</div>
    <div class="kart" style="margin-bottom:14px"><div class="ust" style="margin-bottom:10px"><h3 style="margin:0">Gelir ve gider</h3>
      <div class="sag"><div class="secici" id="per">${[["hafta", "Haftalık"], ["ay", "Aylık"], ["yil", "Yıllık"]].map(([k, a]) => `<button data-p="${k}" class="${k === periyot ? "s" : ""}">${a}</button>`).join("")}</div></div></div>
      <div class="lejant"><span><i style="background:var(--gelir)"></i>Gelir · ${tl(tG)}</span><span><i style="background:var(--gider)"></i>Gider · ${tl(tC)}</span></div><div class="grafik" id="grafik"></div></div>
    <div class="kart tablo"><h3>Hesaplar</h3><table><thead><tr><th>Hesap</th><th>Tür</th><th class="sag">Bakiye</th></tr></thead><tbody>
      ${o.hesaplar.filter(h => h.aktif).map(h => `<tr><td><b>${e(h.ad)}</b>${h.iban ? `<span class="alt-satir">${e(h.bankaAdi || "")} ${e(h.iban)}</span>` : ""}</td><td>${e(etiket("hesap", h.tur))}</td><td class="sag">${tl(h.bakiye)}</td></tr>`).join("")}</tbody></table></div>`;
  $$("#per button", alan).forEach(b => b.onclick = () => { periyot = b.dataset.p; maliOzet(alan); });
  grafikCiz($("#grafik", alan), seri);
}

async function maliKayitlar(alan) {
  const ayBasi = isoGun(new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  const f = { baslangic: ayBasi, bitis: bugunIso(), hesapId: "", tur: "", ara: "", onaysiz: false, iptaller: false };
  alan.innerHTML = `<div class="araclar"><input type="date" id="kB" value="${f.baslangic}"><input type="date" id="kS" value="${f.bitis}">
    <select id="kH"><option value="">Tüm hesaplar</option>${MALI.hesaplar.map(h => `<option value="${h.id}">${e(h.ad)}</option>`).join("")}</select>
    <select id="kT"><option value="">Gelir + gider + virman</option>${Object.entries(ETIKET.kayit).map(([k, a]) => `<option value="${k}">${a}</option>`).join("")}</select>
    <input type="search" id="kA" placeholder="Açıklama, belge no, karşı taraf…"><label class="kutu"><input type="checkbox" id="kO">Onay bekleyenler</label><label class="kutu"><input type="checkbox" id="kI">İptaller</label></div>
    <div class="araclar"><button class="btn yesil kucuk" id="kGelir">＋ Gelir</button><button class="btn kucuk" id="kGider">＋ Gider</button><button class="btn ikincil kucuk" id="kVirman">⇄ Virman</button>
    ${Yetki.maliOnay() ? `<button class="btn ikincil kucuk" id="kOnay">✔ Seçilenleri onayla</button>` : ""}<span class="bosluk"></span><button class="btn ikincil kucuk" id="kYaz">🖨️ Yazdır</button><button class="btn ikincil kucuk" id="kCsv">⬇ Excel (CSV)</button></div>
    <div class="ozet-satir" id="kOzet"></div><div id="kListe"></div>`;
  let liste = [];
  const secili = new Set();
  const sut = [
    ...(Yetki.maliOnay() ? [{ b: "", d: x => !x.onayli && !x.iptal ? `<input type="checkbox" data-sec="${x.id}" ${secili.has(x.id) ? "checked" : ""} style="width:18px;height:18px;accent-color:var(--k)">` : "" }] : []),
    { b: "Tarih", d: x => gun(x.tarih), yazdir: x => gun(x.tarih) },
    { b: "Hesap", d: x => e(x.hesap) + (x.tur === "Virman" ? ` → ${e(x.karsiHesap)}` : ""), yazdir: x => x.hesap + (x.tur === "Virman" ? " → " + x.karsiHesap : "") },
    { b: "Kalem", d: x => x.tur === "Virman" ? rozet("Virman", "mavi") : x.kategori ? e(x.kategori) : `<span style="color:var(--k)">kalemsiz</span>`, yazdir: x => x.tur === "Virman" ? "Virman" : x.kategori || "" },
    { b: "Açıklama", d: x => `${e(x.aciklama)}<span class="alt-satir">${e([x.karsiTaraf, x.belgeNo ? "Belge: " + x.belgeNo : ""].filter(Boolean).join(" · "))}</span>`, yazdir: x => [x.aciklama, x.karsiTaraf, x.belgeNo].filter(Boolean).join(" · ") },
    { b: "Giriş", sag: true, d: x => x.tur === "Gelir" ? `<b style="color:var(--gelir)">${tl(x.tutar)}</b>` : "", yazdir: x => x.tur === "Gelir" ? sayi(x.tutar) : "" },
    { b: "Çıkış", sag: true, d: x => x.tur === "Gider" ? `<b style="color:var(--gider)">${tl(x.tutar)}</b>` : x.tur === "Virman" ? tl(x.tutar) : "", yazdir: x => x.tur !== "Gelir" ? sayi(x.tutar) : "" },
    { b: "Durum", d: x => (x.iptal ? rozet("İptal", "kirmizi") : x.onayli ? rozet("Onaylı", "yesil") : rozet("Onay bekliyor", "sari")) + (x.belgeVar ? " 📎" : "") + (x.otomatik ? `<span class="alt-satir">otomatik</span>` : ""), yazdir: x => x.iptal ? "İptal" : x.onayli ? "Onaylı" : "Bekliyor" },
  ];
  const ciz = () => {
    tablo($("#kListe"), { sutunlar: sut, satirlar: liste, tikla: x => kayitDetay(x, yukle), satirSinifi: x => x.iptal ? "cizili" : "", bos: "Bu dönemde kayıt yok." });
    $$("[data-sec]", alan).forEach(c => c.onchange = () => c.checked ? secili.add(c.dataset.sec) : secili.delete(c.dataset.sec));
    const g = liste.filter(x => !x.iptal && x.tur === "Gelir").reduce((a, x) => a + x.tutar, 0), c = liste.filter(x => !x.iptal && x.tur === "Gider").reduce((a, x) => a + x.tutar, 0);
    $("#kOzet").innerHTML = `<span>Gelir: <b>${tl(g)}</b></span><span>Gider: <b>${tl(c)}</b></span><span>Fark: <b>${tl(g - c)}</b></span><span>Onay bekleyen: <b>${liste.filter(x => !x.onayli && !x.iptal).length}</b></span>`;
  };
  const yukle = async () => {
    const q = Object.entries(f).filter(([, v]) => v !== "" && v !== false).map(([k, v]) => `${k}=${encodeURIComponent(v)}`);
    liste = await apiGet("/api/muhasebe/kayitlar" + (q.length ? "?" + q.join("&") : "")); secili.clear(); ciz();
  };
  let zaman;
  [["kB", "baslangic"], ["kS", "bitis"], ["kH", "hesapId"], ["kT", "tur"]].forEach(([i, k]) => $("#" + i).onchange = ev => { f[k] = ev.target.value; yukle(); });
  $("#kA").oninput = ev => { f.ara = ev.target.value.trim(); clearTimeout(zaman); zaman = setTimeout(yukle, 350); };
  $("#kO").onchange = ev => { f.onaysiz = ev.target.checked; yukle(); };
  $("#kI").onchange = ev => { f.iptaller = ev.target.checked; yukle(); };
  $("#kGelir").onclick = () => kayitFormu(null, "Gelir", yukle);
  $("#kGider").onclick = () => kayitFormu(null, "Gider", yukle);
  $("#kVirman").onclick = () => kayitFormu(null, "Virman", yukle);
  $("#kOnay")?.addEventListener("click", async () => {
    if (!secili.size) return balon("Onaylanacak kayıtları soldaki kutulardan seçin.");
    if (!await onayla(`${secili.size} kayıt onaylanacak. Onaylı kayıtlar ancak iptal edilerek düzeltilebilir.`, { evet: "Onayla" })) return;
    try { const s = await apiPost("/api/muhasebe/kayitlar/onayla", { idler: [...secili] }); balon(`${s?.onaylanan ?? secili.size} kayıt onaylandı.`); yukle(); } catch (x) { balon(x.message, "kotu"); }
  });
  const yazSut = sut.filter(s => s.b);
  $("#kYaz").onclick = () => tabloYazdir(`Gelir-gider kayıtları ${gun(f.baslangic)} – ${gun(f.bitis)}`, yazSut, liste);
  $("#kCsv").onclick = () => csvIndir("muhasebe-kayitlari", yazSut, liste);
  await yukle();
}
async function kayitFormu(x, tur, sonra) {
  tur = x?.tur || tur;
  const [bagiscilar, uyeler] = tur === "Gelir" ? await Promise.all([apiGet("/api/muhasebe/bagiscilar").catch(() => []), apiGet("/api/uyeler").catch(() => [])]) : [[], []];
  const aktifH = MALI.hesaplar.filter(h => h.aktif || h.id === x?.hesapId);
  const alanlar = [
    { ad: "tarih", etiket: "Tarih", tur: "tarih", zorunlu: true }, { ad: "tutar", etiket: "Tutar (₺)", tur: "para", zorunlu: true },
    { ad: "hesapId", etiket: tur === "Virman" ? "Çıkan hesap" : "Hesap", tur: "secim", secenekler: aktifH.map(h => [h.id, h.ad]), zorunlu: true },
    ...(tur === "Virman" ? [{ ad: "karsiHesapId", etiket: "Giren hesap", tur: "secim", secenekler: aktifH.map(h => [h.id, h.ad]), zorunlu: true }]
      : [{ ad: "kategoriId", etiket: "Kalem", tur: "secim", bosSecenek: "Seçin…", secenekler: MALI.kategoriler.filter(k => k.tur === tur && (k.aktif || k.id === x?.kategoriId)).map(k => [k.id, k.ad]) }]),
    { ad: "aciklama", etiket: "Açıklama", zorunlu: true, genis: true },
    { ad: "karsiTaraf", etiket: tur === "Gider" ? "Ödenen kişi / firma" : "Karşı taraf" }, { ad: "belgeNo", etiket: "Belge / fatura no" },
    ...(tur === "Gelir" ? [{ ad: "bagisciId", etiket: "Bağışçı (bağışsa)", tur: "secim", bosSecenek: "—", secenekler: bagiscilar.map(b => [b.id, b.ad]) }, { ad: "uyeId", etiket: "Üye (aidatsa)", tur: "secim", bosSecenek: "—", secenekler: uyeler.map(u => [u.id, u.adSoyad]) }] : []),
  ];
  return formPenceresi({
    baslik: x ? `${etiket("kayit", tur)} kaydı · düzenle` : `Yeni ${etiket("kayit", tur).toLocaleLowerCase("tr-TR")} kaydı`, alanlar,
    deger: x || { tarih: bugunIso(), hesapId: aktifH[0]?.id },
    ustHtml: x?.onayli ? `<div class="mesaj u">Bu kayıt onaylı. Değiştirince yeniden onaya düşer.</div>` : "",
    kaydet: async v => {
      if (!(v.tutar > 0)) throw new Error("Tutar sıfırdan büyük olmalı.");
      if (tur === "Virman" && v.hesapId === v.karsiHesapId) throw new Error("Çıkan ve giren hesap aynı olamaz.");
      const g = { karsiHesapId: null, kategoriId: null, bagisciId: null, uyeId: null, ...v, tur };
      x ? await apiPut("/api/muhasebe/kayitlar/" + x.id, g) : await apiPost("/api/muhasebe/kayitlar", g);
      balon("Kaydedildi."); sonra?.();
    },
  });
}
function kayitDetay(x, sonra) {
  const p = pencere(`<h3>${e(etiket("kayit", x.tur))} · ${tl(x.tutar)} ${x.iptal ? rozet("İptal", "kirmizi") : x.onayli ? rozet("Onaylı", "yesil") : rozet("Onay bekliyor", "sari")}</h3>
    <dl class="ayr"><dt>Tarih</dt><dd>${gun(x.tarih)}</dd><dt>Hesap</dt><dd>${e(x.hesap)}${x.karsiHesap ? " → " + e(x.karsiHesap) : ""}</dd><dt>Kalem</dt><dd>${e(x.kategori || "—")}</dd>
    <dt>Açıklama</dt><dd>${e(x.aciklama)}</dd><dt>Karşı taraf</dt><dd>${e(x.karsiTaraf || "—")}</dd><dt>Belge no</dt><dd>${e(x.belgeNo || "—")}</dd>
    ${x.onayTarihi ? `<dt>Onay</dt><dd>${tarih(x.onayTarihi)}</dd>` : ""}${x.iptalNedeni ? `<dt>İptal nedeni</dt><dd>${e(x.iptalNedeni)}</dd>` : ""}${x.otomatik ? `<dt>Kaynak</dt><dd>${x.makbuzId ? "Bağış makbuzundan" : x.aidatId ? "Aidat tahsilatından" : "Banka ekstresinden"} otomatik</dd>` : ""}</dl>
    <div class="alt" style="flex-wrap:wrap">${x.belgeVar ? `<button class="btn ikincil" data-ba>📎 Belgeyi aç</button>` : ""}${!x.iptal ? `<button class="btn ikincil" data-by>📎 ${x.belgeVar ? "Belgeyi değiştir" : "Fatura / dekont yükle"}</button>` : ""}
      ${!x.iptal && !x.makbuzId && !x.aidatId ? `<button class="btn ikincil" data-d>Düzenle</button>` : ""}${!x.iptal && (Yetki.maliOnay() || !x.onayli) ? `<button class="btn ikincil" data-ip>İptal et</button>` : ""}
      ${!x.iptal && !x.onayli && Yetki.maliOnay() ? `<button class="btn yesil" data-on>Onayla</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-ba]", p)?.addEventListener("click", () => dosyaAc(`/api/muhasebe/kayitlar/${x.id}/belge`));
  $("[data-by]", p)?.addEventListener("click", async () => { const d = await dosyaSec(); if (!d) return; try { await dosyaYukle(`/api/muhasebe/kayitlar/${x.id}/belge`, d); blobUrlOnbellek.delete(`/api/muhasebe/kayitlar/${x.id}/belge`); balon("Belge yüklendi."); p.kapat(); sonra?.(); } catch (y) { balon(y.message, "kotu"); } });
  $("[data-d]", p)?.addEventListener("click", () => { p.kapat(); kayitFormu(x, x.tur, sonra); });
  $("[data-ip]", p)?.addEventListener("click", async () => { const n = await sor("Kaydı iptal et", "İptal nedeni"); if (!n) return; try { await apiPost(`/api/muhasebe/kayitlar/${x.id}/iptal`, { neden: n }); balon("Kayıt iptal edildi."); p.kapat(); sonra?.(); } catch (y) { balon(y.message, "kotu"); } });
  $("[data-on]", p)?.addEventListener("click", async () => { try { await apiPost("/api/muhasebe/kayitlar/onayla", { idler: [x.id] }); balon("Onaylandı."); p.kapat(); sonra?.(); } catch (y) { balon(y.message, "kotu"); } });
}

async function makbuzlar(alan) {
  let yil = new Date().getFullYear();
  alan.innerHTML = `<div class="araclar"><select id="mkY">${[0, 1, 2, 3, 4].map(i => new Date().getFullYear() - i).map(y => `<option>${y}</option>`).join("")}</select><span class="bosluk"></span><button class="btn ikincil kucuk" id="mkYaz">🖨️ Makbuz defteri</button><button class="btn" id="mkYeni">＋ Makbuz kes</button></div><div class="ozet-satir" id="mkOzet"></div><div id="mkListe"></div>`;
  let liste = [];
  const sut = [
    { b: "Makbuz no", d: m => `<b>${e(m.makbuzNo)}</b>`, yazdir: m => m.makbuzNo }, { b: "Tarih", d: m => gun(m.tarih), yazdir: m => gun(m.tarih) },
    { b: "Bağışçı", d: m => e(m.bagisciAdi), yazdir: m => m.bagisciAdi }, { b: "Açıklama", d: m => e(m.aciklama || ""), yazdir: m => m.aciklama || "" },
    { b: "Ödeme", d: m => e(etiket("odeme", m.odemeSekli)), yazdir: m => etiket("odeme", m.odemeSekli) },
    { b: "Tutar", sag: true, d: m => `<b>${tl(m.tutar)}</b>`, yazdir: m => sayi(m.tutar) },
    { b: "Durum", d: m => m.iptal ? rozet("İptal", "kirmizi") : rozet("Geçerli", "yesil"), yazdir: m => m.iptal ? "İptal" : "" },
  ];
  const yukle = async () => {
    liste = await apiGet("/api/muhasebe/makbuzlar?yil=" + yil);
    const g = liste.filter(m => !m.iptal);
    $("#mkOzet").innerHTML = `<span>Geçerli makbuz: <b>${g.length}</b></span><span>Toplam: <b>${tl(g.reduce((a, m) => a + m.tutar, 0))}</b></span>`;
    tablo($("#mkListe"), { sutunlar: sut, satirlar: liste, tikla: m => makbuzDetay(m, yukle), satirSinifi: m => m.iptal ? "cizili" : "", bos: "Bu yıl makbuz kesilmemiş." });
  };
  $("#mkY").onchange = ev => { yil = +ev.target.value; yukle(); };
  $("#mkYaz").onclick = () => tabloYazdir(`Bağış makbuz defteri ${yil}`, sut, liste);
  $("#mkYeni").onclick = async () => {
    const bagiscilar = await apiGet("/api/muhasebe/bagiscilar").catch(() => []);
    const bekle = formPenceresi({
      baslik: "Bağış makbuzu kes", dugme: "Makbuzu kes", deger: { tarih: bugunIso(), odemeSekli: "Nakit", hesapId: MALI.hesaplar.find(h => h.aktif)?.id },
      ustHtml: `<div class="mesaj i">Makbuz kesilince gelir kaydı da otomatik oluşur. Kayıtlı bağışçıyı seçerseniz adı dolar.</div>`,
      alanlar: [
        { ad: "bagisciId", etiket: "Kayıtlı bağışçı", tur: "secim", bosSecenek: "— yeni / kayıtsız —", secenekler: bagiscilar.map(b => [b.id, b.ad]), genis: true },
        { ad: "bagisciAdi", etiket: "Bağışçı adı / unvanı", zorunlu: true }, { ad: "kurumMu", etiket: "Kurum / firma", tur: "onay" },
        { ad: "kimlikNo", etiket: "T.C. / vergi no" }, { ad: "telefon", etiket: "Telefon", tur: "tel" }, { ad: "adres", etiket: "Adres", genis: true },
        { ad: "tarih", etiket: "Tarih", tur: "tarih", zorunlu: true }, { ad: "tutar", etiket: "Tutar (₺)", tur: "para", zorunlu: true },
        { ad: "odemeSekli", etiket: "Ödeme şekli", tur: "secim", secenekler: Object.entries(ETIKET.odeme) }, { ad: "hesapId", etiket: "Hesap", tur: "secim", secenekler: MALI.hesaplar.filter(h => h.aktif).map(h => [h.id, h.ad]) },
        { ad: "aciklama", etiket: "Bağışın amacı / açıklama", genis: true, yerTutucu: "Örn. Ramazan gıda kolisi bağışı" },
      ],
      kaydet: async v => { if (!(v.tutar > 0)) throw new Error("Tutar sıfırdan büyük olmalı."); return apiPost("/api/muhasebe/makbuzlar", v); },
    });
    const p = pencereYigini[pencereYigini.length - 1];
    $("[name=bagisciId]", p).onchange = ev => {
      const b = bagiscilar.find(x => x.id === ev.target.value);
      if (b) { $("[name=bagisciAdi]", p).value = b.ad; $("[name=kurumMu]", p).checked = b.kurumMu; if (b.telefon) $("[name=telefon]", p).value = b.telefon; }
    };
    const s = await bekle;
    if (s) { await yukle(); makbuzYazdir(s); }
  };
  await yukle();
}
function makbuzDetay(m, sonra) {
  const p = pencere(`<h3>Makbuz ${e(m.makbuzNo)} ${m.iptal ? rozet("İptal", "kirmizi") : ""}</h3>
    <dl class="ayr"><dt>Tarih</dt><dd>${gun(m.tarih)}</dd><dt>Bağışçı</dt><dd>${e(m.bagisciAdi)}</dd><dt>T.C. / vergi no</dt><dd>${e(m.kimlikNo || "—")}</dd><dt>Adres</dt><dd>${e(m.adres || "—")}</dd>
    <dt>Tutar</dt><dd>${tl(m.tutar)} (${e(yaziIle(m.tutar))})</dd><dt>Ödeme</dt><dd>${e(etiket("odeme", m.odemeSekli))}</dd><dt>Açıklama</dt><dd>${e(m.aciklama || "—")}</dd>${m.iptalNedeni ? `<dt>İptal nedeni</dt><dd>${e(m.iptalNedeni)}</dd>` : ""}</dl>
    <div class="alt"><button class="btn ikincil" data-y>🖨️ Yazdır</button>${!m.iptal && Yetki.maliOnay() ? `<button class="btn ikincil" data-ip>İptal et</button>` : ""}<button class="btn" data-k>Kapat</button></div>`);
  $("[data-k]", p).onclick = p.kapat;
  $("[data-y]", p).onclick = () => makbuzYazdir(m);
  $("[data-ip]", p)?.addEventListener("click", async () => { const n = await sor("Makbuzu iptal et", "İptal nedeni"); if (!n) return; try { await apiPost(`/api/muhasebe/makbuzlar/${m.id}/iptal`, { neden: n }); balon("Makbuz ve bağlı gelir kaydı iptal edildi."); p.kapat(); sonra?.(); } catch (y) { balon(y.message, "kotu"); } });
}
function makbuzYazdir(m) {
  const tek = kopya => `<div style="border:1.5px solid #B3122B;border-radius:8px;padding:14px 18px;margin-bottom:16px;position:relative">
    <div style="display:flex;justify-content:space-between"><b style="font-size:14pt">BAĞIŞ ALINDI BELGESİ</b><div style="text-align:right">No: <b>${e(m.makbuzNo)}</b><br>Tarih: ${gun(m.tarih)}</div></div>
    <dl style="margin-top:10px"><dt>Bağışçı</dt><dd>${e(m.bagisciAdi)}</dd><dt>T.C. / vergi no</dt><dd>${e(m.kimlikNo || "")}</dd><dt>Adres</dt><dd>${e(m.adres || "")}</dd>
    <dt>Tutar</dt><dd>${tl(m.tutar)}</dd><dt>Yazıyla</dt><dd>${e(yaziIle(m.tutar))}</dd><dt>Ödeme şekli</dt><dd>${e(etiket("odeme", m.odemeSekli))}</dd><dt>Açıklama</dt><dd>${e(m.aciklama || "Bağış")}</dd></dl>
    <div style="display:flex;justify-content:space-between;margin-top:26px;font-size:10pt"><span>${kopya}</span><span>Teslim alan · imza / kaşe</span></div>
    ${m.iptal ? `<div style="position:absolute;inset:0;display:grid;place-items:center;font-size:48pt;color:rgba(179,18,43,.25);font-weight:900;transform:rotate(-18deg)">İPTAL</div>` : ""}</div>`;
  yazdir(`Bağış makbuzu ${m.makbuzNo}`, tek("Bağışçı nüshası") + tek("Şube nüshası"));
}

async function aidatlar(alan) {
  let yil = new Date().getFullYear(), ara = "", v = null;
  alan.innerHTML = `<div class="araclar"><select id="aY">${[1, 0, -1, -2, -3].map(i => new Date().getFullYear() + i).map(y => `<option ${y === yil ? "selected" : ""}>${y}</option>`).join("")}</select>
    <input type="search" id="aA" placeholder="Üye ara…"><span class="bosluk"></span>${Yetki.maliOnay() ? `<button class="btn ikincil kucuk" id="aTutar">Yıllık aidatı belirle</button>` : ""}<button class="btn ikincil kucuk" id="aYaz">🖨️ Aidat listesi</button></div>
    <div class="ozet-satir" id="aOzet"></div><div id="aListe"></div>`;
  const sut = [
    { b: "Üye", d: u => `<b>${e(u.adSoyad)}</b><span class="alt-satir">${e(u.uyeNo || "")} ${e(u.telefon || "")}</span>`, yazdir: u => `${u.adSoyad} ${u.uyeNo || ""}` },
    { b: "Ödenen", sag: true, d: u => tl(u.odenen), yazdir: u => sayi(u.odenen) }, { b: "Kalan", sag: true, d: u => u.kalan > 0 ? `<b style="color:var(--k)">${tl(u.kalan)}</b>` : "—", yazdir: u => sayi(u.kalan) },
    { b: "Son ödeme", d: u => gun(u.sonOdeme) || "—", yazdir: u => gun(u.sonOdeme) },
    { b: "Durum", d: u => v.tutar > 0 && u.kalan <= 0 ? rozet("Ödendi", "yesil") : u.odenen > 0 ? rozet("Kısmi", "sari") : rozet("Ödenmedi", "kirmizi"), yazdir: u => u.kalan <= 0 ? "Ödendi" : u.odenen > 0 ? "Kısmi" : "Ödenmedi" },
    { b: "", d: u => u.kalan > 0 || v.tutar === 0 ? `<button class="btn yesil kucuk" data-th="${u.uyeId}">Tahsil et</button>` : "" },
  ];
  const ciz = () => {
    const f = v.uyeler.filter(u => icerir(u.adSoyad + " " + (u.uyeNo || ""), ara));
    tablo($("#aListe"), { sutunlar: sut, satirlar: f, tikla: aidatDetay, bos: "Aktif üye yok." });
    $$("[data-th]", alan).forEach(b => b.onclick = () => aidatTahsil(v.uyeler.find(u => u.uyeId === b.dataset.th)));
    return f;
  };
  const yukle = async () => {
    v = await apiGet("/api/muhasebe/aidatlar?yil=" + yil);
    $("#aOzet").innerHTML = `<span>${yil} yıllık aidat: <b>${v.tutar ? tl(v.tutar) : "belirlenmedi"}</b></span><span>Tahsil edilen: <b>${tl(v.toplamTahsil)}</b></span><span>Beklenen: <b>${tl(v.beklenen)}</b></span><span>Ödeyen: <b>${v.uyeler.filter(u => u.odenen > 0).length} / ${v.uyeler.length}</b></span>`;
    ciz();
  };
  const aidatTahsil = u => formPenceresi({
    baslik: `${u.adSoyad} · aidat tahsilatı`, genislik: "", deger: { tutar: u.kalan > 0 ? u.kalan : v.tutar, odemeTarihi: bugunIso(), odemeSekli: "Nakit", hesapId: MALI.hesaplar.find(h => h.aktif)?.id },
    alanlar: [{ ad: "tutar", etiket: "Tutar (₺)", tur: "para", zorunlu: true, genis: true }, { ad: "odemeTarihi", etiket: "Ödeme tarihi", tur: "tarih", zorunlu: true },
      { ad: "odemeSekli", etiket: "Ödeme şekli", tur: "secim", secenekler: Object.entries(ETIKET.odeme) }, { ad: "hesapId", etiket: "Hesap", tur: "secim", secenekler: MALI.hesaplar.filter(h => h.aktif).map(h => [h.id, h.ad]), genis: true }],
    kaydet: async d => { if (!(d.tutar > 0)) throw new Error("Tutar sıfırdan büyük olmalı."); await apiPost("/api/muhasebe/aidatlar", { ...d, uyeId: u.uyeId, yil }); balon("Tahsilat kaydedildi."); yukle(); },
  });
  const aidatDetay = u => {
    const p = pencere(`<h3>${e(u.adSoyad)} · ${yil} aidatları</h3>${u.odemeler.length ? `<table><thead><tr><th>Tarih</th><th>Ödeme</th><th class="sag">Tutar</th><th></th></tr></thead><tbody>${u.odemeler.map(o => `<tr><td>${gun(o.odemeTarihi)}</td><td>${e(etiket("odeme", o.odemeSekli))}</td><td class="sag">${tl(o.tutar)}</td><td>${Yetki.maliOnay() ? `<button class="btn ikincil kucuk" data-ip="${o.id}">İptal</button>` : ""}</td></tr>`).join("")}</tbody></table>` : `<div class="bos">Bu yıl ödeme yok.</div>`}
      <div class="alt" style="margin-top:12px"><button class="btn yesil" data-t>Tahsil et</button><button class="btn" data-k>Kapat</button></div>`);
    $("[data-k]", p).onclick = p.kapat;
    $("[data-t]", p).onclick = () => { p.kapat(); aidatTahsil(u); };
    $$("[data-ip]", p).forEach(b => b.onclick = async () => { if (!await onayla("Aidat ödemesi ve bağlı gelir kaydı iptal edilecek.")) return; try { await apiPost(`/api/muhasebe/aidatlar/${b.dataset.ip}/iptal`); p.kapat(); balon("İptal edildi."); yukle(); } catch (x) { balon(x.message, "kotu"); } });
  };
  $("#aY").onchange = ev => { yil = +ev.target.value; yukle(); };
  $("#aA").oninput = ev => { ara = ev.target.value; ciz(); };
  $("#aYaz").onclick = () => tabloYazdir(`${yil} üye aidat listesi`, sut.filter(s => s.b), ciz());
  $("#aTutar")?.addEventListener("click", async () => {
    const t = await sor(`${yil} yıllık aidat tutarı`, "Tutar (₺)", { deger: v.tutar ? String(v.tutar).replace(".", ",") : "" });
    if (t === null) return;
    const n = sayiCoz(t); if (!(n >= 0)) return balon("Geçerli bir tutar yazın.", "kotu");
    try { await apiPut("/api/muhasebe/aidatlar/tutar", { yil, tutar: n }); balon("Aidat tutarı kaydedildi."); yukle(); } catch (x) { balon(x.message, "kotu"); }
  });
  await yukle();
}

// ---- Banka ekstresi (CSV) ----
const TAHMIN = [
  [["aidat"], "Üye aidatı"], [["bağış", "bagis", "bağis", "bagış", "kurban", "fitre", "zekat", "zekât"], "Bağış (nakdi)"], [["faiz"], "Faiz / banka geliri"], [["kira"], "Kira"],
  [["enerjisa", "toroslar", "elektrik", "aski", "su idaresi", "doğalgaz", "dogalgaz", "aksagaz", "igdaş"], "Elektrik · su · doğalgaz"],
  [["turkcell", "vodafone", "türk telekom", "turk telekom", "superonline", "internet"], "İnternet · telefon"],
  [["akaryakıt", "akaryakit", "opet", "shell", "petrol ofisi", "bp ", "total"], "Yakıt · ulaşım"],
  [["masraf", "komisyon", "ücret", "ucret", "eft ücr", "havale ücr", "bsmv"], "Banka masrafı"], [["maaş", "maas", "sgk", "personel"], "Personel"],
  [["vergi", "harç", "harc", "gib "], "Vergi · harç"], [["genel müdürlük", "genel mudurluk", "kızılay genel", "kizilay genel"], "Genel Merkez aktarımı"],
];
function csvAyristir(metin) {
  metin = metin.replace(/^﻿/, "");
  const ilk = metin.split("\n").slice(0, 20);
  const ayirici = [";", "\t", ","].sort((a, b) => ilk.reduce((s, l) => s + l.split(b).length, 0) - ilk.reduce((s, l) => s + l.split(a).length, 0))[0];
  const sonuc = []; let alan = "", satir = [], t = false;
  for (let i = 0; i < metin.length; i++) {
    const c = metin[i];
    if (t) { if (c === '"' && metin[i + 1] === '"') { alan += '"'; i++; } else if (c === '"') t = false; else alan += c; }
    else if (c === '"') t = true;
    else if (c === ayirici) { satir.push(alan.trim()); alan = ""; }
    else if (c === "\n" || c === "\r") { if (c === "\r" && metin[i + 1] === "\n") i++; satir.push(alan.trim()); alan = ""; if (satir.some(x => x)) sonuc.push(satir); satir = []; }
    else alan += c;
  }
  satir.push(alan.trim()); if (satir.some(x => x)) sonuc.push(satir);
  return sonuc;
}
function paraCoz(s) {
  let m = String(s || "").replace(/₺|TL|tl|\s| /g, "").trim();
  const eksi = m.startsWith("-") || (m.startsWith("(") && m.endsWith(")"));
  m = m.replace(/^[-+(]+|[)]+$/g, "");
  const n = m.lastIndexOf("."), v = m.lastIndexOf(",");
  if (n >= 0 && v >= 0) m = n > v ? m.replace(/,/g, "") : m.replace(/\./g, "").replace(",", ".");
  else if (v >= 0) m = (m.match(/,/g).length > 1) ? m.replace(/,/g, "") : m.replace(",", ".");
  else if (n >= 0 && ((m.match(/\./g).length > 1) || m.length - n - 1 === 3)) m = m.replace(/\./g, "");
  const x = parseFloat(m);
  return Number.isFinite(x) ? (eksi ? -x : x) : NaN;
}
function tarihCoz(s) {
  s = String(s || "").trim().slice(0, 10);
  let m = s.match(/^(\d{1,2})[./-](\d{1,2})[./-](\d{2,4})$/);
  if (m) { let y = +m[3]; if (y < 100) y += 2000; return `${y}-${String(m[2]).padStart(2, "0")}-${String(m[1]).padStart(2, "0")}`; }
  m = s.match(/^(\d{4})-(\d{2})-(\d{2})$/);
  return m ? s : null;
}
async function sha40(metin) { const b = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(metin)); return [...new Uint8Array(b)].map(x => x.toString(16).padStart(2, "0")).join("").toUpperCase().slice(0, 40); }
async function ekstre(alan) {
  const bankalar = MALI.hesaplar.filter(h => h.aktif && h.tur === "Banka");
  alan.innerHTML = `<div class="kart" style="margin-bottom:14px"><p style="margin-top:0">Bankanızın internet şubesinden hesap hareketlerini <b>CSV / Excel (CSV)</b> olarak indirip buraya yükleyin. Daha önce aktarılmış satırlar otomatik atlanır; aktarılan kayıtlar başkan onayına düşer.</p>
    <div class="araclar" style="margin:0"><select id="ekH">${bankalar.map(h => `<option value="${h.id}">${e(h.ad)}</option>`).join("") || `<option value="">Önce banka hesabı tanımlayın</option>`}</select><button class="btn" id="ekSec">📄 CSV dosyası seç</button></div></div>
    <div id="ekEsle"></div><div class="ozet-satir" id="ekOzet"></div><div id="ekListe"></div>`;
  let ham = [], satirlar = [];
  const hazirla = async () => {
    const s = k => +$(`#ek_${k}`, alan).value;
    const [t, a, tu, b, al] = ["t", "a", "tu", "b", "al"].map(s);
    if (t < 0 || a < 0 || (tu < 0 && b < 0 && al < 0)) { $("#ekListe").innerHTML = `<div class="mesaj u">Tarih, açıklama ve tutar sütunlarını eşleştirin.</div>`; return; }
    const hesapId = $("#ekH").value, tekrar = {};
    satirlar = [];
    for (const r of ham.slice(1)) {
      const H = i => i >= 0 && i < r.length ? r[i] : "";
      const tarihV = tarihCoz(H(t)); if (!tarihV) continue;
      let tutar = tu >= 0 ? paraCoz(H(tu)) : Math.abs(paraCoz(H(al)) || 0) - Math.abs(paraCoz(H(b)) || 0);
      if (!Number.isFinite(tutar) || tutar === 0) continue;
      const aciklama = H(a).trim();
      const temel = `${hesapId}|${tarihV}|${String(tutar)}|${aciklama.toLowerCase()}`;
      tekrar[temel] = (tekrar[temel] || 0) + 1;
      const tur = tutar > 0 ? "Gelir" : "Gider", kucukA = kucuk(aciklama);
      const tahmin = TAHMIN.find(([k]) => k.some(x => kucukA.includes(x)))?.[1];
      const sec = MALI.kategoriler.filter(k => k.tur === tur && k.aktif);
      satirlar.push({ tarih: tarihV, aciklama, tutar, tur, anahtar: await sha40(`${temel}|${tekrar[temel]}`), secili: true, kategoriId: (sec.find(k => k.ad === tahmin) || sec.find(k => k.ad === (tur === "Gelir" ? "Diğer gelir" : "Diğer gider")))?.id || "" });
    }
    const g = satirlar.filter(x => x.tutar > 0).reduce((s, x) => s + x.tutar, 0), c = -satirlar.filter(x => x.tutar < 0).reduce((s, x) => s + x.tutar, 0);
    $("#ekOzet").innerHTML = `<span><b>${satirlar.length}</b> hareket okundu</span><span>Giren: <b>${tl(g)}</b></span><span>Çıkan: <b>${tl(c)}</b></span><span class="bosluk" style="flex:1"></span><button class="btn yesil kucuk" id="ekAktar">Seçilenleri aktar</button>`;
    $("#ekListe").innerHTML = `<div class="kart tablo"><table><thead><tr><th></th><th>Tarih</th><th>Açıklama</th><th class="sag">Tutar</th><th>Kalem</th></tr></thead><tbody>${satirlar.map((x, i) => `<tr><td><input type="checkbox" data-s="${i}" checked style="width:18px;height:18px;accent-color:var(--k)"></td><td>${gun(x.tarih)}</td><td>${e(x.aciklama)}</td>
      <td class="sag" style="color:${x.tutar > 0 ? "var(--gelir)" : "var(--gider)"}"><b>${tl(x.tutar)}</b></td><td><select data-k="${i}" style="padding:6px 8px">${MALI.kategoriler.filter(k => k.tur === x.tur && k.aktif).map(k => `<option value="${k.id}" ${k.id === x.kategoriId ? "selected" : ""}>${e(k.ad)}</option>`).join("")}</select></td></tr>`).join("")}</tbody></table></div>`;
    $$("[data-s]", alan).forEach(c => c.onchange = () => satirlar[+c.dataset.s].secili = c.checked);
    $$("[data-k]", alan).forEach(c => c.onchange = () => satirlar[+c.dataset.k].kategoriId = c.value);
    $("#ekAktar").onclick = async ev => {
      const sec = satirlar.filter(x => x.secili);
      if (!sec.length) return balon("Aktarılacak satır seçilmedi.");
      const h = MALI.hesaplar.find(x => x.id === $("#ekH").value);
      if (!h) return balon("Banka hesabını seçin.", "kotu");
      if (!await onayla(`${sec.length} hareket "${h.ad}" hesabına aktarılsın mı?\nDaha önce aktarılmış satırlar otomatik atlanır.`, { evet: "Aktar" })) return;
      ev.target.disabled = true;
      try {
        const c = await apiPost("/api/muhasebe/ekstre", { hesapId: h.id, satirlar: sec.map(x => ({ tarih: x.tarih, aciklama: x.aciklama, tutar: x.tutar, kategoriId: x.kategoriId || null, anahtar: x.anahtar, karsiTaraf: null })) });
        await bilgiKutusu("Aktarıldı", `${c.eklenen} hareket aktarıldı${c.atlanan ? `, ${c.atlanan} satır daha önce aktarıldığı için atlandı` : ""}.\n\nAktarılan kayıtlar başkan onayı bekliyor.`, "i");
        ekstre(alan);
      } catch (x) { balon(x.message, "kotu"); ev.target.disabled = false; }
    };
  };
  $("#ekSec").onclick = async () => {
    const d = await dosyaSec(".csv,.txt,text/csv"); if (!d) return;
    const bayt = new Uint8Array(await d.arrayBuffer());
    let metin; try { metin = new TextDecoder("utf-8", { fatal: true }).decode(bayt); } catch { metin = new TextDecoder("windows-1254").decode(bayt); }
    ham = csvAyristir(metin);
    if (ham.length < 2) return balon("Dosyada satır bulunamadı.", "kotu");
    const bas = ham.slice(0, 15).findIndex(r => r.some(h => kucuk(h).includes("tarih")));
    if (bas > 0) ham = ham.slice(bas);
    const bul = (...k) => ham[0].findIndex(h => k.some(x => kucuk(h).includes(x)));
    const tutarS = bul("tutar", "miktar");
    const sec = (id, et, d) => `<label style="margin:0"><span>${et}</span><select id="ek_${id}"><option value="-1">—</option>${ham[0].map((h, i) => `<option value="${i}" ${i === d ? "selected" : ""}>${i + 1}: ${e(h)}</option>`).join("")}</select></label>`;
    $("#ekEsle").innerHTML = `<div class="kart" style="margin-bottom:12px"><b>Sütun eşleştirme</b><div class="form-izgara" style="grid-template-columns:repeat(5,1fr);margin-top:8px">${sec("t", "Tarih", bul("tarih"))}${sec("a", "Açıklama", bul("açıklama", "aciklama", "işlem", "islem", "detay"))}${sec("tu", "Tutar (+/-)", tutarS)}${sec("b", "Borç / çıkan", tutarS >= 0 ? -1 : bul("borç", "borc", "çıkan"))}${sec("al", "Alacak / giren", tutarS >= 0 ? -1 : bul("alacak", "giren"))}</div></div>`;
    $$("#ekEsle select").forEach(s => s.onchange = hazirla);
    $("#ekH").onchange = hazirla;
    hazirla();
  };
}

async function donemRaporu(alan) {
  const y = new Date().getFullYear();
  alan.innerHTML = `<div class="araclar"><input type="date" id="rB" value="${y}-01-01"><input type="date" id="rS" value="${bugunIso()}"><button class="btn" id="rGetir">Raporu hazırla</button><span class="bosluk"></span><button class="btn ikincil kucuk" id="rYaz" disabled>🖨️ Yazdır</button></div><div id="rAlan"></div>`;
  let html = "", r = null;
  const getir = async () => {
    r = await apiGet(`/api/muhasebe/rapor?baslangic=${$("#rB").value}&bitis=${$("#rS").value}`);
    const kalem = (l, b) => `<table><thead><tr><th>${b}</th><th class="sag">Adet</th><th class="sag">Tutar</th></tr></thead><tbody>${l.map(k => `<tr><td>${e(k.kalem)}</td><td class="sag">${k.adet}</td><td class="sag">${tl(k.tutar)}</td></tr>`).join("") || `<tr><td colspan="3">—</td></tr>`}</tbody></table>`;
    html = `<p>Dönem: <b>${gun(r.baslangic)} – ${gun(r.bitis)}</b>${r.onaysizKayit ? ` · <span style="color:#B3122B">${r.onaysizKayit} kayıt henüz onaylanmadı</span>` : ""}</p>
      <table><tbody><tr><th>Toplam gelir</th><td class="sag"><b>${tl(r.toplamGelir)}</b></td></tr><tr><th>Toplam gider</th><td class="sag"><b>${tl(r.toplamGider)}</b></td></tr><tr><th>Fark</th><td class="sag"><b>${tl(r.toplamGelir - r.toplamGider)}</b></td></tr></tbody></table>
      <h2>Gelirler</h2>${kalem(r.gelirler, "Gelir kalemi")}<h2>Giderler</h2>${kalem(r.giderler, "Gider kalemi")}
      <h2>Aylara göre</h2><table><thead><tr><th>Ay</th><th class="sag">Gelir</th><th class="sag">Gider</th><th class="sag">Fark</th></tr></thead><tbody>${r.aylik.map(a => `<tr><td>${e(a.ay)}</td><td class="sag">${tl(a.gelir)}</td><td class="sag">${tl(a.gider)}</td><td class="sag">${tl(a.gelir - a.gider)}</td></tr>`).join("")}</tbody></table>
      <h2>Hesaplar</h2><table><thead><tr><th>Hesap</th><th>Tür</th><th class="sag">Dönem başı</th><th class="sag">Dönem sonu</th></tr></thead><tbody>${r.hesaplar.map(h => `<tr><td>${e(h.ad)}</td><td>${e(etiket("hesap", h.tur))}</td><td class="sag">${tl(h.acilis)}</td><td class="sag">${tl(h.kapanis)}</td></tr>`).join("")}</tbody></table>`;
    $("#rAlan").innerHTML = `<div class="kart rapor-gorunum">${html.replace(/<h2>/g, '<h3 style="margin-top:18px">').replace(/<\/h2>/g, "</h3>")}</div>`;
    $("#rYaz").disabled = false;
  };
  $("#rGetir").onclick = getir;
  $("#rYaz").onclick = () => yazdir("Gelir-gider raporu", `<h1>Gelir-Gider Raporu</h1>${html}<div class="imzalar"><div>Sayman</div><div>Şube Başkanı</div></div>`);
  await getir();
}

async function hesaplarKalemler(alan) {
  await maliTemel();
  const hc = async () => { await maliTemel(); hesaplarKalemler(alan); };
  alan.innerHTML = `<div class="iki-sutun"><div><div class="ust" style="margin-bottom:8px"><h3 style="margin:0">Hesaplar</h3><div class="sag">${Yetki.maliOnay() ? `<button class="btn kucuk" id="hYeni">＋ Hesap</button>` : ""}</div></div><div id="hL"></div></div>
    <div><div class="ust" style="margin-bottom:8px"><h3 style="margin:0">Gelir / gider kalemleri</h3><div class="sag">${Yetki.maliOnay() ? `<button class="btn kucuk" id="kYeni">＋ Kalem</button>` : ""}</div></div><div id="kL"></div></div></div>`;
  const hesapForm = h => formPenceresi({
    baslik: h ? h.ad : "Yeni hesap", deger: h || { tur: "Banka", acilisBakiyesi: 0, acilisTarihi: `${new Date().getFullYear()}-01-01`, aktif: true },
    alanlar: [{ ad: "ad", etiket: "Hesap adı", zorunlu: true, genis: true }, { ad: "tur", etiket: "Tür", tur: "secim", secenekler: Object.entries(ETIKET.hesap) }, { ad: "bankaAdi", etiket: "Banka" },
      { ad: "iban", etiket: "IBAN", genis: true }, { ad: "acilisBakiyesi", etiket: "Açılış bakiyesi (₺)", tur: "para" }, { ad: "acilisTarihi", etiket: "Açılış tarihi", tur: "tarih", zorunlu: true }, { ad: "aktif", etiket: "Aktif", tur: "onay", genis: true }],
    kaydet: async v => { v.acilisBakiyesi ??= 0; h ? await apiPut("/api/muhasebe/hesaplar/" + h.id, v) : await apiPost("/api/muhasebe/hesaplar", v); balon("Kaydedildi."); hc(); },
  });
  const kalemForm = k => formPenceresi({
    baslik: k ? k.ad : "Yeni kalem", genislik: "", deger: k || { tur: "Gider", aktif: true },
    alanlar: [{ ad: "ad", etiket: "Kalem adı", zorunlu: true, genis: true }, { ad: "tur", etiket: "Tür", tur: "secim", secenekler: [["Gelir", "Gelir"], ["Gider", "Gider"]], genis: true }, { ad: "aktif", etiket: "Aktif", tur: "onay", genis: true }],
    kaydet: async v => { k ? await apiPut("/api/muhasebe/kategoriler/" + k.id, v) : await apiPost("/api/muhasebe/kategoriler", v); balon("Kaydedildi."); hc(); },
  });
  tablo($("#hL"), { satirlar: MALI.hesaplar, tikla: Yetki.maliOnay() ? hesapForm : null, satirSinifi: h => h.aktif ? "" : "soluk", sayac: false, sutunlar: [{ b: "Hesap", d: h => `<b>${e(h.ad)}</b><span class="alt-satir">${e([h.bankaAdi, h.iban].filter(Boolean).join(" · "))}</span>` }, { b: "Tür", d: h => e(etiket("hesap", h.tur)) }, { b: "Bakiye", sag: true, d: h => tl(h.bakiye) }] });
  tablo($("#kL"), { satirlar: MALI.kategoriler, tikla: Yetki.maliOnay() ? kalemForm : null, satirSinifi: k => k.aktif ? "" : "soluk", sayac: false, sutunlar: [{ b: "Kalem", d: k => e(k.ad) }, { b: "Tür", d: k => rozet(k.tur, k.tur === "Gelir" ? "mavi" : "kirmizi") }] });
  $("#hYeni")?.addEventListener("click", () => hesapForm(null));
  $("#kYeni")?.addEventListener("click", () => kalemForm(null));
}

// ===================== Gönüllü saatleri ve teşekkür belgesi =====================
Modul.ekle({
  id: "saatler", ad: "Gönüllü saatleri", ikon: "⏱️", grup: "Mali ve raporlar", gorunur: () => !Yetki.sayman(),
  async ac(alan) {
    let yil = new Date().getFullYear(), liste = [], ara = "";
    alan.innerHTML = sayfaBasligi("Gönüllü saatleri", "Teslimat ve çağrı saatleri otomatik sayılır; diğer işleri elle ekleyin. Teşekkür belgesi QR doğrulamalıdır.", Yetki.gorevYonetim() ? `<button class="btn" id="sYeni">＋ Saat ekle</button>` : "") + `
      <div class="araclar"><select id="sY">${[0, 1, 2, 3].map(i => new Date().getFullYear() - i).map(y => `<option>${y}</option>`).join("")}</select><input type="search" id="sA" placeholder="Gönüllü ara…"><span class="bosluk"></span><button class="btn ikincil kucuk" id="sYaz">🖨️ Yazdır</button><button class="btn ikincil kucuk" id="sCsv">⬇ Excel (CSV)</button></div><div id="sListe"></div>`;
    const sut = [
      { b: "#", d: s => s.sira, yazdir: s => s.sira }, { b: "Gönüllü", d: s => `<b>${e(s.adSoyad)}</b><span class="alt-satir">${e(s.kartNo || "")}</span>`, yazdir: s => s.adSoyad },
      { b: "Teslimat", sag: true, d: s => `${s.teslimatSayisi} · ${sayi(s.teslimatSaat)} sa`, yazdir: s => `${s.teslimatSayisi} / ${sayi(s.teslimatSaat)}` },
      { b: "Çağrı", sag: true, d: s => `${s.cagriKatilim} · ${sayi(s.cagriSaat)} sa`, yazdir: s => `${s.cagriKatilim} / ${sayi(s.cagriSaat)}` },
      { b: "Diğer", sag: true, d: s => `${sayi(s.manuelSaat)} sa`, yazdir: s => sayi(s.manuelSaat) },
      { b: "Toplam", sag: true, d: s => `<b>${sayi(s.toplam)} saat</b>`, yazdir: s => sayi(s.toplam) },
      ...(Yetki.gorevYonetim() ? [{ b: "", d: s => s.toplam > 0 ? `<button class="btn ikincil kucuk" data-bl="${s.kullaniciId}">🏅 Teşekkür belgesi</button>` : "" }] : []),
    ];
    const ciz = () => { const f = liste.filter(s => icerir(s.adSoyad + " " + (s.kartNo || ""), ara)); tablo($("#sListe"), { sutunlar: sut, satirlar: f, tikla: s => saatAyrinti(s, yil, yukle), bos: "Bu yıl kayıtlı gönüllü saati yok." }); $$("[data-bl]", alan).forEach(b => b.onclick = () => belgeOlustur(b.dataset.bl, yil)); return f; };
    const yukle = async () => { liste = await apiGet("/api/gonullu-saatleri?yil=" + yil); ciz(); };
    $("#sY").onchange = ev => { yil = +ev.target.value; yukle(); };
    $("#sA").oninput = ev => { ara = ev.target.value; ciz(); };
    $("#sYaz").onclick = () => tabloYazdir(`${yil} gönüllü hizmet saatleri`, sut.filter(s => s.b), ciz());
    $("#sCsv").onclick = () => csvIndir(`gonullu-saatleri-${yil}`, sut.filter(s => s.b), ciz());
    $("#sYeni")?.addEventListener("click", async () => {
      const kisiler = await apiGet("/api/kullanicilar/saha");
      formPenceresi({
        baslik: "Gönüllü saati ekle", genislik: "", deger: { tarih: bugunIso(), saat: 2, tur: "Etkinlik" },
        ustHtml: `<div class="mesaj i">Teslimat ve çağrı saatleri zaten otomatik sayılıyor; buraya onların dışındaki işleri girin.</div>`,
        alanlar: [{ ad: "kullaniciId", etiket: "Gönüllü", tur: "secim", zorunlu: true, bosSecenek: "Seçin…", secenekler: kisiler.map(k => [k.id, k.adSoyad]), genis: true },
          { ad: "tarih", etiket: "Tarih", tur: "tarih", zorunlu: true }, { ad: "saat", etiket: "Süre (saat)", tur: "sayi", zorunlu: true },
          { ad: "tur", etiket: "Tür", tur: "secim", secenekler: ["Etkinlik", "Kan bağışı kampanyası", "Stant", "Depo düzenleme", "Ofis desteği", "Eğitim", "Afet / acil durum"], genis: true },
          { ad: "aciklama", etiket: "Ne yapıldı?", zorunlu: true, genis: true }],
        kaydet: async v => { if (!(v.saat > 0 && v.saat <= 24)) throw new Error("Süre 0 ile 24 saat arasında olmalı."); await apiPost("/api/gonullu-saatleri", v); balon("Eklendi."); yukle(); },
      });
    });
    await yukle();
  },
});
async function saatAyrinti(s, yil, sonra) {
  const l = await apiGet(`/api/gonullu-saatleri/${s.kullaniciId}?yil=${yil}`);
  const p = pencere(`<h3>${e(s.adSoyad)} · ${yil} · ${sayi(s.toplam)} saat</h3><div id="sa"></div><div class="alt" style="margin-top:12px">${Yetki.gorevYonetim() && s.toplam > 0 ? `<button class="btn ikincil" data-b>🏅 Teşekkür belgesi</button>` : ""}<button class="btn" data-k>Kapat</button></div>`, { genislik: "genis" });
  tablo($("#sa", p), {
    satirlar: l, bos: "Kayıt yok.", sutunlar: [{ b: "Tarih", d: x => kisaTarih(x.tarih) }, { b: "Tür", d: x => e(x.tur) + (x.otomatik ? `<span class="alt-satir">otomatik</span>` : "") }, { b: "Açıklama", d: x => e(x.aciklama) },
      { b: "Saat", sag: true, d: x => sayi(x.saat) }, { b: "", d: x => x.manuelId && Yetki.gorevYonetim() ? `<button class="btn ikincil kucuk" data-sil="${x.manuelId}">Sil</button>` : "" }],
  });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-b]", p)?.addEventListener("click", () => belgeOlustur(s.kullaniciId, yil));
  $$("[data-sil]", p).forEach(b => b.onclick = async () => { if (!await onayla("Bu saat kaydı silinecek.")) return; try { await apiDel("/api/gonullu-saatleri/" + b.dataset.sil); p.kapat(); balon("Silindi."); sonra?.(); } catch (x) { balon(x.message, "kotu"); } });
}
async function belgeOlustur(kisi, yil) {
  let b;
  try { b = await apiPost("/api/belgeler", { kullaniciId: kisi, yil }); } catch (x) { return balon(x.message, "kotu"); }
  const ayr = [];
  if (b.teslimatSayisi > 0) ayr.push(`${b.teslimatSayisi} yardım teslimatı`);
  if (b.cagriKatilim > 0) ayr.push(`${b.cagriKatilim} kan bağışı / afet çağrısına katılım`);
  const metin = `${b.yil} yılında Türk Kızılay Adana Çukurova Şubesi bünyesinde ${b.saat > 0 ? sayi(b.saat, 1) + " saat " : ""}gönüllü hizmet vererek${ayr.length ? ` (${ayr.join(", ")})` : ""} insanlığa umut, ihtiyaç sahiplerine destek oldunuz. Özverili katkılarınız için şubemiz adına içtenlikle teşekkür ederiz. İyi ki varsınız.`;
  const w = window.open("", "_blank");
  if (!w) return balon("Açılır pencere engellendi.", "kotu");
  w.document.write(`<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><title>Teşekkür belgesi · ${e(b.adSoyad)}</title><style>
    @page{size:A4 landscape;margin:0}body{margin:0;font-family:Georgia,"Times New Roman",serif;color:#1F1A1B}
    .s{width:297mm;height:210mm;box-sizing:border-box;padding:14mm;position:relative}.c{border:3px solid #B3122B;outline:1px solid #B3122B;outline-offset:-9px;height:100%;box-sizing:border-box;padding:12mm 18mm;text-align:center;position:relative}
    img.l{height:70px}h2{font:600 15pt "Segoe UI",sans-serif;color:#6E6466;margin:6px 0 0}h1{font-size:40pt;color:#B3122B;margin:16px 0 8px;letter-spacing:2px}
    .ad{font-size:30pt;font-weight:700;margin:2px 0 14px}.m{font-size:15pt;line-height:1.6;max-width:820px;margin:0 auto}
    .alt{position:absolute;left:18mm;right:18mm;bottom:12mm;display:flex;justify-content:space-between;align-items:flex-end;font-family:"Segoe UI",sans-serif}
    .kod{text-align:left;font-size:10pt;color:#6E6466}.kod b{color:#B3122B;font-size:11.5pt}.im{text-align:center;min-width:240px}.im b{font-size:14pt}
  </style></head><body><div class="s"><div class="c"><img class="l" src="${location.origin}/logo.png"><h2>Adana Çukurova Şubesi</h2><h1>TEŞEKKÜR BELGESİ</h1>
  <div style="font-size:15pt;color:#6E6466">Sayın</div><div class="ad">${e(b.adSoyad)}</div><p class="m">${e(metin)}</p>
  <div class="alt"><div class="kod"><b>Adana, ${new Date(b.olusturmaTarihi).toLocaleDateString("tr-TR")}</b><br>Belge kodu: <b>${e(b.kod)}</b><br>Doğrulama: ${e(String(b.dogrulamaAdresi).replace("https://", ""))}</div>
  <div class="im"><b>${e(b.baskan)}</b><br>Şube Başkanı</div></div></div></div><script>window.onload=()=>setTimeout(()=>print(),300)<\/script></body></html>`);
  w.document.close();
}

// ===================== Faaliyet raporu =====================
Modul.ekle({
  id: "faaliyet", ad: "Faaliyet raporu", ikon: "📊", grup: "Mali ve raporlar", gorunur: Yetki.muhasebe,
  async ac(alan) {
    const y = new Date().getFullYear();
    alan.innerHTML = sayfaBasligi("Yıllık faaliyet raporu", "Genel kurul ve genel merkez için tek sayfada şubenin bir yılı") + `
      <div class="araclar"><input type="date" id="fB" value="${y}-01-01"><input type="date" id="fS" value="${bugunIso()}"><button class="btn" id="fG">Raporu hazırla</button><span class="bosluk"></span><button class="btn ikincil kucuk" id="fY" disabled>🖨️ Yazdır</button></div><div id="fA"></div>`;
    let html = "";
    const getir = async () => {
      const r = await apiGet(`/api/faaliyet-raporu?baslangic=${$("#fB").value}&bitis=${$("#fS").value}`);
      const g = r.gonullu, s = r.saha, d = r.depo, c = r.cagri, m = r.mali, k = r.kurumsal || {};
      const sat = (a, b) => `<tr><th>${e(a)}</th><td class="sag"><b>${b}</b></td></tr>`;
      html = `<p>Dönem: <b>${gun(r.baslangic)} – ${gun(r.bitis)}</b></p>
        <h2>Gönüllülük</h2><table>${sat("Aktif saha gönüllüsü", sayi(g.aktifSaha))}${sat("Yeni katılan gönüllü", sayi(g.yeni))}${sat("Gönüllü başvurusu / onaylanan", `${sayi(g.basvuru)} / ${sayi(g.basvuruOnay)}`)}${sat("Toplam gönüllü hizmet saati", sayi(g.toplamSaat, 1))}${sat("Hizmet veren gönüllü", sayi(g.hizmetVeren))}</table>
        ${(g.enEmektar || []).length ? `<h2>En emektar gönüllülerimiz</h2><table><thead><tr><th>Gönüllü</th><th class="sag">Teslimat</th><th class="sag">Çağrı</th><th class="sag">Saat</th></tr></thead><tbody>${g.enEmektar.map(x => `<tr><td>${e(x.adSoyad)}</td><td class="sag">${x.teslimatSayisi}</td><td class="sag">${x.cagriKatilim}</td><td class="sag">${sayi(x.toplam, 1)}</td></tr>`).join("")}</tbody></table>` : ""}
        <h2>Saha ve yardım</h2><table>${sat("Belgeli yardım teslimatı", sayi(s.teslimat))}${sat("Ulaşılan hane", sayi(s.hane))}${sat("Ulaşılan kişi", sayi(s.kisi))}</table>
        ${(s.dagitilan || []).length ? `<table style="margin-top:8px"><thead><tr><th>Dağıtılan malzeme</th><th class="sag">Miktar</th></tr></thead><tbody>${s.dagitilan.map(x => `<tr><td>${e(x.ad)}</td><td class="sag">${sayi(x.miktar)} ${e(x.birim)}</td></tr>`).join("")}</tbody></table>` : ""}
        <h2>Depo ve ayni bağış</h2><table>${sat("Stok girişi / çıkışı / sayım", `${sayi(d.giris)} / ${sayi(d.cikis)} / ${sayi(d.sayim)}`)}${sat("Ayni bağış", sayi(d.ayniBagis))}${sat("Yeni bağışçı", sayi(d.yeniBagisci))}</table>
        <h2>Kan bağışı ve afet</h2><table>${sat("Kan bağışı çağrısı", sayi(c.kan))}${sat("Afet / acil çağrı", sayi(c.afet))}${sat("“Geliyorum” yanıtı", sayi(c.geliyorum))}${sat("Yerinde katılım", sayi(c.vardim))}</table>
        <h2>Mali özet</h2><table>${sat("Toplam gelir", tl(m.gelir))}${sat("Toplam gider", tl(m.gider))}${sat("Bağış makbuzu", `${sayi(m.makbuzAdet)} adet · ${tl(m.makbuzToplam)}`)}${sat("Üye aidatı", tl(m.aidat))}</table>
        <h2>Kurumsal</h2><table>${sat("Toplantı", sayi(k.toplanti) + ((k.toplantiTurleri || []).length ? ` (${k.toplantiTurleri.map(t => `${etiket("toplanti", t.tur)}: ${t.adet}`).join(", ")})` : ""))}${sat("Resmî yazı", sayi(k.resmiYazi))}${sat("Gelen / giden evrak", `${sayi(k.gelenEvrak)} / ${sayi(k.gidenEvrak)}`)}</table>
        ${(r.aylar || []).length ? `<h2>Aylara göre</h2><table><thead><tr><th>Ay</th><th class="sag">Teslimat</th><th class="sag">Gelir</th><th class="sag">Gider</th></tr></thead><tbody>${r.aylar.map(a => `<tr><td>${e(a.etiket)}</td><td class="sag">${a.teslimat}</td><td class="sag">${tl(a.gelir)}</td><td class="sag">${tl(a.gider)}</td></tr>`).join("")}</tbody></table>` : ""}`;
      $("#fA").innerHTML = `<div class="kart">${html.replace(/<h2>/g, '<h3 style="margin-top:18px">').replace(/<\/h2>/g, "</h3>")}</div>`;
      $("#fY").disabled = false;
    };
    $("#fG").onclick = getir;
    $("#fY").onclick = () => yazdir("Faaliyet raporu", `<h1>Faaliyet Raporu</h1>${html}<div class="imzalar"><div>Şube Sekreteri</div><div>Şube Başkanı</div></div>`);
    await getir();
  },
});

// ===================== Şeffaflık raporu (aylık) =====================
Modul.ekle({
  id: "seffaflik", ad: "Şeffaflık raporu", ikon: "🔎", grup: "Mali ve raporlar",
  async ac(alan) {
    const n = new Date();
    alan.innerHTML = sayfaBasligi("Aylık şeffaflık raporu", "Bağışçılar ve kamuoyu için: bu ay kimlere, ne ulaştı") + `
      <div class="araclar"><input type="month" id="sfAy" value="${n.getFullYear()}-${String(n.getMonth() + 1).padStart(2, "0")}"><span class="bosluk"></span><button class="btn ikincil kucuk" id="sfY">🖨️ Yazdır</button></div><div id="sfA"></div>`;
    let html = "";
    const getir = async () => {
      const [y, a] = $("#sfAy").value.split("-").map(Number);
      const r = await apiGet(`/api/raporlar/aylik?yil=${y}&ay=${a}`);
      html = `<p>Dönem: <b>${e(r.donem)}</b></p>
        <div class="tiles">${tile("Belgeli teslimat", r.teslimatSayisi, "imzalı, fotoğraflı")}${tile("Ulaşılan hane", r.haneSayisi, `${sayi(r.ulasilanKisi)} kişi`)}${tile("Görev alan personel", r.gorevAlanPersonel, `${sayi(r.sahaSaati, 1)} saha saati`)}${tile("Aktif gönüllü", r.aktifGonullu, `bu ay +${r.yeniGonullu}`)}${tile("Ayni bağış girişi", r.bagisGirisSayisi, `${r.bagisciSayisi} bağışçı`)}${tile("Kan / afet çağrısı", r.kanCagrisi + r.afetCagrisi, `${r.cagriyaGelen} gönüllü geldi`)}</div>
        <div class="iki-sutun"><div><h3>Dağıtılan malzeme</h3><table><thead><tr><th>Ürün</th><th class="sag">Miktar</th></tr></thead><tbody>${r.urunler.map(u => `<tr><td>${e(u.ad)}</td><td class="sag">${sayi(u.miktar)} ${e(u.birim)}</td></tr>`).join("") || `<tr><td colspan="2">—</td></tr>`}</tbody></table></div>
        <div><h3>Mahallelere göre</h3><table><thead><tr><th>Mahalle</th><th class="sag">Hane</th></tr></thead><tbody>${r.mahalleler.map(m => `<tr><td>${e(m.mahalle)}</td><td class="sag">${m.haneSayisi}</td></tr>`).join("") || `<tr><td colspan="2">—</td></tr>`}</tbody></table></div></div>
        <p style="color:var(--s);font-size:13px">Ortalama teslim süresi: ${sayi(r.ortalamaTeslimSaat, 1)} saat. Kişisel veri içermez.</p>`;
      $("#sfA").innerHTML = `<div class="kart">${html}</div>`;
    };
    $("#sfAy").onchange = getir;
    $("#sfY").onclick = () => yazdir("Aylık şeffaflık raporu", `<h1>Aylık Şeffaflık Raporu</h1>${html.replace(/<div class="tiles">/, '<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:8px;margin-bottom:12px">').replace(/class="tile[^"]*"/g, 'style="border:1px solid #E6E0DE;border-radius:8px;padding:8px"').replace(/class="d"/g, 'style="font-size:18pt;font-weight:800"').replace(/class="iki-sutun"/, 'style="display:grid;grid-template-columns:1fr 1fr;gap:16px"')}`);
    await getir();
  },
});

// ===================== Denetim izi =====================
Modul.ekle({
  id: "denetim", ad: "Denetim izi", ikon: "🛡️", grup: "Yönetim", gorunur: Yetki.yonetici,
  async ac(alan) {
    const sec = await apiGet("/api/islem-kayitlari/secenekler");
    const f = { baslangic: isoGun(new Date(Date.now() - 30 * 864e5)), bitis: bugunIso(), kullaniciId: "", varlik: "", ara: "", sayfa: 1 };
    alan.innerHTML = sayfaBasligi("Denetim izi", "Sistemde kim, ne zaman, ne yaptı · kayıtlar değiştirilemez") + `
      <div class="araclar"><input type="date" id="dB" value="${f.baslangic}"><input type="date" id="dS" value="${f.bitis}">
      <select id="dK"><option value="">Tüm kişiler</option>${sec.kullanicilar.map(k => `<option value="${k.id}">${e(k.adSoyad)}</option>`).join("")}</select>
      <select id="dV"><option value="">Tüm modüller</option>${sec.varliklar.map(v => `<option>${e(v)}</option>`).join("")}</select><input type="search" id="dA" placeholder="İşlem, ayrıntı, IP…">
      <span class="bosluk"></span><button class="btn ikincil kucuk" id="dY">🖨️ Yazdır</button></div><div id="dL"></div><div class="araclar" id="dSayfa" style="justify-content:center;margin-top:12px"></div>`;
    let son = null;
    const sut = [{ b: "Zaman", d: x => tarih(x.tarih), yazdir: x => tarih(x.tarih) }, { b: "Kişi", d: x => e(x.kullanici || "—"), yazdir: x => x.kullanici || "" },
      { b: "İşlem", d: x => `<b>${e(x.islem)}</b><span class="alt-satir">${e(x.varlik)}</span>`, yazdir: x => `${x.islem} · ${x.varlik}` }, { b: "Ayrıntı", d: x => e(x.detay || ""), yazdir: x => x.detay || "" },
      { b: "IP", d: x => `<small>${e(x.ipAdresi || "")}</small>`, yazdir: x => x.ipAdresi || "" }];
    const yukle = async () => {
      const q = Object.entries(f).filter(([, v]) => v !== "").map(([k, v]) => `${k}=${encodeURIComponent(v)}`).join("&");
      son = await apiGet("/api/islem-kayitlari?" + q);
      tablo($("#dL"), { sutunlar: sut, satirlar: son.kayitlar, sayac: false, bos: "Kayıt yok." });
      const toplamSayfa = Math.max(1, Math.ceil(son.toplam / 500));
      $("#dSayfa").innerHTML = `<button class="btn ikincil kucuk" id="dOnc" ${f.sayfa <= 1 ? "disabled" : ""}>‹ Önceki</button><span class="not">Sayfa ${f.sayfa} / ${toplamSayfa} · ${sayi(son.toplam)} kayıt</span><button class="btn ikincil kucuk" id="dSon" ${f.sayfa >= toplamSayfa ? "disabled" : ""}>Sonraki ›</button>`;
      $("#dOnc").onclick = () => { f.sayfa--; yukle(); }; $("#dSon").onclick = () => { f.sayfa++; yukle(); };
    };
    let zaman;
    [["dB", "baslangic"], ["dS", "bitis"], ["dK", "kullaniciId"], ["dV", "varlik"]].forEach(([i, k]) => $("#" + i).onchange = ev => { f[k] = ev.target.value; f.sayfa = 1; yukle(); });
    $("#dA").oninput = ev => { f.ara = ev.target.value.trim(); f.sayfa = 1; clearTimeout(zaman); zaman = setTimeout(yukle, 350); };
    $("#dY").onclick = () => tabloYazdir("Denetim izi", sut, son?.kayitlar || []);
    await yukle();
  },
});
