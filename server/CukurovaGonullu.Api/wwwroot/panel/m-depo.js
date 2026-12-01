"use strict";
/* Depo: malzeme listesi ve Logo Tiger düzeninde stok kartı (ekstre, yürüyen bakiye, barkod etiketi, kısayollar). Ay Yazılım */

let DEPO_SIRA = [];          // listedeki sıra (önceki / sonraki için)
let DEPO_KART = null;        // açık kartın kısayolları

async function depoAc(alan, [id]) {
  if (id) return stokKarti(alan, id);
  DEPO_KART = null;
  let liste = [], ara = "", kritik = false, grup = "";
  const yaz = Yetki.depo();
  alan.innerHTML = sayfaBasligi("Depo · malzeme listesi", "Karta girmek için satıra tıklayın · F2 giriş, F3 çıkış, F4 sayım kartın içinde çalışır", yaz ? `<button class="btn" id="uYeni">＋ Yeni malzeme</button>` : "") + `
    <div class="araclar"><input type="search" id="uAra" placeholder="Kod, ad veya barkod…"><select id="uGrup"><option value="">Tüm gruplar</option></select>
    <label class="kutu"><input type="checkbox" id="uKritik">Kritik / SKT yaklaşan</label><span class="bosluk"></span>
    <button class="btn ikincil kucuk" id="uEt">🏷️ Toplu etiket</button><button class="btn ikincil kucuk" id="uYaz">🖨️ Stok listesi</button><button class="btn ikincil kucuk" id="uCsv">⬇ Excel (CSV)</button></div>
    <div class="ozet-satir" id="uOzet"></div><div id="uListe" class="tiger-liste"></div>`;
  const skt = u => u.sonKullanmaTarihi ? Math.ceil((new Date(u.sonKullanmaTarihi + "T00:00:00") - new Date()) / 864e5) : null;
  const kritikMi = u => u.kritikSeviye > 0 && u.stokMiktari <= u.kritikSeviye;
  const sut = [
    { b: "Kod", d: u => `<b>${e(u.kod || "—")}</b>`, yazdir: u => u.kod || "" },
    { b: "Malzeme", d: u => `${e(u.ad)}${u.barkod ? `<span class="alt-satir">${e(u.barkod)}</span>` : ""}`, yazdir: u => u.ad },
    { b: "Grup", d: u => e(u.grupKodu || ""), yazdir: u => u.grupKodu || "" },
    { b: "Raf", d: u => e(u.rafKonum || ""), yazdir: u => u.rafKonum || "" },
    { b: "Fiili stok", sag: true, d: u => `<b class="${kritikMi(u) ? "tg-kir" : ""}">${sayi(u.stokMiktari)}</b> ${e(u.birim)}`, yazdir: u => `${sayi(u.stokMiktari)} ${u.birim}` },
    { b: "Kritik", sag: true, d: u => u.kritikSeviye ? sayi(u.kritikSeviye) : "", yazdir: u => sayi(u.kritikSeviye) },
    { b: "Birim değer", sag: true, d: u => u.birimDeger != null ? tl(u.birimDeger) : "", yazdir: u => u.birimDeger != null ? sayi(u.birimDeger) : "" },
    { b: "Stok değeri", sag: true, d: u => u.birimDeger != null ? tl(u.birimDeger * u.stokMiktari) : "", yazdir: u => u.birimDeger != null ? sayi(u.birimDeger * u.stokMiktari) : "" },
    { b: "SKT", d: u => { const g = skt(u); return u.sonKullanmaTarihi ? `${gun(u.sonKullanmaTarihi)} ${g < 0 ? rozet("geçti", "kirmizi") : g <= 30 ? rozet(g + " gün", "sari") : ""}` : ""; }, yazdir: u => gun(u.sonKullanmaTarihi) },
    { b: "Durum", d: u => kritikMi(u) ? rozet("Kritik", "kirmizi") : rozet("Yeterli", "yesil"), yazdir: u => kritikMi(u) ? "Kritik" : "" },
  ];
  const ciz = () => {
    const f = liste.filter(u => icerir([u.kod, u.ad, u.barkod, u.grupKodu].join(" "), ara) && (!grup || u.grupKodu === grup)
      && (!kritik || kritikMi(u) || (skt(u) !== null && skt(u) <= 30)));
    DEPO_SIRA = f.map(u => u.id);
    const deger = f.reduce((a, u) => a + (u.birimDeger || 0) * u.stokMiktari, 0);
    $("#uOzet").innerHTML = `<span><b>${f.length}</b> malzeme</span><span>Kritik: <b>${f.filter(kritikMi).length}</b></span>${deger ? `<span>Toplam stok değeri: <b>${tl(deger)}</b></span>` : ""}`;
    tablo($("#uListe"), { sutunlar: sut, satirlar: f, tikla: u => git("depo/" + u.id), sayac: false });
    return f;
  };
  liste = await apiGet("/api/urunler");
  [...new Set(liste.map(u => u.grupKodu).filter(Boolean))].sort().forEach(g => $("#uGrup").insertAdjacentHTML("beforeend", `<option>${e(g)}</option>`));
  $("#uAra").oninput = ev => { ara = ev.target.value; ciz(); };
  $("#uGrup").onchange = ev => { grup = ev.target.value; ciz(); };
  $("#uKritik").onchange = ev => { kritik = ev.target.checked; ciz(); };
  $("#uYaz").onclick = () => tabloYazdir("Depo stok listesi", sut, ciz(), { yatay: true });
  $("#uEt").onclick = () => {
    const l = ciz().filter(u => u.barkod);
    if (!l.length) return balon("Listede barkodlu malzeme yok.", "kotu");
    etiketPenceresi(l.map(u => ({ u, adet: 1 })), { baslik: `Toplu etiket · ${l.length} malzeme (listedeki filtreye göre)` });
  };
  $("#uCsv").onclick = () => csvIndir("depo-stok-listesi", sut, ciz());
  $("#uYeni")?.addEventListener("click", () => yeniMalzeme());
  ciz();
  $("#uAra").focus();
}

