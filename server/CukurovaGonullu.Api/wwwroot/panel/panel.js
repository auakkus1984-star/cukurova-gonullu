"use strict";
const $ = s => document.querySelector(s);
const e = s => String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
const sayi = n => Number(n || 0).toLocaleString("tr-TR");
const tl = n => Number(n || 0).toLocaleString("tr-TR", { style: "currency", currency: "TRY" });
const kisaTl = n => { n = Number(n || 0); const a = Math.abs(n); return a >= 1e6 ? (n / 1e6).toLocaleString("tr-TR", { maximumFractionDigits: 1 }) + " Mn" : a >= 1e3 ? (n / 1e3).toLocaleString("tr-TR", { maximumFractionDigits: 1 }) + " B" : n.toLocaleString("tr-TR"); };
const tarih = d => d ? new Date(d).toLocaleString("tr-TR", { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" }) : "";
const DURUM = { Atandi: "Atandı", Ustlenildi: "Üstlenildi", Basladi: "Yolda", Tamamlandi: "Tamamlandı", Iptal: "İptal" };
const ROL = { Admin: "Yazılım yöneticisi", Baskan: "Şube başkanı", Sekreter: "Sekreter", DepoSorumlusu: "Depo sorumlusu", Sayman: "Sayman", SahaPersoneli: "Saha personeli" };
const OFIS = ["Admin", "Baskan", "Sekreter", "DepoSorumlusu", "Sayman"];

let oturum = null;      // { token, kullanici }
let dogrulamaId = null;
let sekme = "pano";
let yenileme = null;

try { oturum = JSON.parse(sessionStorage.getItem("panelOturum") || "null"); } catch { oturum = null; }

async function api(yol, ayar = {}) {
  const h = { ...(ayar.headers || {}) };
  if (ayar.body !== undefined) h["Content-Type"] = "application/json";
  if (oturum?.token) h.Authorization = "Bearer " + oturum.token;
  const r = await fetch(yol, { method: ayar.method || "GET", headers: h, body: ayar.body !== undefined ? JSON.stringify(ayar.body) : undefined });
  if (r.status === 401 && oturum) { cikisYap("Oturum süreniz doldu, lütfen tekrar giriş yapın."); throw new Error("Oturum kapandı"); }
  const v = r.status === 204 ? null : await r.json().catch(() => null);
  if (!r.ok) {
    if (r.status === 403 && oturum) throw new Error("Bu işlem için yetkiniz yok.");
    if (r.status === 429) throw new Error("Çok fazla deneme yapıldı. Birkaç dakika sonra tekrar deneyin.");
    throw new Error(v?.detail || v?.title || "İşlem yapılamadı (" + r.status + ").");
  }
  return v;
}
const mesaj = (yer, tur, metin) => { yer.innerHTML = metin ? `<div class="mesaj ${tur}">${e(metin)}</div>` : ""; };

// ===================== Giriş =====================
$("#sifreAdim").onsubmit = async ev => {
  ev.preventDefault();
  const f = ev.target, b = f.querySelector("button");
  b.disabled = true; mesaj($("#girisMesaj"), "", "");
  try {
    const v = await api("/api/auth/giris", { method: "POST", body: { kullaniciAdi: f.ad.value.trim(), sifre: f.sifre.value } });
    if (v.dogrulamaGerekli) {
      dogrulamaId = v.dogrulamaId;
      $("#kodEposta").textContent = v.eposta;
      f.classList.add("gizli"); $("#kodAdim").classList.remove("gizli");
      $("#kodAdim").kod.value = ""; $("#kodAdim").kod.focus();
    } else girisTamam(v);
  } catch (x) { mesaj($("#girisMesaj"), "h", x.message); }
  b.disabled = false;
};
$("#kodAdim").onsubmit = async ev => {
  ev.preventDefault();
  const f = ev.target, b = f.querySelector("button");
  b.disabled = true; mesaj($("#girisMesaj"), "", "");
  try { girisTamam(await api("/api/auth/dogrula", { method: "POST", body: { dogrulamaId, kod: f.kod.value.trim() } })); }
  catch (x) { mesaj($("#girisMesaj"), "h", x.message); f.kod.select(); }
  b.disabled = false;
};
$("#kodAdim").kod.oninput = ev => { ev.target.value = ev.target.value.replace(/\D/g, ""); if (ev.target.value.length === 6) $("#kodAdim").requestSubmit(); };
$("#geri").onclick = () => { $("#kodAdim").classList.add("gizli"); $("#sifreAdim").classList.remove("gizli"); mesaj($("#girisMesaj"), "", ""); };
$("#yeniden").onclick = async () => {
  try { const v = await api("/api/auth/kod-yeniden", { method: "POST", body: { dogrulamaId } }); mesaj($("#girisMesaj"), "i", "Yeni kod " + v.eposta + " adresine gönderildi."); }
  catch (x) { mesaj($("#girisMesaj"), "h", x.message); }
};

function girisTamam(v) {
  if (!OFIS.includes(v.kullanici.rol)) {
    mesaj($("#girisMesaj"), "u", "Saha personeli bu paneli kullanamaz. Görevleriniz için Çukurova Gönüllü Android uygulamasını kullanın.");
    $("#geri").click();
    return;
  }
  oturum = { token: v.token, kullanici: v.kullanici };
  sessionStorage.setItem("panelOturum", JSON.stringify(oturum));
  $("#sifreAdim").reset();
  baslat();
  if (v.uyari) setTimeout(() => alertKart("Güvenlik", v.uyari), 300);
}
function cikisYap(not) {
  oturum = null; sessionStorage.removeItem("panelOturum");
  clearInterval(yenileme);
  $("#uygulama").classList.add("gizli"); $("#girisEkran").classList.remove("gizli");
  $("#kodAdim").classList.add("gizli"); $("#sifreAdim").classList.remove("gizli");
  mesaj($("#girisMesaj"), "u", not || "");
}
$("#cikis").onclick = () => cikisYap("Çıkış yapıldı.");

// ===================== Kabuk =====================
const rol = () => oturum.kullanici.rol;
const yetki = { muhasebe: () => ["Admin", "Baskan", "Sekreter", "Sayman"].includes(rol()), yonetici: () => ["Admin", "Baskan"].includes(rol()), basvuru: () => rol() !== "Sayman" };

function baslat() {
  $("#girisEkran").classList.add("gizli"); $("#uygulama").classList.remove("gizli");
  const k = oturum.kullanici;
  $("#kisiAd").innerHTML = `<b>${e(k.adSoyad)}</b> <span style="opacity:.8">· ${e(ROL[k.rol] || k.rol)}</span>`;
  $("#av").textContent = k.adSoyad.split(/\s+/).filter(Boolean).slice(0, 2).map(s => s[0]).join("").toLocaleUpperCase("tr-TR");
  if (k.fotoVar) fetch(`/api/kullanicilar/${k.id}/foto`, { headers: { Authorization: "Bearer " + oturum.token } })
    .then(r => r.ok ? r.blob() : null).then(b => { if (b) $("#av").innerHTML = `<img src="${URL.createObjectURL(b)}" alt="">`; }).catch(() => {});
  sekmeleriCiz(0);
  git(sekme);
}
function sekmeleriCiz(bekleyen) {
  const s = [["pano", "Pano"]];
  if (yetki.basvuru()) s.push(["basvuru", "Başvurular" + (bekleyen ? `<span class="rozet">${bekleyen}</span>` : "")]);
  if (yetki.muhasebe()) s.push(["mali", "Mali durum"]);
  if (yetki.yonetici()) s.push(["kayan", "Kayan yazı"]);
  $("#sekmeler").innerHTML = s.map(([k, a]) => `<button data-s="${k}" class="${k === sekme ? "s" : ""}">${a}</button>`).join("");
  $("#sekmeler").querySelectorAll("button").forEach(b => b.onclick = () => git(b.dataset.s));
}
function git(s) {
  sekme = s;
  $("#sekmeler").querySelectorAll("button").forEach(b => b.classList.toggle("s", b.dataset.s === s));
  clearInterval(yenileme);
  $("#icerik").innerHTML = `<div class="bos">Yükleniyor…</div>`;
  ({ pano: pano, basvuru: basvurular, mali: mali, kayan: kayanYazi }[s] || pano)();
}
const hata = x => { if (x.message !== "Oturum kapandı") $("#icerik").innerHTML = `<div class="mesaj h">${e(x.message)}</div>`; };

// ===================== Pano =====================
async function pano() {
  const ciz = async ilk => {
    let v;
    try { v = await api("/api/pano"); } catch (x) { if (ilk) hata(x); return; }
    if (sekme !== "pano") return;
    const o = v.ozet;
    sekmeleriCiz(o.bekleyenBasvuru);
    $("#icerik").innerHTML = `
      <div class="ust"><div><h2>Bugün şubede</h2><div class="not">Her 20 saniyede kendiliğinden yenilenir · son: ${new Date().toLocaleTimeString("tr-TR")}</div></div></div>
      <div class="tiles">
        ${tile("Aktif gönüllü", o.aktifGonullu, o.ayBasindanBeriGonullu ? `bu ay +${o.ayBasindanBeriGonullu} yeni` : "saha personeli")}
        ${tile("Bugünkü görev", o.bugunGorev, `${o.bugunTamamlanan} tamamlandı`)}
        ${tile("Bu ay teslimat", o.buAyTeslimat, "imzalı, fotoğraflı")}
        ${tile("Bekleyen başvuru", o.bekleyenBasvuru, "incelenmeyi bekliyor", o.bekleyenBasvuru > 0)}
        ${tile("Kritik stok", o.kritikStok, "ürün kritik seviyede", o.kritikStok > 0)}
      </div>
      <div class="izgara">
        <div class="kart"><h3>Canlı görevler</h3><div class="liste">${v.canliGorevler.length ? v.canliGorevler.map(g => `
          <div class="s"><div class="b"><b>${e(g.gorevNo)} · ${e(g.personel)}</b><small>${e([g.mahalle, g.ilce].filter(Boolean).join(", "))} — ${e(g.ozet)}</small></div>
          <span class="etiket ${g.durum.toLowerCase()}">${e(DURUM[g.durum] || g.durum)}</span></div>`).join("") : `<div class="bos">Şu an açık görev yok.</div>`}</div></div>
        <div style="display:flex;flex-direction:column;gap:14px">
          <div class="kart"><h3>Son teslimatlar</h3><div class="liste">${v.sonTamamlananlar.length ? v.sonTamamlananlar.map(g => `
            <div class="s"><div class="b"><b>${e(g.personel)} · ${e(g.mahalle)}</b><small>${e(g.ozet)}</small>
            <small>${g.imzaVar ? "✍️ imza " : ""}${g.fotoSayisi ? `📷 ${g.fotoSayisi} ` : ""}${g.videoSayisi ? `🎥 ${g.videoSayisi} ` : ""}${g.konumVar ? "📍 konum" : ""}</small></div>
            <span class="saat">${tarih(g.tamamlanmaTarihi)}</span></div>`).join("") : `<div class="bos">Henüz teslimat yok.</div>`}</div></div>
          <div class="kart"><h3>Kritik stok</h3><div class="liste">${v.kritikUrunler.length ? v.kritikUrunler.map(u => `
            <div class="s"><div class="b"><b>${e(u.ad)}</b><small>kritik seviye: ${sayi(u.kritikSeviye)} ${e(u.birim)}</small></div>
            <span class="etiket kritik">${sayi(u.stokMiktari)} ${e(u.birim)}</span></div>`).join("") : `<div class="bos">Tüm stoklar yeterli 👍</div>`}</div></div>
        </div>
      </div>`;
  };
  await ciz(true);
  yenileme = setInterval(() => { if (!document.hidden) ciz(false); }, 20000);
}
const tile = (et, d, a, uyari) => `<div class="tile${uyari ? " uyari" : ""}"><div class="e">${e(et)}</div><div class="d">${sayi(d)}</div><div class="a">${e(a)}</div></div>`;

// ===================== Başvurular =====================
async function basvurular() {
  let liste;
  try { liste = await api("/api/basvurular?durum=Bekliyor"); } catch (x) { return hata(x); }
  sekmeleriCiz(liste.length);
  const onaylayabilir = ["Admin", "Baskan", "Sekreter"].includes(rol());
  $("#icerik").innerHTML = `
    <div class="ust"><div><h2>Bekleyen gönüllü başvuruları</h2><div class="not">${liste.length} başvuru · T.C. numaraları maskelidir</div></div></div>
    <div class="kart tablo">${liste.length ? `<table><thead><tr><th>Ad soyad</th><th>İletişim</th><th>Yetenekler</th><th>Müsaitlik</th><th>Tarih</th><th></th></tr></thead><tbody>
      ${liste.map(b => `<tr>
        <td><b>${e(b.adSoyad)}</b><br><small style="color:var(--s)">${e(b.tcKimlikNo)} · ${b.basvuruTipi === "DisPersonel" ? "Dış personel" : "Gönüllü"}</small></td>
        <td>${e(b.telefon)}<br><small style="color:var(--s)">${e([b.mahalle, b.ilce].filter(Boolean).join(", "))}</small></td>
        <td><div class="cipler">${(b.yetenekler || []).map(y => `<span class="cip">${e(y)}</span>`).join("") || "—"}</div>${b.meslek ? `<small style="color:var(--s)">${e(b.meslek)}</small>` : ""}</td>
        <td>${e(b.musaitlik || "—")}</td>
        <td class="saat">${tarih(b.basvuruTarihi)}</td>
        <td style="white-space:nowrap">${onaylayabilir ? `<button class="btn yesil kucuk" data-onay="${b.id}">Onayla</button> <button class="btn ikincil kucuk" data-red="${b.id}">Reddet</button>` : ""}</td>
      </tr>`).join("")}</tbody></table>` : `<div class="bos">Bekleyen başvuru yok. 🎉</div>`}</div>`;
  const bul = id => liste.find(x => x.id === id);
  document.querySelectorAll("[data-onay]").forEach(b => b.onclick = () => onayPenceresi(bul(b.dataset.onay)));
  document.querySelectorAll("[data-red]").forEach(b => b.onclick = () => redPenceresi(bul(b.dataset.red)));
}
function pencere(html) {
  $("#pencere").innerHTML = `<div class="perde"><div class="pen">${html}</div></div>`;
  $("#pencere .perde").onclick = ev => { if (ev.target.classList.contains("perde")) kapat(); };
  return $("#pencere .pen");
}
const kapat = () => { $("#pencere").innerHTML = ""; };
function alertKart(baslik, metin) {
  const p = pencere(`<h3>${e(baslik)}</h3><div class="mesaj u">${e(metin)}</div><div class="alt"><button class="btn">Tamam</button></div>`);
  p.querySelector(".btn").onclick = kapat;
}
function onayPenceresi(b) {
  const p = pencere(`<h3>Başvuruyu onayla</h3>
    <dl class="ayr"><dt>Ad soyad</dt><dd>${e(b.adSoyad)}</dd><dt>Telefon</dt><dd>${e(b.telefon)}</dd><dt>Yetenekler</dt><dd>${e((b.yetenekler || []).join(", ") || "—")}</dd></dl>
    <div id="pm"></div>
    <label><span>Kullanıcı adı (boş bırakılırsa otomatik)</span><input name="kadi" autocapitalize="none"></label>
    <label><span>Not (isteğe bağlı)</span><input name="not"></label>
    <div class="alt"><button class="btn ikincil" data-k>Vazgeç</button><button class="btn yesil" data-t>Onayla ve hesap aç</button></div>`);
  p.querySelector("[data-k]").onclick = kapat;
  p.querySelector("[data-t]").onclick = async ev => {
    ev.target.disabled = true;
    try {
      const v = await api(`/api/basvurular/${b.id}/onayla`, { method: "POST", body: { kullaniciAdi: p.querySelector("[name=kadi]").value.trim() || null, not: p.querySelector("[name=not]").value.trim() || null } });
      const s = pencere(`<h3>✅ Hesap açıldı</h3>
        <p>Aşağıdaki bilgileri <b>${e(b.adSoyad)}</b> ile paylaşın. Geçici şifre yalnızca şimdi gösterilir; ilk girişte değiştirmesi istenecek.</p>
        <dl class="ayr"><dt>Kullanıcı adı</dt><dd>${e(v.kullaniciAdi)}</dd><dt>Gönüllü kart no</dt><dd>${e(v.kartNo || "—")}</dd></dl>
        <div class="sifre">${e(v.geciciSifre)}</div>
        <div class="alt" style="margin-top:14px"><button class="btn ikincil" data-c>Kopyala</button><button class="btn" data-t>Tamam</button></div>`);
      s.querySelector("[data-c]").onclick = () => navigator.clipboard?.writeText(`Kullanıcı adı: ${v.kullaniciAdi}\nGeçici şifre: ${v.geciciSifre}\nUygulama: https://github.com/auakkus1984-star/cukurova-gonullu/releases/download/apk/CukurovaGonullu.apk`);
      s.querySelector("[data-t]").onclick = () => { kapat(); basvurular(); };
    } catch (x) { mesaj(p.querySelector("#pm"), "h", x.message); ev.target.disabled = false; }
  };
}
function redPenceresi(b) {
  const p = pencere(`<h3>Başvuruyu reddet</h3><p><b>${e(b.adSoyad)}</b> başvurusu reddedilecek.</p><div id="pm"></div>
    <label><span>Gerekçe</span><textarea name="not" rows="3"></textarea></label>
    <div class="alt"><button class="btn ikincil" data-k>Vazgeç</button><button class="btn" data-t>Reddet</button></div>`);
  p.querySelector("[data-k]").onclick = kapat;
  p.querySelector("[data-t]").onclick = async ev => {
    ev.target.disabled = true;
    try { await api(`/api/basvurular/${b.id}/reddet`, { method: "POST", body: { not: p.querySelector("[name=not]").value.trim() || null } }); kapat(); basvurular(); }
    catch (x) { mesaj(p.querySelector("#pm"), "h", x.message); ev.target.disabled = false; }
  };
}

// ===================== Mali durum =====================
let periyot = "ay";
async function mali() {
  let o, seri;
  try { [o, seri] = await Promise.all([api("/api/muhasebe/ozet"), api("/api/muhasebe/seri?periyot=" + periyot)]); } catch (x) { return hata(x); }
  const net = o.buAyGelir - o.buAyGider;
  const tG = seri.reduce((a, x) => a + x.gelir, 0), tC = seri.reduce((a, x) => a + x.gider, 0);
  $("#icerik").innerHTML = `
    <div class="ust"><div><h2>Mali durum</h2><div class="not">Ayrıntılı kayıt ve makbuz işlemleri masaüstü programındadır</div></div></div>
    <div class="tiles">
      ${tileTl("Toplam bakiye", o.toplamBakiye, "tüm aktif hesaplar")}
      ${tileTl("Bu ay gelir", o.buAyGelir, "bağış, aidat, diğer")}
      ${tileTl("Bu ay gider", o.buAyGider, "onaylı + bekleyen")}
      ${tileTl("Bu ay net", net, net >= 0 ? "fazla" : "açık", net < 0)}
      ${tile("Onay bekleyen kayıt", o.onayBekleyen, yetki.yonetici() ? "masaüstünden onaylayın" : "başkan onayında", o.onayBekleyen > 0)}
    </div>
    <div class="kart" style="margin-bottom:14px">
      <div class="ust" style="margin-bottom:10px"><h3 style="margin:0">Gelir ve gider</h3>
        <div class="sag"><div class="secici" id="per">${[["hafta", "Haftalık"], ["ay", "Aylık"], ["yil", "Yıllık"]].map(([k, a]) => `<button data-p="${k}" class="${k === periyot ? "s" : ""}">${a}</button>`).join("")}</div></div></div>
      <div class="lejant"><span><i style="background:var(--gelir)"></i>Gelir · ${tl(tG)}</span><span><i style="background:var(--gider)"></i>Gider · ${tl(tC)}</span></div>
      <div class="grafik" id="grafik"></div>
    </div>
    <div class="kart tablo"><h3>Hesaplar</h3><table><thead><tr><th>Hesap</th><th>Tür</th><th class="sag">Bakiye</th></tr></thead><tbody>
      ${o.hesaplar.filter(h => h.aktif).map(h => `<tr><td><b>${e(h.ad)}</b></td><td>${e({ Kasa: "Kasa", Banka: "Banka" }[h.tur] || h.tur)}</td><td class="sag">${tl(h.bakiye)}</td></tr>`).join("") || `<tr><td colspan="3" class="bos">Hesap yok.</td></tr>`}
    </tbody></table></div>`;
  $("#per").querySelectorAll("button").forEach(b => b.onclick = () => { periyot = b.dataset.p; mali(); });
  grafikCiz($("#grafik"), seri);
}
const tileTl = (et, d, a, uyari) => `<div class="tile${uyari ? " uyari" : ""}"><div class="e">${e(et)}</div><div class="d" style="font-size:24px">${tl(d)}</div><div class="a">${e(a)}</div></div>`;

function grafikCiz(yer, seri) {
  const W = 1000, H = 300, sol = 56, sag = 10, ust = 14, alt = 34;
  const enb = Math.max(1, ...seri.flatMap(x => [x.gelir, x.gider]));
  const adim = Math.pow(10, Math.floor(Math.log10(enb))), kat = [1, 2, 2.5, 5, 10].find(k => k * adim * 4 >= enb) || 10;
  const tepe = kat * adim * 4, y = v => ust + (H - ust - alt) * (1 - v / tepe);
  const gw = (W - sol - sag) / seri.length, bw = Math.min(28, gw * 0.32), bosluk = 2;
  let s = `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Gelir gider grafiği">`;
  for (let i = 0; i <= 4; i++) {
    const v = tepe * i / 4, yy = y(v);
    s += `<line x1="${sol}" x2="${W - sag}" y1="${yy}" y2="${yy}" stroke="${i ? "#EFEAE8" : "#CFC8C5"}" stroke-width="1"/>`;
    s += `<text x="${sol - 8}" y="${yy + 4}" text-anchor="end" font-size="12" fill="#6E6466">${kisaTl(v)}</text>`;
  }
  const bar = (x, v, renk) => {
    if (v <= 0) return "";
    const y0 = y(0), y1 = y(v), h = Math.max(2, y0 - y1), r = Math.min(4, h / 2, bw / 2);
    return `<path d="M${x},${y0} V${y0 - h + r} Q${x},${y0 - h} ${x + r},${y0 - h} H${x + bw - r} Q${x + bw},${y0 - h} ${x + bw},${y0 - h + r} V${y0} Z" fill="${renk}"/>`;
  };
  seri.forEach((d, i) => {
    const m = sol + gw * i + gw / 2;
    s += `<rect class="vurgu" data-i="${i}" x="${sol + gw * i}" y="${ust}" width="${gw}" height="${H - ust - alt}" fill="transparent"/>`;
    s += bar(m - bw - bosluk / 2, d.gelir, "#1F6FB2") + bar(m + bosluk / 2, d.gider, "#B3122B");
    if (seri.length <= 12 || i % 2 === 0) s += `<text x="${m}" y="${H - 12}" text-anchor="middle" font-size="12" fill="#6E6466">${e(d.etiket)}</text>`;
  });
  s += `<rect id="hv" x="0" y="${ust}" width="${gw}" height="${H - ust - alt}" fill="rgba(31,26,27,.05)" style="display:none;pointer-events:none"/></svg><div class="ipucu"></div>`;
  yer.innerHTML = s;
  const ip = yer.querySelector(".ipucu"), hv = yer.querySelector("#hv");
  yer.querySelectorAll(".vurgu").forEach(r => {
    r.onmouseenter = () => {
      const i = +r.dataset.i, d = seri[i], net = d.gelir - d.gider;
      hv.setAttribute("x", sol + gw * i); hv.style.display = "";
      ip.innerHTML = `<b>${e(d.etiket)}</b><div class="r"><i style="width:10px;height:10px;border-radius:3px;background:#1F6FB2"></i>Gelir <b style="margin-left:auto">${tl(d.gelir)}</b></div>
        <div class="r"><i style="width:10px;height:10px;border-radius:3px;background:#B3122B"></i>Gider <b style="margin-left:auto">${tl(d.gider)}</b></div>
        <div class="r" style="border-top:1px solid #eee;margin-top:3px;padding-top:3px">Net <b style="margin-left:auto">${tl(net)}</b></div>`;
      const kutu = yer.getBoundingClientRect(), olc = kutu.width / W;
      ip.style.left = Math.min(Math.max((sol + gw * i + gw / 2) * olc, 90), kutu.width - 90) + "px";
      ip.style.top = (ust * olc + 4) + "px"; ip.style.display = "block";
    };
    r.onmouseleave = () => { ip.style.display = "none"; hv.style.display = "none"; };
  });
}

// ===================== Kayan yazı =====================
async function kayanYazi() {
  let v;
  try { v = await api("/api/ayarlar/kayan-yazi"); } catch (x) { return hata(x); }
  const goster = m => e(m).replace(/\*\*(.+?)\*\*/g, "<b>$1</b>");
  $("#icerik").innerHTML = `
    <div class="ust"><div><h2>Uygulamadaki kayan yazı</h2><div class="not">Gönüllülerin telefonunda alt bantta kayar. **kalın** yazmak için iki yıldız kullanın.</div></div></div>
    <div class="kart" style="max-width:780px">
      <div id="km"></div>
      <label><span>Metin</span><textarea id="kMetin" rows="3" maxlength="400">${e(v.metin)}</textarea></label>
      <label style="display:flex;gap:10px;align-items:center"><input type="checkbox" id="kAktif" style="width:20px;height:20px;accent-color:var(--k)" ${v.aktif ? "checked" : ""}><span style="margin:0">Kayan yazı açık</span></label>
      <span style="font-size:13.5px;font-weight:600">Önizleme</span>
      <div class="onizleme" style="margin:6px 0 16px"><span id="kOn">${goster(v.metin)}</span></div>
      <div class="alt" style="display:flex;gap:8px;justify-content:flex-end"><button class="btn" id="kKaydet">Kaydet</button></div>
    </div>`;
  $("#kMetin").oninput = () => { $("#kOn").innerHTML = goster($("#kMetin").value); };
  $("#kKaydet").onclick = async ev => {
    ev.target.disabled = true;
    try { await api("/api/ayarlar/kayan-yazi", { method: "PUT", body: { metin: $("#kMetin").value, aktif: $("#kAktif").checked } }); mesaj($("#km"), "i", "Kaydedildi. Telefonlarda bir sonraki açılışta görünür."); }
    catch (x) { mesaj($("#km"), "h", x.message); }
    ev.target.disabled = false;
  };
}

if (oturum?.token) api("/api/auth/ben").then(k => { oturum.kullanici = k; baslat(); }).catch(() => cikisYap());
