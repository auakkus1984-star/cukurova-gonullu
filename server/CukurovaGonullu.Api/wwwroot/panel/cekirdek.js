"use strict";
/* Çukurova Gönüllü · Şube web paneli — çekirdek: oturum, sunucu, kabuk, ortak bileşenler.
   Modüller m-*.js dosyalarında Modul.ekle({...}) ile kayıt olur. Ay Yazılım */

// ===================== Yardımcılar =====================
const $ = (s, k = document) => k.querySelector(s);
const $$ = (s, k = document) => [...k.querySelectorAll(s)];
const e = s => String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
const sayi = (n, k = 0) => Number(n || 0).toLocaleString("tr-TR", { maximumFractionDigits: k === 0 ? 2 : k });
const tl = n => Number(n || 0).toLocaleString("tr-TR", { style: "currency", currency: "TRY" });
const kisaTl = n => { n = Number(n || 0); const a = Math.abs(n); return a >= 1e6 ? (n / 1e6).toLocaleString("tr-TR", { maximumFractionDigits: 1 }) + " Mn" : a >= 1e3 ? (n / 1e3).toLocaleString("tr-TR", { maximumFractionDigits: 1 }) + " B" : n.toLocaleString("tr-TR"); };
const tarih = d => d ? new Date(d).toLocaleString("tr-TR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }) : "";
const kisaTarih = d => d ? new Date(d).toLocaleString("tr-TR", { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" }) : "";
const gun = d => { if (!d) return ""; const [y, a, g] = String(d).slice(0, 10).split("-"); return `${g}.${a}.${y}`; };
const bugunIso = () => { const d = new Date(); return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10); };
const isoGun = d => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
const basHarf = ad => String(ad || "?").split(/\s+/).filter(Boolean).slice(0, 2).map(s => s[0]).join("").toLocaleUpperCase("tr-TR");
const sayiCoz = v => { const n = parseFloat(String(v ?? "").replace(/\./g, "").replace(",", ".")); return Number.isFinite(n) ? n : NaN; };
const kucuk = s => String(s ?? "").toLocaleLowerCase("tr-TR");
const icerir = (x, ara) => !ara || kucuk(x).includes(kucuk(ara));

const ETIKET = {
  rol: { Admin: "Yazılım yöneticisi", Baskan: "Şube başkanı", Sekreter: "Sekreter", DepoSorumlusu: "Depo sorumlusu", Sayman: "Sayman", SahaPersoneli: "Saha personeli" },
  personel: { Daimi: "Daimi personel", Gonullu: "Gönüllü", DisPersonel: "Dış personel" },
  gorev: { Atandi: "Atandı", Ustlenildi: "Üstlenildi", Basladi: "Yolda", Tamamlandi: "Tamamlandı", Iptal: "İptal" },
  gorevRenk: { Atandi: "gri", Ustlenildi: "sari", Basladi: "mavi", Tamamlandi: "yesil", Iptal: "kirmizi" },
  basvuru: { Bekliyor: "Bekliyor", Onaylandi: "Onaylandı", Reddedildi: "Reddedildi" },
  stok: { Giris: "Giriş", Cikis: "Çıkış", Sayim: "Sayım" },
  cagri: { KanBagisi: "Kan bağışı", Afet: "Afet" },
  yanit: { Geliyorum: "Geliyorum", Yolda: "Yolda", Vardim: "Vardım", Gelemiyorum: "Gelemiyorum" },
  toplanti: { YonetimKurulu: "Yönetim Kurulu", GenelKurul: "Genel Kurul", Gonullu: "Gönüllü toplantısı", DivanDenetim: "Divan / Denetim Kurulu" },
  yazi: { Stant: "Stant izni", KanKampanyasi: "Kan kampanyası", OzelGun: "Özel gün", YardimDagitim: "Yardım dağıtımı", Diger: "Diğer" },
  yaziDurum: { Taslak: "Taslak", ImzaBekliyor: "İmza bekliyor", Gonderildi: "Gönderildi", IzinVerildi: "İzin verildi", Reddedildi: "Reddedildi" },
  evrakDurum: { Kayitli: "Kayıtlı", Havalede: "Havalede", Cevaplandi: "Cevaplandı", Kapandi: "Kapandı" },
  ivedilik: { Normal: "Normal", Ivedi: "İvedi", CokIvedi: "Çok ivedi" },
  hesap: { Kasa: "Kasa", Banka: "Banka" },
  kayit: { Gelir: "Gelir", Gider: "Gider", Virman: "Virman" },
  odeme: { Nakit: "Nakit", Havale: "Havale / EFT", KrediKarti: "Kredi kartı", Cek: "Çek" },
};
const etiket = (tur, d) => ETIKET[tur]?.[d] ?? d ?? "";
const rozet = (metin, renk = "gri") => `<span class="etiket ${renk}">${e(metin)}</span>`;
const KAN = ["0 Rh+", "0 Rh-", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-"];
const ILCELER = ["Aladağ", "Ceyhan", "Çukurova", "Feke", "İmamoğlu", "Karaisalı", "Karataş", "Kozan", "Pozantı", "Saimbeyli", "Sarıçam", "Seyhan", "Tufanbeyli", "Yumurtalık", "Yüreğir"];

// ===================== Oturum ve sunucu =====================
let oturum = null;
try { oturum = JSON.parse(sessionStorage.getItem("panelOturum") || "null"); } catch { oturum = null; }
const OFIS = ["Admin", "Baskan", "Sekreter", "DepoSorumlusu", "Sayman"];
const rol = () => oturum?.kullanici?.rol;
const Yetki = {
  yonetici: () => ["Admin", "Baskan"].includes(rol()),
  gorevYonetim: () => ["Admin", "Baskan", "Sekreter"].includes(rol()),
  depo: () => ["Admin", "Baskan", "Sekreter", "DepoSorumlusu"].includes(rol()),
  muhasebe: () => ["Admin", "Baskan", "Sekreter", "Sayman"].includes(rol()),
  maliOnay: () => ["Admin", "Baskan"].includes(rol()),
  sayman: () => rol() === "Sayman",
};

async function api(yol, ayar = {}) {
  const h = { ...(ayar.headers || {}) };
  let govde;
  if (ayar.form) govde = ayar.form;
  else if (ayar.body !== undefined) { h["Content-Type"] = "application/json"; govde = JSON.stringify(ayar.body); }
  if (oturum?.token) h.Authorization = "Bearer " + oturum.token;
  let r;
  try { r = await fetch(yol, { method: ayar.method || (govde ? "POST" : "GET"), headers: h, body: govde }); }
  catch { throw new Error("Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin."); }
  if (r.status === 401 && oturum) { cikisYap("Oturum süreniz doldu, lütfen tekrar giriş yapın."); throw new Error("Oturum kapandı"); }
  if (ayar.blob && r.ok) return r.blob();
  const v = r.status === 204 ? null : await r.json().catch(() => null);
  if (!r.ok) {
    if (r.status === 403 && oturum) throw new Error("Bu işlem için yetkiniz yok.");
    if (r.status === 429) throw new Error("Çok fazla deneme yapıldı. Birkaç dakika sonra tekrar deneyin.");
    if (v?.errors) throw new Error(Object.values(v.errors).flat().join(" "));
    throw new Error(v?.detail || v?.title || "İşlem yapılamadı (" + r.status + ").");
  }
  return v;
}
const apiGet = yol => api(yol);
const apiPost = (yol, body = {}) => api(yol, { method: "POST", body });
const apiPut = (yol, body) => api(yol, { method: "PUT", body });
const apiDel = yol => api(yol, { method: "DELETE" });
const dosyaYukle = (yol, dosya, ad = "dosya") => { const f = new FormData(); f.append(ad, dosya, dosya.name || "dosya"); return api(yol, { method: "POST", form: f }); };
const blobUrlOnbellek = new Map();
async function blobUrl(yol) {
  if (blobUrlOnbellek.has(yol)) return blobUrlOnbellek.get(yol);
  const b = await api(yol, { blob: true });
  const u = URL.createObjectURL(b);
  blobUrlOnbellek.set(yol, u);
  return u;
}
async function dosyaAc(yol) {
  const w = window.open("", "_blank");
  try { const u = await blobUrl(yol); if (w) w.location = u; else location.href = u; }
  catch (x) { if (w) w.close(); balon(x.message, "kotu"); }
}
function dosyaSec(kabul = "application/pdf,image/jpeg,image/png") {
  return new Promise(coz => {
    const i = document.createElement("input"); i.type = "file"; i.accept = kabul;
    i.onchange = () => coz(i.files[0] || null); i.click();
  });
}

// Yakalanmayan hatalar kullanıcıya balonla gösterilir
addEventListener("unhandledrejection", ev => { const m = ev.reason?.message; if (m && m !== "Oturum kapandı") balon(m, "kotu"); });

// ===================== Bildirim balonu =====================
function balon(metin, tur = "") {
  const d = document.createElement("div"); d.className = tur; d.textContent = metin;
  $("#balon").appendChild(d); setTimeout(() => d.remove(), 3800);
}

// ===================== Pencereler =====================
const pencereYigini = [];
function pencere(html, { genislik = "", kapatilir = true } = {}) {
  const kap = document.createElement("div");
  kap.className = "perde";
  kap.innerHTML = `<div class="pen ${genislik}">${kapatilir ? '<button class="kapat-x" aria-label="Kapat">×</button>' : ""}${html}</div>`;
  $("#pencere").appendChild(kap);
  const p = $(".pen", kap);
  p.kapat = () => { kap.remove(); const i = pencereYigini.indexOf(p); if (i >= 0) pencereYigini.splice(i, 1); };
  pencereYigini.push(p);
  if (kapatilir) {
    $(".kapat-x", p).onclick = p.kapat;
    kap.onmousedown = ev => { if (ev.target === kap) p.kapat(); };
  }
  setTimeout(() => $("input:not([type=checkbox]):not([readonly]),select,textarea", p)?.focus(), 30);
  return p;
}
addEventListener("keydown", ev => { if (ev.key === "Escape" && pencereYigini.length) pencereYigini[pencereYigini.length - 1].kapat(); });
const pmesaj = (p, tur, metin) => { const y = $(".pm", p); if (y) y.innerHTML = metin ? `<div class="mesaj ${tur}">${e(metin)}</div>` : ""; };

function bilgiKutusu(baslik, metin, tur = "u") {
  return new Promise(coz => {
    const p = pencere(`<h3>${e(baslik)}</h3><div class="mesaj ${tur}" style="white-space:pre-line">${e(metin)}</div><div class="alt"><button class="btn" data-t>Tamam</button></div>`);
    $("[data-t]", p).onclick = () => { p.kapat(); coz(); };
  });
}
function onayla(metin, { baslik = "Emin misiniz?", evet = "Evet", tehlikeli = false } = {}) {
  return new Promise(coz => {
    const p = pencere(`<h3>${e(baslik)}</h3><p style="white-space:pre-line">${e(metin)}</p><div class="alt"><button class="btn ikincil" data-h>Vazgeç</button><button class="btn" data-e ${tehlikeli ? "" : ""}>${e(evet)}</button></div>`);
    $("[data-h]", p).onclick = () => { p.kapat(); coz(false); };
    $("[data-e]", p).onclick = () => { p.kapat(); coz(true); };
  });
}
function sor(baslik, etiketMetni, { deger = "", zorunlu = true, cokSatir = false, aciklama = "" } = {}) {
  return new Promise(coz => {
    const p = pencere(`<h3>${e(baslik)}</h3>${aciklama ? `<p>${e(aciklama)}</p>` : ""}<div class="pm"></div>
      <label><span>${e(etiketMetni)}</span>${cokSatir ? `<textarea rows="3">${e(deger)}</textarea>` : `<input value="${e(deger)}">`}</label>
      <div class="alt"><button class="btn ikincil" data-h>Vazgeç</button><button class="btn" data-e>Tamam</button></div>`);
    $("[data-h]", p).onclick = () => { p.kapat(); coz(null); };
    $("[data-e]", p).onclick = () => {
      const v = $("input,textarea", p).value.trim();
      if (zorunlu && !v) return pmesaj(p, "h", "Bu alan boş bırakılamaz.");
      p.kapat(); coz(v);
    };
  });
}

/* Form penceresi.
   alanlar: [{ ad, etiket, tur: metin|sayi|para|tarih|tarihSaat|secim|onay|alan|eposta|tel|baslik, secenekler:[[deger,etiket]]|[deger], zorunlu, genis, ipucu, salt }] */
function formHtml(alanlar, v = {}) {
  return `<div class="form-izgara">${alanlar.map(a => {
    if (a.tur === "baslik") return `<div class="form-baslik">${e(a.etiket)}</div>`;
    const d = v[a.ad] ?? a.varsayilan ?? "";
    const gen = a.genis ? " genis" : "";
    const ro = a.salt ? " readonly" : "";
    if (a.tur === "onay") return `<label class="onay${gen}"><input type="checkbox" name="${a.ad}" ${d ? "checked" : ""}${a.salt ? " disabled" : ""}><span>${e(a.etiket)}</span></label>`;
    let g;
    if (a.tur === "secim") {
      const sec = (typeof a.secenekler === "function" ? a.secenekler() : a.secenekler).map(o => Array.isArray(o) ? o : [o, o]);
      g = `<select name="${a.ad}"${a.salt ? " disabled" : ""}>${a.bosSecenek !== undefined ? `<option value="">${e(a.bosSecenek)}</option>` : ""}${sec.map(([k, t]) => `<option value="${e(k)}" ${String(k) === String(d ?? "") ? "selected" : ""}>${e(t)}</option>`).join("")}</select>`;
    } else if (a.tur === "alan") g = `<textarea name="${a.ad}" rows="${a.satir || 3}"${ro}>${e(d)}</textarea>`;
    else {
      const tip = { sayi: "text", para: "text", tarih: "date", tarihSaat: "datetime-local", eposta: "email", tel: "tel", sifre: "password" }[a.tur] || "text";
      let deger = d;
      if (a.tur === "tarih" && d) deger = String(d).slice(0, 10);
      if (a.tur === "tarihSaat" && d) { const t = new Date(d); deger = new Date(t.getTime() - t.getTimezoneOffset() * 60000).toISOString().slice(0, 16); }
      if ((a.tur === "para" || a.tur === "sayi") && d !== "" && d !== null) deger = String(d).replace(".", ",");
      g = `<input name="${a.ad}" type="${tip}" value="${e(deger)}"${a.tur === "sayi" || a.tur === "para" ? ' inputmode="decimal"' : ""}${a.uzunluk ? ` maxlength="${a.uzunluk}"` : ""}${a.yerTutucu ? ` placeholder="${e(a.yerTutucu)}"` : ""}${ro}>`;
    }
    return `<label class="${gen.trim()}"><span>${e(a.etiket)}${a.zorunlu ? " *" : ""}</span>${g}${a.ipucu ? `<small style="color:var(--s);font-size:12.5px">${e(a.ipucu)}</small>` : ""}</label>`;
  }).join("")}</div>`;
}
function formOku(p, alanlar) {
  const v = {}, h = [];
  for (const a of alanlar) {
    if (a.tur === "baslik") continue;
    const el = $(`[name="${a.ad}"]`, p);
    if (!el) continue;
    let d;
    if (a.tur === "onay") d = el.checked;
    else {
      d = el.value.trim();
      if (d === "") d = null;
      else if (a.tur === "sayi" || a.tur === "para") { const n = sayiCoz(d); if (Number.isNaN(n)) h.push(`${a.etiket}: sayı girin.`); d = n; }
      else if (a.tur === "tarihSaat") d = new Date(d).toISOString();
      else if (a.tamsayi) d = parseInt(d, 10);
    }
    if (a.zorunlu && (d === null || d === "")) h.push(`${a.etiket} boş bırakılamaz.`);
    v[a.ad] = d;
  }
  return { v, h };
}
function formPenceresi({ baslik, alanlar, deger = {}, kaydet, genislik = "genis", ustHtml = "", dugme = "Kaydet", ekDugmeler = "" }) {
  return new Promise(coz => {
    const p = pencere(`<h3>${e(baslik)}</h3>${ustHtml}<div class="pm"></div><form novalidate>${formHtml(alanlar, deger)}
      <div class="alt">${ekDugmeler}<span style="flex:1"></span><button type="button" class="btn ikincil" data-h>Vazgeç</button><button class="btn" data-k>${e(dugme)}</button></div></form>`, { genislik });
    $("[data-h]", p).onclick = () => { p.kapat(); coz(null); };
    $("form", p).onsubmit = async ev => {
      ev.preventDefault();
      const { v, h } = formOku(p, alanlar);
      if (h.length) return pmesaj(p, "h", h.join(" "));
      const b = $("[data-k]", p); b.disabled = true;
      try { const s = await kaydet(v, p); p.kapat(); coz(s ?? true); }
      catch (x) { pmesaj(p, "h", x.message); p.scrollTop = 0; b.disabled = false; }
    };
    p.form = $("form", p);
  });
}

// ===================== Tablo =====================
/* sutunlar: [{ b: başlık, d: satır => html (kaçışlı), sag: bool, yazdir: satır => düz metin }] */
function tablo(alan, { sutunlar, satirlar, tikla, bos = "Kayıt yok.", satirSinifi, sayac = true, sinir = 1000 }) {
  const gorunen = satirlar.slice(0, sinir);
  alan.innerHTML = satirlar.length ? `<div class="kart tablo"><table><thead><tr>${sutunlar.map(s => `<th class="${s.sag ? "sag" : ""}">${e(s.b)}</th>`).join("")}</tr></thead>
    <tbody>${gorunen.map((x, i) => `<tr data-i="${i}" class="${tikla ? "tik " : ""}${satirSinifi ? satirSinifi(x) || "" : ""}">${sutunlar.map(s => `<td class="${s.sag ? "sag" : ""}">${s.d(x) ?? ""}</td>`).join("")}</tr>`).join("")}</tbody></table></div>
    ${sayac ? `<div class="sayac">${sayi(satirlar.length)} kayıt${satirlar.length > sinir ? ` · ilk ${sinir} gösteriliyor` : ""}</div>` : ""}` : `<div class="kart bos">${e(bos)}</div>`;
  if (tikla) $$("tbody tr", alan).forEach(tr => tr.onclick = ev => { if (ev.target.closest("button,a,input")) return; Promise.resolve().then(() => tikla(gorunen[+tr.dataset.i])).catch(x => balon(x.message, "kotu")); });
  return gorunen;
}

// ===================== Yazdırma =====================
function yazdir(baslik, govde, { yatay = false } = {}) {
  const w = window.open("", "_blank");
  if (!w) return balon("Açılır pencere engellendi. Tarayıcıda bu siteye izin verin.", "kotu");
  w.document.write(`<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><title>${e(baslik)}</title><style>
    @page{size:A4 ${yatay ? "landscape" : "portrait"};margin:14mm}
    body{font-family:"Segoe UI",system-ui,sans-serif;color:#1F1A1B;font-size:11.5pt;margin:0}
    .bas{display:flex;align-items:center;gap:12px;border-bottom:2px solid #B3122B;padding-bottom:8px;margin-bottom:14px}
    .bas img{height:46px}.bas b{font-size:13pt;display:block}.bas small{color:#6E6466}
    h1{font-size:15pt;margin:0 0 4px}h2{font-size:12.5pt;margin:16px 0 6px;color:#B3122B}
    table{width:100%;border-collapse:collapse;font-size:10pt}th,td{border:1px solid #CFC8C5;padding:5px 7px;text-align:left;vertical-align:top}
    th{background:#F5F3F1}td.sag,th.sag{text-align:right}
    .alt{margin-top:18px;font-size:8.5pt;color:#6E6466;border-top:1px solid #E6E0DE;padding-top:6px;display:flex;justify-content:space-between}
    .imzalar{display:flex;justify-content:space-around;margin-top:50px;text-align:center}.imzalar div{min-width:180px;border-top:1px solid #1F1A1B;padding-top:4px}
    dl{display:grid;grid-template-columns:170px 1fr;gap:4px 12px;margin:0}dt{color:#6E6466}dd{margin:0;font-weight:600}
    .yazi{white-space:pre-wrap;line-height:1.6}
  </style></head><body>
  <div class="bas"><img src="${location.origin}/logo.png"><div><b>Türk Kızılay Adana Çukurova Şubesi</b><small>${e(baslik)}</small></div></div>
  ${govde}
  <div class="alt"><span>Çukurova Gönüllü · © Ay Yazılım tarafından yapılmıştır · Tüm hakları saklıdır</span><span>${new Date().toLocaleString("tr-TR")} · ${e(oturum?.kullanici?.adSoyad || "")}</span></div>
  <script>window.onload=()=>setTimeout(()=>print(),300)<\/script></body></html>`);
  w.document.close();
}
function tabloYazdir(baslik, sutunlar, satirlar, { aciklama = "", yatay } = {}) {
  const duz = (s, x) => s.yazdir ? e(s.yazdir(x)) : (s.d(x) ?? "");
  yazdir(baslik, `<h1>${e(baslik)}</h1>${aciklama ? `<p>${e(aciklama)}</p>` : ""}
    <table><thead><tr>${sutunlar.map(s => `<th class="${s.sag ? "sag" : ""}">${e(s.b)}</th>`).join("")}</tr></thead>
    <tbody>${satirlar.map(x => `<tr>${sutunlar.map(s => `<td class="${s.sag ? "sag" : ""}">${duz(s, x)}</td>`).join("")}</tr>`).join("")}</tbody></table>
    <p style="font-size:9pt;color:#6E6466">${satirlar.length} kayıt</p>`, { yatay: yatay ?? sutunlar.length > 6 });
}
function csvIndir(ad, sutunlar, satirlar) {
  const duz = (s, x) => { const v = s.yazdir ? s.yazdir(x) : String(s.d(x) ?? "").replace(/<[^>]+>/g, " ").replace(/\s+/g, " ").trim(); return '"' + String(v).replace(/&amp;/g, "&").replace(/"/g, '""') + '"'; };
  const metin = "﻿" + [sutunlar.map(s => '"' + s.b + '"').join(";"), ...satirlar.map(x => sutunlar.map(s => duz(s, x)).join(";"))].join("\r\n");
  const a = document.createElement("a"); a.href = URL.createObjectURL(new Blob([metin], { type: "text/csv;charset=utf-8" })); a.download = ad + ".csv"; a.click();
}

// ===================== Modüller ve kabuk =====================
const Modul = {
  liste: [],
  ekle(m) { this.liste.push(m); },
  bul(id) { return this.liste.find(m => m.id === id); },
};
const GRUPLAR = ["Genel", "Saha", "Kurumsal", "Mali ve raporlar", "Yönetim"];
let aktifModul = null, yenilemeZamanlayici = null;
const yenilemeKur = (fn, ms) => { clearInterval(yenilemeZamanlayici); yenilemeZamanlayici = setInterval(() => { if (!document.hidden && !pencereYigini.length) fn(); }, ms); };

function menuCiz(rozetler = {}) {
  const gorunur = Modul.liste.filter(m => !m.gorunur || m.gorunur());
  $("#menuListe").innerHTML = GRUPLAR.map(g => {
    const l = gorunur.filter(m => m.grup === g);
    return l.length ? `<div class="grup">${e(g)}</div>` + l.map(m => `<a href="#/${m.id}" data-m="${m.id}" class="${aktifModul === m.id ? "s" : ""}"><span class="i">${m.ikon}</span>${e(m.ad)}${rozetler[m.id] ? `<span class="rozet">${rozetler[m.id]}</span>` : ""}</a>`).join("") : "";
  }).join("");
}
async function rotaIsle() {
  if (!oturum) return;
  const [id, ...param] = location.hash.replace(/^#\/?/, "").split("/");
  let m = Modul.bul(id);
  if (!m || (m.gorunur && !m.gorunur())) m = Modul.liste.find(x => !x.gorunur || x.gorunur());
  aktifModul = m.id;
  $$("#menuListe a").forEach(a => a.classList.toggle("s", a.dataset.m === m.id));
  $("#ustBaslik").textContent = m.ad;
  document.title = m.ad + " · Şube Paneli";
  $("#uygulama").classList.remove("menu-acik");
  clearInterval(yenilemeZamanlayici);
  const alan = $("#icerik");
  alan.innerHTML = `<div class="yuk">Yükleniyor…</div>`;
  try { await m.ac(alan, param.map(decodeURIComponent)); }
  catch (x) { if (x.message !== "Oturum kapandı" && aktifModul === m.id) alan.innerHTML = `<div class="mesaj h">${e(x.message)}</div>`; }
  scrollTo(0, 0);
}
const git = yol => { if (location.hash === "#/" + yol) rotaIsle(); else location.hash = "#/" + yol; };
function sayfaBasligi(baslik, not = "", sag = "") {
  return `<div class="ust"><div><h2>${e(baslik)}</h2>${not ? `<div class="not">${not}</div>` : ""}</div><div class="sag">${sag}</div></div>`;
}
const tile = (et, d, a, uyari) => `<div class="tile${uyari ? " uyari" : ""}"><div class="e">${e(et)}</div><div class="d">${sayi(d)}</div><div class="a">${e(a)}</div></div>`;
const tileTl = (et, d, a, uyari) => `<div class="tile${uyari ? " uyari" : ""}"><div class="e">${e(et)}</div><div class="d" style="font-size:24px">${tl(d)}</div><div class="a">${e(a)}</div></div>`;
function icSekmeler(alan, sekmeler, aktif, sec) {
  alan.innerHTML = `<div class="ic-sekme">${sekmeler.map(([k, a]) => `<button data-k="${k}" class="${k === aktif ? "s" : ""}">${a}</button>`).join("")}</div><div class="ic-alan"></div>`;
  $$(".ic-sekme button", alan).forEach(b => b.onclick = () => { $$(".ic-sekme button", alan).forEach(x => x.classList.toggle("s", x === b)); sec(b.dataset.k, $(".ic-alan", alan)); });
  sec(aktif, $(".ic-alan", alan));
}

// ===================== Giriş =====================
let dogrulamaId = null;
const gmesaj = (tur, metin) => { $("#girisMesaj").innerHTML = metin ? `<div class="mesaj ${tur}">${e(metin)}</div>` : ""; };
$("#sifreAdim").onsubmit = async ev => {
  ev.preventDefault();
  const f = ev.target, b = $("button", f);
  b.disabled = true; gmesaj("", "");
  try {
    const v = await apiPost("/api/auth/giris", { kullaniciAdi: f.ad.value.trim(), sifre: f.sifre.value });
    if (v.dogrulamaGerekli) {
      dogrulamaId = v.dogrulamaId;
      $("#kodEposta").textContent = v.eposta;
      f.classList.add("gizli"); $("#kodAdim").classList.remove("gizli");
      $("#kodAdim").kod.value = ""; $("#kodAdim").kod.focus();
    } else girisTamam(v);
  } catch (x) { gmesaj("h", x.message); }
  b.disabled = false;
};
$("#kodAdim").onsubmit = async ev => {
  ev.preventDefault();
  const f = ev.target, b = $("button", f);
  b.disabled = true; gmesaj("", "");
  try { girisTamam(await apiPost("/api/auth/dogrula", { dogrulamaId, kod: f.kod.value.trim() })); }
  catch (x) { gmesaj("h", x.message); f.kod.select(); }
  b.disabled = false;
};
$("#kodAdim").kod.oninput = ev => { ev.target.value = ev.target.value.replace(/\D/g, ""); if (ev.target.value.length === 6) $("#kodAdim").requestSubmit(); };
$("#geri").onclick = () => { $("#kodAdim").classList.add("gizli"); $("#sifreAdim").classList.remove("gizli"); gmesaj("", ""); };
$("#yeniden").onclick = async () => {
  try { const v = await apiPost("/api/auth/kod-yeniden", { dogrulamaId }); gmesaj("i", "Yeni kod " + v.eposta + " adresine gönderildi."); }
  catch (x) { gmesaj("h", x.message); }
};
// ---- Şifremi unuttum ----
let sifreKodId = null;
const girisAdimi = id => ["sifreAdim", "kodAdim", "unuttumAdim", "yeniSifreAdim"].forEach(x => $("#" + x).classList.toggle("gizli", x !== id));
$("#unuttum").onclick = () => { $("#unuttumAdim").ad.value = $("#sifreAdim").ad.value.trim(); gmesaj("", ""); girisAdimi("unuttumAdim"); $("#unuttumAdim").ad.focus(); };
$$("[data-geri]").forEach(b => b.onclick = () => { gmesaj("", ""); girisAdimi("sifreAdim"); });
$("#unuttumAdim").onsubmit = async ev => {
  ev.preventDefault();
  const f = ev.target, b = $("button.btn", f), ad = f.ad.value.trim();
  if (!ad) return gmesaj("h", "Kullanıcı adınızı yazın.");
  b.disabled = true; gmesaj("", "");
  try {
    const v = await apiPost("/api/auth/sifre-unuttum", { kullaniciAdi: ad });
    sifreKodId = v.dogrulamaId; $("#ysEposta").textContent = v.eposta;
    $("#yeniSifreAdim").reset(); girisAdimi("yeniSifreAdim"); $("#yeniSifreAdim").kod.focus();
  } catch (x) { gmesaj("h", x.message); }
  b.disabled = false;
};
$("#ysYeniden").onclick = async () => {
  try { const v = await apiPost("/api/auth/kod-yeniden", { dogrulamaId: sifreKodId }); gmesaj("i", "Yeni kod " + v.eposta + " adresine gönderildi."); }
  catch (x) { gmesaj("h", x.message); }
};
$("#yeniSifreAdim").kod.oninput = ev => { ev.target.value = ev.target.value.replace(/\D/g, ""); };
$("#yeniSifreAdim").onsubmit = async ev => {
  ev.preventDefault();
  const f = ev.target, b = $("button.btn", f);
  if (f.kod.value.length !== 6) return gmesaj("h", "E-postanıza gelen 6 haneli kodu yazın.");
  if (f.s1.value.length < 8) return gmesaj("h", "Yeni şifre en az 8 karakter olmalı.");
  if (f.s1.value !== f.s2.value) return gmesaj("h", "Şifreler aynı değil.");
  b.disabled = true;
  try {
    const v = await apiPost("/api/auth/sifre-yenile", { dogrulamaId: sifreKodId, kod: f.kod.value, yeniSifre: f.s1.value });
    girisAdimi("sifreAdim"); $("#sifreAdim").ad.value = v.kullaniciAdi; $("#sifreAdim").sifre.value = ""; $("#sifreAdim").sifre.focus();
    gmesaj("i", "Şifreniz yenilendi. Yeni şifrenizle giriş yapın.");
  } catch (x) { gmesaj("h", x.message); }
  b.disabled = false;
};

function girisTamam(v) {
  if (!OFIS.includes(v.kullanici.rol)) {
    gmesaj("u", "Saha personeli bu paneli kullanamaz. Görevleriniz için Çukurova Gönüllü telefon uygulamasını kullanın.");
    $("#geri").click();
    return;
  }
  oturum = { token: v.token, kullanici: v.kullanici };
  sessionStorage.setItem("panelOturum", JSON.stringify(oturum));
  $("#sifreAdim").reset();
  kabukBaslat();
  if (v.uyari) setTimeout(() => bilgiKutusu("Güvenlik", v.uyari), 300);
  if (v.kullanici.sifreDegismeli) setTimeout(sifreDegistirPenceresi, 400);
}
function cikisYap(not) {
  oturum = null; sessionStorage.removeItem("panelOturum");
  clearInterval(yenilemeZamanlayici);
  $$("#pencere .perde").forEach(x => x.remove()); pencereYigini.length = 0;
  blobUrlOnbellek.forEach(u => URL.revokeObjectURL(u)); blobUrlOnbellek.clear();
  $("#uygulama").classList.add("gizli"); $("#girisEkran").classList.remove("gizli");
  girisAdimi("sifreAdim");
  gmesaj("u", not || "");
}
function sifreDegistirPenceresi() {
  formPenceresi({
    baslik: "Şifre değiştir", genislik: "",
    alanlar: [{ ad: "eski", etiket: "Mevcut şifre", tur: "sifre", zorunlu: true, genis: true }, { ad: "yeni", etiket: "Yeni şifre (en az 8 karakter)", tur: "sifre", zorunlu: true, genis: true }, { ad: "yeni2", etiket: "Yeni şifre (tekrar)", tur: "sifre", zorunlu: true, genis: true }],
    kaydet: async v => {
      if (v.yeni !== v.yeni2) throw new Error("Yeni şifreler aynı değil.");
      await apiPost("/api/auth/sifre-degistir", { eskiSifre: v.eski, yeniSifre: v.yeni });
      balon("Şifreniz değiştirildi.");
    },
  });
}
$("#cikis").onclick = () => cikisYap("Çıkış yapıldı.");
$("#sifreDegistir").onclick = sifreDegistirPenceresi;
$("#menuAc").onclick = () => $("#uygulama").classList.add("menu-acik");
$("#menuPerde").onclick = () => $("#uygulama").classList.remove("menu-acik");
addEventListener("hashchange", rotaIsle);

async function rozetleriGuncelle() {
  const r = {};
  try { if (!Yetki.sayman()) { const b = await apiGet("/api/basvurular?durum=Bekliyor"); r.basvurular = b.length || 0; } } catch { }
  try { if (Yetki.gorevYonetim()) { const s = await apiGet("/api/evraklar/ozet"); r.evrak = (s.banaHavale || 0) + (s.geciken || 0); } } catch { }
  try { if (Yetki.gorevYonetim()) { const s = await apiGet("/api/mesajlar/sayi"); r.mesajlar = s.yeni || 0; } } catch { }
  menuCiz(r);
}
function kabukBaslat() {
  $("#girisEkran").classList.add("gizli"); $("#uygulama").classList.remove("gizli");
  const k = oturum.kullanici;
  $("#kisiAd").textContent = k.adSoyad;
  $("#kisiRol").textContent = etiket("rol", k.rol);
  $("#av").textContent = basHarf(k.adSoyad);
  if (k.fotoVar) blobUrl(`/api/kullanicilar/${k.id}/foto`).then(u => { $("#av").innerHTML = `<img src="${u}" alt="">`; }).catch(() => { });
  menuCiz();
  rozetleriGuncelle();
  rotaIsle();
}