/* Yeni malzeme: barkod boşsa otomatik EAN-13 üretilir, kaydedince etiket penceresi açılır */
async function yeniMalzeme() {
  const s = await formPenceresi({
    baslik: "Yeni malzeme", deger: { birim: "adet", kritikSeviye: 0, aktif: true, otoBarkod: true, etiket: true },
    alanlar: [
      { ad: "ad", etiket: "Malzeme adı", zorunlu: true, genis: true },
      { ad: "birim", etiket: "Birim", tur: "secim", secenekler: ["adet", "paket", "koli", "kg", "litre", "çift", "takım"] },
      { ad: "grupKodu", etiket: "Grup kodu", yerTutucu: "GIDA, GİYİM, HİJYEN…" },
      { ad: "barkod", etiket: "Barkod (ürünün kendi barkodu varsa okutun)", ipucu: "Boş bırakırsanız sistem numara üretir" },
      { ad: "rafKonum", etiket: "Raf / konum" },
      { ad: "kritikSeviye", etiket: "Kritik seviye", tur: "sayi" }, { ad: "birimDeger", etiket: "Birim değer (₺)", tur: "para" },
      { ad: "sonKullanmaTarihi", etiket: "Son kullanma", tur: "tarih" }, { ad: "ilkStok", etiket: "Açılış stoku (isteğe bağlı)", tur: "sayi" },
      { ad: "otoBarkod", etiket: "Barkod boşsa otomatik üret", tur: "onay" }, { ad: "etiket", etiket: "Kaydedince etiket bas", tur: "onay" },
    ],
    kaydet: async v => {
      let son;
      for (let deneme = 0; deneme < 3; deneme++) {
        const barkod = v.barkod || (v.otoBarkod ? ean13Uret() : null);
        try {
          son = await apiPost("/api/urunler", { ad: v.ad, birim: v.birim, barkod, kritikSeviye: v.kritikSeviye || 0, sonKullanmaTarihi: v.sonKullanmaTarihi, aktif: true,
            grupKodu: v.grupKodu, rafKonum: v.rafKonum, birimDeger: Number.isNaN(v.birimDeger) ? null : v.birimDeger, ayrintili: true });
          break;
        } catch (x) { if (v.barkod || !/barkod/i.test(x.message)) throw x; }
      }
      if (v.ilkStok > 0) son = await apiPost(`/api/urunler/${son.id}/hareket`, { tip: "Giris", miktar: v.ilkStok, aciklama: "Açılış stoku" });
      return { u: son, etiket: v.etiket };
    },
  });
  if (!s?.u) return;
  balon(`${s.u.kod} · ${s.u.ad} eklendi.`);
  DEPO_SIRA.push(s.u.id);
  git("depo/" + s.u.id);
  if (s.etiket && s.u.barkod) setTimeout(() => etiketPenceresi([{ u: s.u, adet: Math.max(1, Math.round(s.u.stokMiktari)) || 1 }]), 500);
}

const KART_ALANLARI = [
  ["kod", "Malzeme kodu"], ["barkod", "Barkod"], ["ad", "Açıklama", "uzun"], ["grupKodu", "Grup kodu"], ["birim", "Ana birim", "birim"],
  ["rafKonum", "Raf / konum"], ["birimDeger", "Birim değer (₺)", "para"], ["kritikSeviye", "Kritik seviye", "sayi"], ["azamiSeviye", "Azami seviye", "sayi"],
  ["sonKullanmaTarihi", "Son kullanma", "tarih"], ["aktif", "Durum", "durum"], ["aciklama2", "Açıklama 2", "uzun"],
];

async function stokKarti(alan, id) {
  const bugun = new Date(), donemBas = isoGun(new Date(bugun.getFullYear(), bugun.getMonth() - 1, 1));
  let donem = { bas: donemBas, bit: bugunIso() }, sekme = "ekstre", k;
  const yaz = Yetki.depo();
  const yukle = async () => { k = await apiGet(`/api/urunler/${id}/kart?baslangic=${donem.bas}&bitis=${donem.bit}`); ciz(); };
  const deger = (u, ad) => ad === "birimDeger" ? (u[ad] != null ? String(u[ad]).replace(".", ",") : "") : ad === "kritikSeviye" || ad === "azamiSeviye" ? sayi(u[ad]) : (u[ad] ?? "");
  const ciz = () => {
    const u = k.urun, o = k.ozet, kritikMi = u.kritikSeviye > 0 && u.stokMiktari <= u.kritikSeviye;
    const oran = u.azamiSeviye > 0 ? Math.min(100, u.stokMiktari / u.azamiSeviye * 100) : u.kritikSeviye > 0 ? Math.min(100, u.stokMiktari / (u.kritikSeviye * 3) * 100) : 100;
    const sira = DEPO_SIRA.indexOf(id);
    alan.innerHTML = `<div class="tg-pencere">
      <div class="tg-bas">🏬 Malzeme (Stok) Kartı — ${e(u.kod || "")} · ${e(u.ad)}<span>${u.aktif ? "Ana depo" : "PASİF"}</span><a href="#/depo" class="tg-kapat" title="Listeye dön">✕</a></div>
      <div class="tg-arac">
        ${yaz ? `<button data-a="kaydet"><i>💾</i>Kaydet</button><button data-a="yeni"><i>➕</i>Yeni</button><span class="ay"></span>
        <button data-a="Giris"><i>📥</i>Giriş fişi<kbd>F2</kbd></button><button data-a="Cikis"><i>📤</i>Çıkış fişi<kbd>F3</kbd></button><button data-a="Sayim"><i>🧮</i>Sayım<kbd>F4</kbd></button><span class="ay"></span>` : ""}
        <button data-a="etiket"><i>🏷️</i>Barkod etiketi</button><button data-a="yazdir"><i>🖨️</i>Ekstre yazdır<kbd>F9</kbd></button><button data-a="excel"><i>⬇️</i>Excel</button><span class="ay"></span>
        <button data-a="onceki" ${sira > 0 ? "" : "disabled"}><i>◀</i>Önceki</button><button data-a="sonraki" ${sira >= 0 && sira < DEPO_SIRA.length - 1 ? "" : "disabled"}><i>▶</i>Sonraki</button><button data-a="liste"><i>📋</i>Liste</button>
      </div>
      <div class="tg-ust">
        <div class="tg-kutu"><h4>Genel bilgiler</h4><form class="tg-form" id="tgForm">${KART_ALANLARI.map(([ad, et, tip]) => `<label>${e(et)}</label>${
          tip === "durum" ? `<select name="aktif" ${yaz ? "" : "disabled"}><option value="1" ${u.aktif ? "selected" : ""}>Aktif</option><option value="0" ${u.aktif ? "" : "selected"}>Pasif</option></select>`
          : tip === "birim" ? `<select name="birim" ${yaz ? "" : "disabled"}>${["adet", "paket", "koli", "kg", "litre", "çift", "takım"].map(b => `<option ${b === u.birim ? "selected" : ""}>${b}</option>`).join("")}</select>`
          : `<input name="${ad}" class="${tip === "uzun" ? "uzun" : ""}" type="${tip === "tarih" ? "date" : "text"}" value="${e(deger(u, ad))}" ${yaz ? "" : "readonly"} ${tip === "sayi" || tip === "para" ? 'inputmode="decimal"' : ""}>`}`).join("")}</form></div>
        <div class="tg-kutu"><h4>Stok durumu</h4><div class="tg-dur">
          <div class="tg-buyuk"><b class="${kritikMi ? "tg-kir" : "tg-yes"}">${sayi(u.stokMiktari)} ${e(u.birim)}</b><span>fiili stok${kritikMi ? " · ⚠️ kritik seviyenin altında" : ""}</span></div>
          <div class="tg-cubuk"><i style="width:${oran}%;background:${kritikMi ? "linear-gradient(90deg,#E04A5F,#B3122B)" : "linear-gradient(90deg,#4FBF7E,#1E7B45)"}"></i></div>
          <div class="tg-sat"><span>Toplam giriş</span><b class="tg-yes">+ ${sayi(o.toplamGiris)}</b></div>
          <div class="tg-sat"><span>Toplam çıkış</span><b class="tg-kir">− ${sayi(o.toplamCikis)}</b></div>
          <div class="tg-sat"><span>Bu ay dağıtılan</span><b>${sayi(o.buAyDagitilan)} ${e(u.birim)} · ${o.buAyHane} hane</b></div>
          <div class="tg-sat"><span>Son sayım</span><b>${o.sonSayim ? `${gun(isoGun(new Date(o.sonSayim.tarih)))} (fark: ${o.sonSayim.fark > 0 ? "+" : ""}${sayi(o.sonSayim.fark)})` : "—"}</b></div>
          <div class="tg-sat"><span>Stok değeri</span><b>${o.stokDegeri != null ? tl(o.stokDegeri) : "birim değer girilmedi"}</b></div>
          <div class="tg-sat"><span>Tahmini bitiş</span><b>${o.tahminiBitisGun != null ? `~${o.tahminiBitisGun} gün` : "—"}</b></div>
        </div></div>
      </div>
      <div class="tg-sekme">${[["ekstre", "Malzeme ekstresi"], ["bagisci", "Bağışçılara göre"], ["hane", "Dağıtılan haneler"], ["barkod", "Barkod / etiket"]].map(([s, a]) => `<span data-s="${s}" class="${s === sekme ? "s" : ""}">${a}</span>`).join("")}
        ${sekme === "ekstre" ? `<div class="tg-donem"><input type="date" id="dB" value="${donem.bas}"> – <input type="date" id="dS" value="${donem.bit}"></div>` : ""}</div>
      <div class="tg-grid" id="tgGrid"></div>
      <div class="tg-alt"><span>Kayıt ${sira >= 0 ? sira + 1 : "–"} / ${DEPO_SIRA.length || "–"} · ${o.hareketSayisi} hareket${yaz ? " · F2: Giriş · F3: Çıkış · F4: Sayım" : ""} · F9: Yazdır</span><span>Barkod: ${e(u.barkod || "—")}</span></div>
    </div>`;
    sekmeCiz();
    $$(".tg-sekme [data-s]", alan).forEach(x => x.onclick = () => { sekme = x.dataset.s; ciz(); });
    $("#dB")?.addEventListener("change", ev => { donem.bas = ev.target.value; yukle(); });
    $("#dS")?.addEventListener("change", ev => { donem.bit = ev.target.value; yukle(); });
    $$(".tg-arac [data-a]", alan).forEach(b => b.onclick = () => islem(b.dataset.a));
  };
  const ekstreSut = [
    { b: "Tarih", d: x => tarih(x.tarih), yazdir: x => tarih(x.tarih) },
    { b: "Fiş türü", d: x => `<span class="tg-fis ${x.tip}">${e(etiket("stok", x.tip))}</span>`, yazdir: x => etiket("stok", x.tip) },
    { b: "Fiş no", d: x => x.gorevId ? `<a href="#/gorevler/${x.gorevId}">${e(x.fisNo || "")}</a>` : e(x.fisNo || ""), yazdir: x => x.fisNo || "" },
    { b: "Açıklama / cari", d: x => e(x.aciklama || ""), yazdir: x => x.aciklama || "" },
    { b: "Giriş", sag: true, d: x => x.giris != null ? `<b class="tg-yes">${sayi(x.giris)}</b>` : "", yazdir: x => x.giris != null ? sayi(x.giris) : "" },
    { b: "Çıkış", sag: true, d: x => x.cikis != null ? `<b class="tg-kir">${sayi(x.cikis)}</b>` : "", yazdir: x => x.cikis != null ? sayi(x.cikis) : "" },
    { b: "Kalan", sag: true, d: x => `<b>${sayi(x.kalan)}</b>`, yazdir: x => sayi(x.kalan) },
    { b: "Kullanıcı", d: x => e(x.kullanici || ""), yazdir: x => x.kullanici || "" },
  ];
  const sekmeCiz = () => {
    const g = $("#tgGrid", alan), u = k.urun;
    if (sekme === "ekstre") {
      if (!k.ekstre.length) { g.innerHTML = `<div class="bos">Bu dönemde hareket yok.</div>`; return; }
      g.innerHTML = `<table><thead><tr>${ekstreSut.map(s => `<th class="${s.sag ? "sag" : ""}">${s.b}</th>`).join("")}</tr></thead><tbody>${k.ekstre.map(x => `<tr>${ekstreSut.map(s => `<td class="${s.sag ? "sag" : ""}">${s.d(x)}</td>`).join("")}</tr>`).join("")}</tbody>
        <tfoot><tr><td colspan="4">Dönem toplamı (${gun(donem.bas)} – ${gun(donem.bit)})</td><td class="sag tg-yes">${sayi(k.donemGiris)}</td><td class="sag tg-kir">${sayi(k.donemCikis)}</td><td class="sag">${sayi(u.stokMiktari)}</td><td></td></tr></tfoot></table>`;
      $$("tbody tr", g).forEach(tr => tr.onclick = () => { $$("tbody tr", g).forEach(x => x.classList.remove("sec")); tr.classList.add("sec"); });
    } else if (sekme === "bagisci") {
      g.innerHTML = k.bagiscilar.length ? `<table><thead><tr><th>Bağışçı</th><th class="sag">Giriş sayısı</th><th class="sag">Toplam</th><th>Son bağış</th></tr></thead><tbody>${k.bagiscilar.map(b => `<tr><td>${e(b.ad)}</td><td class="sag">${b.adet}</td><td class="sag"><b>${sayi(b.toplam)} ${e(u.birim)}</b></td><td>${gun(isoGun(new Date(b.son)))}</td></tr>`).join("")}</tbody></table>` : `<div class="bos">Bu malzeme için bağışçılı giriş yok.</div>`;
    } else if (sekme === "hane") {
      g.innerHTML = k.haneler.length ? `<table><thead><tr><th>Hane dosya no</th><th>Mahalle</th><th class="sag">Teslimat</th><th class="sag">Toplam</th><th>Son teslim</th></tr></thead><tbody>${k.haneler.map(h => `<tr><td>${e(h.dosya)}</td><td>${e(h.mahalle || "")}</td><td class="sag">${h.adet}</td><td class="sag"><b>${sayi(h.toplam)} ${e(u.birim)}</b></td><td>${gun(isoGun(new Date(h.son)))}</td></tr>`).join("")}</tbody></table>` : `<div class="bos">Henüz görevle dağıtılmadı.</div>`;
    } else {
      g.innerHTML = u.barkod ? `<div class="tg-barkod"><div class="tg-etiket">${etiketHtml(u)}</div><div>
        <p class="not" style="margin-top:0">${ean13Gecerli(u.barkod) ? "EAN-13" : "Code 128"} barkod · etiket makinesi (50×30, 40×30, 58×40, 100×50 mm…) veya A4 24'lü kâğıda basılır.</p><button class="btn" id="etBas">🏷️ Etiket bas</button></div></div>`
        : `<div class="bos">Bu malzemenin barkodu yok. Genel bilgilerden barkod yazıp kaydedin${yaz ? " ya da " : ""}${yaz ? `<button class="btn kucuk" id="barkodUret">numara üret</button>` : ""}.</div>`;
      $("#etBas", g)?.addEventListener("click", () => etiketPenceresi([{ u, adet: 1 }]));
      $("#barkodUret", g)?.addEventListener("click", () => { const kod = ean13Uret(); $('[name="barkod"]', alan).value = kod; balon(`Barkod ${kod} üretildi; kaydetmeyi unutmayın.`); });
    }
  };
  const kaydet = async () => {
    const f = $("#tgForm", alan), v = n => f.elements[n].value.trim();
    const sayiOku = n => { const x = sayiCoz(v(n)); return Number.isNaN(x) ? 0 : x; };
    if (!v("ad")) return balon("Açıklama (malzeme adı) boş olamaz.", "kotu");
    const bd = v("birimDeger") ? sayiCoz(v("birimDeger")) : null;
    try {
      await apiPut("/api/urunler/" + id, {
        ad: v("ad"), birim: v("birim"), barkod: v("barkod") || null, kritikSeviye: sayiOku("kritikSeviye"), sonKullanmaTarihi: v("sonKullanmaTarihi") || null,
        aktif: v("aktif") === "1", kod: v("kod") || null, grupKodu: v("grupKodu") || null, rafKonum: v("rafKonum") || null,
        birimDeger: Number.isNaN(bd) ? null : bd, azamiSeviye: sayiOku("azamiSeviye"), aciklama2: v("aciklama2") || null, ayrintili: true,
      });
      balon("Stok kartı kaydedildi 💾"); yukle();
    } catch (x) { balon(x.message, "kotu"); }
  };
  const islem = async a => {
    const u = k.urun;
    if (a === "kaydet") return kaydet();
    if (a === "yeni") return yeniMalzeme();
    if (["Giris", "Cikis", "Sayim"].includes(a)) return stokHareket(u, yukle, a);
    if (a === "yazdir") return tabloYazdir(`Malzeme ekstresi · ${u.kod || ""} ${u.ad}`, ekstreSut, k.ekstre, { aciklama: `Dönem: ${gun(donem.bas)} – ${gun(donem.bit)} · Fiili stok: ${sayi(u.stokMiktari)} ${u.birim} · Dönem giriş: ${sayi(k.donemGiris)} · Dönem çıkış: ${sayi(k.donemCikis)}`, yatay: true });
    if (a === "excel") return csvIndir(`ekstre-${u.kod || u.ad}`, ekstreSut, k.ekstre);
    if (a === "etiket") { if (u.barkod) return etiketPenceresi([{ u, adet: 1 }]); sekme = "barkod"; return ciz(); }
    if (a === "liste") return git("depo");
    const i = DEPO_SIRA.indexOf(id);
    if (a === "onceki" && i > 0) git("depo/" + DEPO_SIRA[i - 1]);
    if (a === "sonraki" && i >= 0 && i < DEPO_SIRA.length - 1) git("depo/" + DEPO_SIRA[i + 1]);
  };
  DEPO_KART = { islem: a => islem(a), id, yaz };
  await yukle();
}
addEventListener("keydown", ev => {
  if (!DEPO_KART || aktifModul !== "depo" || pencereYigini.length || !location.hash.startsWith("#/depo/")) return;
  const h = { F2: "Giris", F3: "Cikis", F4: "Sayim", F9: "yazdir" }[ev.key];
  if (!h || (h !== "yazdir" && !DEPO_KART.yaz)) return;
  ev.preventDefault(); DEPO_KART.islem(h);
});
addEventListener("keydown", ev => { if (DEPO_KART?.yaz && location.hash.startsWith("#/depo/") && !pencereYigini.length && (ev.ctrlKey || ev.metaKey) && ev.key.toLowerCase() === "s") { ev.preventDefault(); DEPO_KART.islem("kaydet"); } });

// ---------- Barkod: EAN-13 ve Code 128 (SVG) ----------
const EAN_L = ["0001101", "0011001", "0010011", "0111101", "0100011", "0110001", "0101111", "0111011", "0110111", "0001011"];
const EAN_P = ["LLLLLL", "LLGLGG", "LLGGLG", "LLGGGL", "LGLLGG", "LGGLLG", "LGGGLL", "LGLGLG", "LGLGGL", "LGGLGL"];
const ean13Kontrol = s => (10 - s.slice(0, 12).split("").reduce((t, c, i) => t + (+c) * (i % 2 ? 3 : 1), 0) % 10) % 10;
const ean13Gecerli = s => /^\d{13}$/.test(s) && ean13Kontrol(s) === +s[12];
function ean13Uret() { const g = "869" + String(Math.floor(Math.random() * 1e9)).padStart(9, "0"); return g + ean13Kontrol(g); }
function ean13Bitler(s) {
  const R = EAN_L.map(x => x.replace(/./g, c => c === "0" ? "1" : "0")), G = R.map(x => x.split("").reverse().join(""));
  const p = EAN_P[+s[0]];
  let b = "101";
  for (let i = 1; i <= 6; i++) b += (p[i - 1] === "L" ? EAN_L : G)[+s[i]];
  b += "01010";
  for (let i = 7; i <= 12; i++) b += R[+s[i]];
  return b + "101";
}
const C128 = ["212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213", "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132", "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211", "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313", "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331", "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111", "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214", "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111", "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141", "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141", "114131", "311141", "411131", "211412", "211214", "211232", "2331112"];
function code128Bitler(s) {
  const kodlar = [104];
  for (const c of s) { const k = c.charCodeAt(0) - 32; if (k < 0 || k > 94) throw new Error("Barkodda desteklenmeyen karakter var."); kodlar.push(k); }
  kodlar.push(kodlar.reduce((t, k, i) => t + k * (i || 1), 0) % 103, 106);
  return kodlar.map(k => C128[k].split("").map((w, i) => (i % 2 ? "0" : "1").repeat(+w)).join("")).join("");
}
function barkodSvg(kod, { yukseklik = 46 } = {}) {
  let bit, ean = ean13Gecerli(kod);
  try { bit = ean ? ean13Bitler(kod) : code128Bitler(kod); } catch (x) { return `<span class="not">${e(x.message)}</span>`; }
  const sessiz = 10, w = bit.length + sessiz * 2;
  let r = "";
  for (let i = 0; i < bit.length;) { if (bit[i] === "1") { let j = i; while (bit[j] === "1") j++; r += `<rect x="${i + sessiz}" y="0" width="${j - i}" height="${yukseklik}"/>`; i = j; } else i++; }
  const metin = ean ? `${kod[0]}  ${kod.slice(1, 7)}  ${kod.slice(7)}` : kod;
  return `<svg viewBox="0 0 ${w} ${yukseklik + 13}" xmlns="http://www.w3.org/2000/svg" preserveAspectRatio="none" style="width:100%;height:auto"><g fill="#000">${r}</g><text x="${w / 2}" y="${yukseklik + 11}" font-family="monospace" font-size="10" text-anchor="middle">${e(metin)}</text></svg>`;
}
function etiketHtml(u) {
  return `<div class="et-ad">${e(u.ad)}</div><div class="et-alt">${e([u.kod, u.grupKodu, u.rafKonum].filter(Boolean).join(" · "))}</div>${barkodSvg(u.barkod)}<div class="et-kz">Türk Kızılay · Adana Çukurova</div>`;
}
// ---------- Etiket boyutları (etiket makinesi ve A4) ----------
const ETIKET_BOYUT = {
  "a4-24": { ad: "A4 kâğıt · 24'lü (70×37 mm)", g: 70, y: 37, a4: true },
  "50x30": { ad: "Etiket makinesi · 50×30 mm", g: 50, y: 30 },
  "40x30": { ad: "Etiket makinesi · 40×30 mm", g: 40, y: 30 },
  "38x25": { ad: "Etiket makinesi · 38×25 mm", g: 38, y: 25 },
  "58x40": { ad: "Etiket makinesi · 58×40 mm", g: 58, y: 40 },
  "60x40": { ad: "Etiket makinesi · 60×40 mm", g: 60, y: 40 },
  "100x50": { ad: "Etiket makinesi · 100×50 mm", g: 100, y: 50 },
  "100x100": { ad: "Koli etiketi · 100×100 mm", g: 100, y: 100 },
};
const etiketBoyutu = () => { try { return localStorage.getItem("etiketBoyutu") || "50x30"; } catch { return "50x30"; } };

/* liste: [{ u, adet }] — bir ya da çok ürün */
function etiketPenceresi(liste, { baslik = "Barkod etiketi bas" } = {}) {
  const tek = liste.length === 1;
  const p = pencere(`<h3>🏷️ ${e(baslik)}</h3>
    <div class="form-izgara">
      <label class="genis"><span>Etiket boyutu</span><select id="etB">${Object.entries(ETIKET_BOYUT).map(([k, b]) => `<option value="${k}" ${k === etiketBoyutu() ? "selected" : ""}>${e(b.ad)}</option>`).join("")}</select></label>
      ${tek ? `<label><span>Adet</span><input id="etA" type="number" min="1" max="500" value="${liste[0].adet || 1}"></label>` : `<label><span>Her üründen adet</span><input id="etA" type="number" min="1" max="50" value="1"></label>`}
      <label><span>Etikette</span><select id="etI"><option value="tam">Ad + kod + raf + barkod</option><option value="sade">Ad + barkod</option><option value="raf">Raf etiketi (büyük ad + raf)</option></select></label>
    </div>
    <div class="et-onizleme"><div id="etOn"></div><p class="not">${tek ? "" : `${liste.length} ürün · `}Önizleme büyütülmüştür; çıktı seçtiğiniz gerçek ölçüde basılır.</p></div>
    <details class="not" style="margin-top:8px"><summary class="bag" style="display:inline">🖨️ Etiket makinesi ayarı (ilk sefer)</summary>
      <ol style="margin:8px 0 0;padding-left:20px;line-height:1.6"><li>Yazıcının Windows sürücüsünü kurun, kâğıt boyutunu etiketinizle aynı yapın (örn. 50×30 mm).</li>
      <li>Yazdır penceresinde <b>Hedef</b>: etiket yazıcınız, <b>Kenar boşlukları</b>: Yok, <b>Ölçek</b>: %100 (veya "Varsayılan").</li>
      <li>"Üst bilgi ve alt bilgi" kutusunun işaretini kaldırın. Chrome bu ayarları bir sonraki sefere hatırlar.</li></ol></details>
    <div class="alt" style="margin-top:12px"><button class="btn ikincil" data-k>Vazgeç</button><button class="btn" data-y>🖨️ Yazdır</button></div>`, { genislik: "genis" });
  const onizle = () => {
    const b = ETIKET_BOYUT[$("#etB", p).value], u = liste[0].u, f = Math.min(6, 560 / b.g, 300 / b.y);
    $("#etOn", p).innerHTML = `<div class="et-tek" style="width:${b.g * f}px;height:${b.y * f}px;font-size:${(Math.min(b.g / 50, b.y / 30) * 2.82 * f).toFixed(1)}px;--bk:${(b.y * (b.y >= 40 ? 0.45 : 0.5) * f).toFixed(0)}px">${etiketIcerik(u, $("#etI", p).value, b)}</div>`;
  };
  $("#etB", p).onchange = () => { try { localStorage.setItem("etiketBoyutu", $("#etB", p).value); } catch { } onizle(); };
  $("#etI", p).onchange = onizle;
  onizle();
  $("[data-k]", p).onclick = p.kapat;
  $("[data-y]", p).onclick = () => {
    const n = Math.max(1, Math.min(500, +$("#etA", p).value || 1));
    etiketYazdir(liste.map(x => ({ u: x.u, adet: tek ? n : n })), $("#etB", p).value, $("#etI", p).value);
  };
}
function etiketIcerik(u, icerik, b) {
  const alt = [u.kod, u.grupKodu, u.rafKonum ? "Raf " + u.rafKonum : null].filter(Boolean).join(" · ");
  if (icerik === "raf") return `<div class="et-ad" style="font-size:1.35em;white-space:normal;line-height:1.1">${e(u.ad)}</div><div class="et-alt" style="font-size:1.1em;font-weight:700">${e(u.rafKonum ? "RAF " + u.rafKonum : u.kod || "")}</div>${u.barkod ? barkodSvg(u.barkod) : ""}`;
  return `<div class="et-ad">${e(u.ad)}</div>${icerik === "tam" && alt ? `<div class="et-alt">${e(alt)}</div>` : ""}${u.barkod ? barkodSvg(u.barkod) : `<div class="et-alt">barkod yok</div>`}${b.y >= 30 ? `<div class="et-kz">Türk Kızılay · Adana Çukurova</div>` : ""}`;
}
function etiketYazdir(liste, boyut = etiketBoyutu(), icerik = "tam") {
  const b = ETIKET_BOYUT[boyut] || ETIKET_BOYUT["50x30"];
  const etiketler = liste.flatMap(({ u, adet }) => Array.from({ length: adet || 1 }, () => `<div class="e">${etiketIcerik(u, icerik, b)}</div>`)).join("");
  const olcek = Math.min(b.g / 50, b.y / 30);
  const w = window.open("", "_blank");
  if (!w) return balon("Açılır pencere engellendi.", "kotu");
  w.document.write(`<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><title>Barkod etiketi</title><style>
    ${b.a4 ? `@page{size:A4;margin:10mm 0 0 0}.s{display:grid;grid-template-columns:repeat(3,70mm);grid-auto-rows:37mm;justify-content:center}.e{border:0.2mm dashed #ccc}`
      : `@page{size:${b.g}mm ${b.y}mm;margin:0}.e{width:${b.g}mm;height:${b.y}mm;page-break-after:always;break-after:page}.e:last-child{page-break-after:auto;break-after:auto}`}
    html,body{margin:0;padding:0}body{font-family:"Segoe UI",Arial,sans-serif;font-size:${(8 * olcek).toFixed(2)}pt}
    .e{box-sizing:border-box;padding:${(1.6 * olcek).toFixed(2)}mm ${(2.4 * olcek).toFixed(2)}mm;display:flex;flex-direction:column;justify-content:center;overflow:hidden}
    .et-ad{font-weight:700;font-size:1.08em;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.et-alt{font-size:.82em;color:#222;margin-bottom:.4mm;white-space:nowrap;overflow:hidden}
    .et-kz{font-size:.7em;color:#000;text-align:center;margin-top:.3mm}
    svg{display:block;width:100%;height:${(b.y * (b.y >= 40 ? 0.45 : 0.5)).toFixed(1)}mm!important}
  </style></head><body><div class="s">${etiketler}</div><script>window.onload=()=>setTimeout(()=>print(),300)<\/script></body></html>`);
  w.document.close();
}
