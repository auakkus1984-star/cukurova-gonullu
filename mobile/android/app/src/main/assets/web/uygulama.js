/* Çukurova Gönüllü — Android uygulaması arayüzü (Raks&Ay Yazılım) */
"use strict";

const $ = (s, k = document) => k.querySelector(s);
const $$ = (s, k = document) => Array.from(k.querySelectorAll(s));
const kok = $("#uygulama");
const Telefon = window.Telefon || {
  oturumKaydet() {}, oturumKapat() {}, goruldu() {}, titret() {}, surum() { return "web"; },
};

// ---------------- Yardımcılar ----------------
const e = s => String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);

function tarih(d, saatli = true) {
  if (!d) return "";
  const o = { day: "numeric", month: "long" };
  if (saatli) Object.assign(o, { hour: "2-digit", minute: "2-digit" });
  return new Date(d).toLocaleString("tr-TR", o);
}
function once(d) {
  const dk = Math.round((Date.now() - new Date(d)) / 60000);
  if (dk < 1) return "az önce";
  if (dk < 60) return dk + " dk önce";
  if (dk < 60 * 24) return Math.round(dk / 60) + " saat önce";
  return tarih(d, false);
}
function miktar(m) { return Number(m).toLocaleString("tr-TR", { maximumFractionDigits: 2 }); }
function yeniId() {
  if (crypto.randomUUID) return crypto.randomUUID();
  const b = crypto.getRandomValues(new Uint8Array(16));
  b[6] = (b[6] & 15) | 64; b[8] = (b[8] & 63) | 128;
  const h = Array.from(b, x => x.toString(16).padStart(2, "0")).join("");
  return `${h.slice(0, 8)}-${h.slice(8, 12)}-${h.slice(12, 16)}-${h.slice(16, 20)}-${h.slice(20)}`;
}
const yukleniyor = (m = "Yükleniyor…") => `<div class="yukleniyor"><div class="donen"></div>${e(m)}</div>`;

let balonZaman;
function balon(metin, tur = "") {
  const b = $("#balon");
  b.textContent = metin;
  b.className = "goster " + tur;
  clearTimeout(balonZaman);
  balonZaman = setTimeout(() => (b.className = ""), 3500);
}

// Şube başkanımızın gönüllülere mesajı (giriş yaptıktan sonra altta kayar)
const BASKAN_MESAJI = `🩸 İyi ki varsın <b>KAN</b> dostum, <b>SENİNLE TAMAMLANDIK…</b> Aramıza hoş geldin! ❤️ — <b>Yıldıray ÖZBEK</b>, Türk Kızılay Adana Çukurova Şube Başkanı`;

const ROLLER = { Admin: "Sistem Yöneticisi", Baskan: "Şube Başkanı", Sekreter: "Sekreter", DepoSorumlusu: "Depo Sorumlusu", SahaPersoneli: "Saha Personeli" };
const DURUMLAR = { Atandi: "Yeni görev", Ustlenildi: "Üstlenildi", Basladi: "Teslimatta", Tamamlandi: "Tamamlandı", Iptal: "İptal" };
const CAGRI_TIPI = { KanBagisi: "Kan bağışı", Afet: "Afet · toplanma" };
const ILCELER = ["Aladağ", "Ceyhan", "Çukurova", "Feke", "İmamoğlu", "Karaisalı", "Karataş", "Kozan", "Pozantı", "Saimbeyli", "Sarıçam", "Seyhan", "Tufanbeyli", "Yumurtalık", "Yüreğir"];
const KAN_GRUPLARI = ["0 Rh+", "0 Rh-", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-"];
const YETENEKLER = ["İlk yardım", "Sağlık personeli", "Ehliyet (B)", "Ehliyet (C/D)", "Depo · lojistik", "Aşçılık", "Psikososyal destek", "Tercümanlık", "Arama kurtarma", "Bilişim", "Kan bağışçısı", "Öğretmenlik"];

// ---------------- Oturum ----------------
const Oturum = {
  get token() { return localStorage.getItem("token"); },
  get kullanici() { try { return JSON.parse(localStorage.getItem("kullanici") || "null"); } catch { return null; } },
  set kullanici(k) { localStorage.setItem("kullanici", JSON.stringify(k)); },
  kaydet(token, k) {
    localStorage.setItem("token", token);
    this.kullanici = k;
    localStorage.setItem("sonKullaniciAdi", k.kullaniciAdi);
    Telefon.oturumKaydet(token);
  },
  kapat() {
    localStorage.removeItem("token");
    localStorage.removeItem("kullanici");
    Telefon.oturumKapat();
  },
};

// ---------------- Sunucu ----------------
async function api(yol, { yontem = "GET", govde, form } = {}) {
  const basliklar = { Accept: "application/json" };
  if (Oturum.token) basliklar.Authorization = "Bearer " + Oturum.token;
  let body;
  if (form) body = form;
  else if (govde !== undefined) { basliklar["Content-Type"] = "application/json"; body = JSON.stringify(govde); }

  let c;
  try {
    c = await fetch(yol, { method: yontem, headers: basliklar, body });
  } catch {
    const h = new Error("İnternet bağlantısı yok. Bağlantınızı kontrol edip tekrar deneyin.");
    h.ag = true;
    throw h;
  }
  if (c.status === 401 && Oturum.token) {
    Oturum.kapat();
    git("#/giris", true);
    throw new Error("Oturum süreniz doldu, lütfen tekrar giriş yapın.");
  }
  const metin = await c.text();
  let veri = null;
  try { veri = metin ? JSON.parse(metin) : null; } catch { /* düz metin */ }
  if (!c.ok) {
    const h = new Error(hataMetni(veri, c.status));
    h.durum = c.status;
    throw h;
  }
  return veri;
}
function hataMetni(v, durum) {
  if (v && v.errors) return Object.values(v.errors).flat().join(" ");
  if (v && (v.detail || v.title)) return v.detail || v.title;
  return { 403: "Bu işlem için yetkiniz yok.", 404: "Kayıt bulunamadı.", 413: "Dosya çok büyük.", 429: "Çok fazla deneme yaptınız, biraz bekleyip tekrar deneyin." }[durum]
    || `Sunucu şu an cevap veremiyor (${durum}). Biraz sonra tekrar deneyin.`;
}

// ---------------- Çevrimdışı kuyruk ----------------
async function kuyrukGonder(k) {
  try {
    if (k.tur === "medya") {
      const f = new FormData();
      f.append("tip", k.tip);
      f.append("istemciId", k.id);
      if (k.cekimTarihi) f.append("cekimTarihi", k.cekimTarihi);
      f.append("dosya", k.blob, k.ad);
      await api(`/api/gorevler/${k.gorevId}/medya`, { yontem: "POST", form: f });
    } else {
      await api(`/api/gorevler/${k.gorevId}/tamamla`, { yontem: "POST", govde: k.govde });
    }
    return { tamam: true };
  } catch (h) {
    const tekrar = h.ag || !h.durum || h.durum >= 500 || h.durum === 408 || h.durum === 429;
    return tekrar ? { tamam: false, hata: h.message } : { kalici: true, hata: h.message };
  }
}

async function kuyruguIsle() {
  if (!Oturum.token) return { gonderilen: 0 };
  const s = await Kuyruk.isle(kuyrukGonder);
  await kuyrukSeridiGuncelle();
  if (s.gonderilen > 0 && !location.hash.startsWith("#/teslim/")) balon(`📤 ${s.gonderilen} bekleyen kayıt şubeye gönderildi.`, "iyi");
  return s;
}

async function kuyrukSeridiGuncelle() {
  const n = await Kuyruk.bekleyenSayisi();
  const s = $("#kuyrukSeridi");
  s.textContent = `📤 ${n} kayıt telefonda bekliyor · internet gelince otomatik gönderilecek`;
  s.classList.toggle("gizli", n === 0 || !Oturum.token);
}

// ---------------- Bildirim yoklama ----------------
const gorulenBildirimler = new Set();
let ilkYoklama = true;
async function yokla() {
  if (!Oturum.token) return;
  let liste;
  try { liste = await api("/api/bildirimler/benim"); } catch { return; }
  const okunmamis = liste.filter(b => !b.okundu);
  const acil = okunmamis.filter(b => b.tur === "KanBagisi" || b.tur === "Afet");
  sayiGoster("#bildirimSayi", okunmamis.length);
  sayiGoster("#cagriSayi", acil.length);
  for (const b of okunmamis) {
    if (gorulenBildirimler.has(b.id)) continue;
    gorulenBildirimler.add(b.id);
    Telefon.goruldu(b.id);
    if (!ilkYoklama) {
      Telefon.titret();
      balon((acil.includes(b) ? "🩸 " : "📦 ") + b.baslik, acil.includes(b) ? "kotu" : "");
      if (location.hash === "#/gorevler" && b.tur === "Gorev") yonlendir();
    }
  }
  ilkYoklama = false;
}
function sayiGoster(sec, n) {
  const el = $(sec);
  el.textContent = n > 9 ? "9+" : n;
  el.classList.toggle("gizli", n === 0);
}

// ---------------- Yönlendirme ----------------
const ROTALAR = [
  [/^#\/giris$/, girisEkrani],
  [/^#\/basvuru$/, basvuruEkrani],
  [/^#\/sifre$/, sifreEkrani],
  [/^#\/gorevler$/, gorevlerEkrani, "gorevler"],
  [/^#\/gorev\/([\w-]+)$/, gorevEkrani],
  [/^#\/teslim\/([\w-]+)$/, teslimEkrani],
  [/^#\/cagrilar$/, cagrilarEkrani, "cagrilar"],
  [/^#\/bildirimler$/, bildirimlerEkrani, "bildirimler"],
  [/^#\/profil$/, profilEkrani, "profil"],
];
let temizle = null;

function git(h, degistir = false) {
  if (location.hash === h) yonlendir();
  else if (degistir) location.replace(h);
  else location.hash = h;
}

async function yonlendir() {
  const h = location.hash || "#/";
  if (temizle) { try { temizle(); } catch { /* yok say */ } temizle = null; }
  const acikSayfa = /^#\/(giris|basvuru)$/.test(h);
  if (!Oturum.token && !acikSayfa) return git("#/giris", true);
  if (Oturum.token && Oturum.kullanici?.sifreDegismeli && h !== "#/sifre") return git("#/sifre", true);
  if (Oturum.token && (h === "#/" || h === "#/giris")) return git("#/gorevler", true);

  for (const [re, ekran, sekme] of ROTALAR) {
    const m = h.match(re);
    if (!m) continue;
    sekmeGoster(sekme);
    window.scrollTo(0, 0);
    try {
      temizle = (await ekran(...m.slice(1))) || null;
    } catch (h) {
      kok.innerHTML = `${ust("Bir sorun oldu", "", true)}<div class="sayfa"><div class="hata">${e(h.message)}</div>
        <button class="dugme" onclick="yonlendir()">Tekrar dene</button></div>`;
    }
    return;
  }
  git("#/gorevler", true);
}

function sekmeGoster(sekme) {
  const nav = $("#sekmeler");
  nav.classList.toggle("gizli", !sekme);
  const kayan = $("#kayanYazi");
  kayan.classList.toggle("gizli", !sekme);
  if (sekme) kayan.style.bottom = nav.offsetHeight + "px";
  kok.classList.toggle("sekmesiz", !sekme);
  $$("a", nav).forEach(a => a.classList.toggle("aktif", a.dataset.sekme === sekme));
}

function ust(baslik, sag = "", geri = false) {
  return `<header class="ust">${geri ? `<button class="geri" onclick="history.back()" aria-label="Geri">‹</button>` : ""}
    <h1>${e(baslik)}</h1>${sag}</header>`;
}

// =====================================================================
// GİRİŞ
// =====================================================================
async function girisEkrani() {
  kok.innerHTML = `
    <div class="giris-ust">
      <img src="img/logo-beyaz.png" alt="Türk Kızılay">
      <h1>Adana Çukurova Şubesi</h1>
      <p>Gönüllü ve Saha Yönetim Sistemi</p>
    </div>
    <form class="kart giris-kutu" id="f">
      <h2>Hoş geldiniz</h2>
      <p class="soluk" style="margin:0 0 14px">Şubenin size verdiği hesapla giriş yapın.</p>
      <div id="hata"></div>
      <label class="alan"><span>Kullanıcı adı</span>
        <input type="text" name="ad" autocomplete="username" autocapitalize="none" spellcheck="false" required></label>
      <label class="alan"><span>Şifre</span>
        <input type="password" name="sifre" autocomplete="current-password" required></label>
      <button class="dugme" id="gir">Giriş yap</button>
      <button type="button" class="dugme duz" id="unuttum">Şifremi unuttum</button>
    </form>
    <a class="gonullu-ol" href="#/basvuru">
      <div class="resim"></div>
      <div class="yazi"><b>Sen de gönüllü ol</b><br><span class="soluk">Başvuru formunu doldur, şubemiz seninle iletişime geçsin.</span></div>
    </a>
    <div class="altbilgi">kizilaycukurovagonullu.com.tr<br>Raks&amp;Ay Yazılım tarafından şubeye armağandır · Sürüm ${e(Telefon.surum())}</div>`;

  const f = $("#f");
  f.ad.value = localStorage.getItem("sonKullaniciAdi") || "";
  (f.ad.value ? f.sifre : f.ad).focus();
  $("#unuttum").onclick = () => balon("Şifrenizi şube yöneticinizden sıfırlamasını isteyin; size geçici şifre verilecek.");
  f.onsubmit = async ev => {
    ev.preventDefault();
    $("#hata").innerHTML = "";
    const d = $("#gir"); d.disabled = true; d.textContent = "Giriş yapılıyor…";
    try {
      const c = await api("/api/auth/giris", { yontem: "POST", govde: { kullaniciAdi: f.ad.value.trim(), sifre: f.sifre.value } });
      Oturum.kaydet(c.token, c.kullanici);
      ilkYoklama = true;
      yokla(); kuyruguIsle();
      git(c.kullanici.sifreDegismeli ? "#/sifre" : "#/gorevler", true);
    } catch (h) {
      $("#hata").innerHTML = `<div class="hata">${e(h.message)}</div>`;
      d.disabled = false; d.textContent = "Giriş yap";
    }
  };
}

// =====================================================================
// GÖNÜLLÜ BAŞVURUSU
// =====================================================================
function tcGecerli(tc) {
  if (!/^[1-9][0-9]{10}$/.test(tc)) return false;
  const r = tc.split("").map(Number);
  const tek = r[0] + r[2] + r[4] + r[6] + r[8], cift = r[1] + r[3] + r[5] + r[7];
  const on = ((tek * 7 - cift) % 10 + 10) % 10;
  return on === r[9] && (r.slice(0, 10).reduce((a, b) => a + b, 0) % 10) === r[10];
}

async function basvuruEkrani() {
  kok.innerHTML = `
    <div class="basvuru-foto">
      <button class="geri" onclick="history.back()" aria-label="Geri">‹</button>
      <div class="yazi"><h1>Sen de gönüllü ol</h1><p>Bir gülümseme, bir sıcak sarılma… İyilik birlikte büyür.</p></div>
    </div>
    <form class="sayfa" id="f" novalidate>
      <div id="hata"></div>
      <div class="kart">
        <h2>Kişisel bilgiler</h2>
        <label class="alan"><span>Ad soyad *</span><input type="text" name="adSoyad" autocomplete="name" required></label>
        <label class="alan"><span>T.C. kimlik no *</span><input type="tel" name="tc" inputmode="numeric" maxlength="11" required></label>
        <div class="iki">
          <label class="alan"><span>Telefon *</span><input type="tel" name="telefon" autocomplete="tel" placeholder="05xx xxx xx xx" required></label>
          <label class="alan"><span>Doğum tarihi</span><input type="date" name="dogum"></label>
        </div>
        <label class="alan"><span>E-posta</span><input type="email" name="eposta" autocomplete="email"></label>
        <div class="iki">
          <label class="alan"><span>Kan grubu</span><select name="kan"><option value="">Bilmiyorum</option>${KAN_GRUPLARI.map(k => `<option>${k}</option>`).join("")}</select></label>
          <label class="alan"><span>Meslek</span><input type="text" name="meslek"></label>
        </div>
        <div class="iki">
          <label class="alan"><span>İlçe</span><select name="ilce">${ILCELER.map(i => `<option${i === "Çukurova" ? " selected" : ""}>${i}</option>`).join("")}</select></label>
          <label class="alan"><span>Mahalle</span><input type="text" name="mahalle"></label>
        </div>
      </div>

      <div class="kart">
        <h2>Nasıl destek olmak istersin?</h2>
        <label class="alan"><span>Başvuru türü</span>
          <select name="tip"><option value="Gonullu">Gönüllü</option><option value="DisPersonel">Dış personel (görevli)</option></select></label>
        <label class="alan"><span>Ne zaman müsaitsin?</span>
          <select name="musait"><option>Hafta sonları</option><option>Hafta içi akşamları</option><option>Hafta içi gündüz</option><option>Her zaman</option><option>Yalnızca afet / acil durumlarda</option></select></label>
        <span style="font-size:14px;font-weight:600">Yeteneklerin (birden fazla seçebilirsin)</span>
        <div class="cipler" id="cipler" style="margin-top:8px">${YETENEKLER.map(y => `<button type="button" class="cip">${y}</button>`).join("")}</div>
      </div>

      <details class="kvkk"><summary>KVKK aydınlatma metni</summary>
        <p>Türk Kızılay Adana Çukurova Şubesi olarak; ad soyad, T.C. kimlik numarası, iletişim, kan grubu ve yetenek bilgileriniz
        yalnızca gönüllü kaydınızın değerlendirilmesi, görevlendirme ve acil durumlarda size ulaşılması amacıyla işlenir.
        Bilgileriniz Türkiye'deki sunucularımızda saklanır, üçüncü kişilerle paylaşılmaz. 6698 sayılı Kanun'un 11. maddesindeki
        haklarınız için şubemize başvurabilirsiniz.</p></details>
      <label class="onay"><input type="checkbox" name="kvkk"><span>Aydınlatma metnini okudum; bilgilerimin bu amaçla işlenmesini kabul ediyorum.</span></label>
      <button class="dugme" id="gonder">Başvurumu gönder</button>
      <div class="bosluk"></div>
    </form>`;

  $$(".cip").forEach(c => (c.onclick = () => c.classList.toggle("secili")));
  const f = $("#f");
  f.onsubmit = async ev => {
    ev.preventDefault();
    const hatalar = [];
    const tc = f.tc.value.replace(/\D/g, "");
    if (f.adSoyad.value.trim().length < 5) hatalar.push("Ad soyadınızı yazın.");
    if (!tcGecerli(tc)) hatalar.push("T.C. kimlik numarası geçersiz.");
    if (f.telefon.value.replace(/\D/g, "").length < 10) hatalar.push("Telefon numarası eksik.");
    if (!f.kvkk.checked) hatalar.push("KVKK onay kutusunu işaretleyin.");
    if (hatalar.length) { $("#hata").innerHTML = `<div class="hata">${hatalar.map(e).join("<br>")}</div>`; window.scrollTo(0, 0); return; }

    const d = $("#gonder"); d.disabled = true; d.textContent = "Gönderiliyor…";
    try {
      const c = await api("/api/basvurular", {
        yontem: "POST", govde: {
          adSoyad: f.adSoyad.value.trim(), tcKimlikNo: tc, telefon: f.telefon.value.trim(), eposta: f.eposta.value.trim() || null,
          dogumTarihi: f.dogum.value || null, kanGrubu: f.kan.value || null, meslek: f.meslek.value.trim() || null,
          yetenekler: $$(".cip.secili").map(c => c.textContent), musaitlik: f.musait.value,
          ilce: f.ilce.value, mahalle: f.mahalle.value.trim() || null, basvuruTipi: f.tip.value, kvkkOnay: true,
        },
      });
      kok.innerHTML = `<div class="basvuru-foto"><div class="yazi"><h1>Teşekkürler ❤️</h1></div></div>
        <div class="sayfa"><div class="kart basari"><div class="simge">✓</div><h2>Başvurunuz alındı</h2>
        <p class="soluk">${e(c.mesaj)}</p><p class="soluk kucuk">Onaylandığında size kullanıcı adı ve geçici şifre iletilecek; bu uygulamadan giriş yapabileceksiniz.</p></div>
        <a class="dugme" href="#/giris">Giriş ekranına dön</a></div>`;
    } catch (h) {
      $("#hata").innerHTML = `<div class="hata">${e(h.message)}</div>`;
      window.scrollTo(0, 0);
      d.disabled = false; d.textContent = "Başvurumu gönder";
    }
  };
}

// =====================================================================
// ŞİFRE
// =====================================================================
async function sifreEkrani() {
  const zorunlu = !!Oturum.kullanici?.sifreDegismeli;
  kok.innerHTML = `${ust(zorunlu ? "Şifrenizi belirleyin" : "Şifre değiştir", "", !zorunlu)}
    <form class="sayfa" id="f">
      ${zorunlu ? `<div class="bilgi">Hoş geldiniz! Güvenliğiniz için size verilen geçici şifreyi kendi şifrenizle değiştirin.</div>` : ""}
      <div id="hata"></div>
      <div class="kart">
        <label class="alan"><span>${zorunlu ? "Geçici şifre" : "Mevcut şifre"}</span><input type="password" name="eski" autocomplete="current-password" required></label>
        <label class="alan"><span>Yeni şifre (en az 8 karakter)</span><input type="password" name="yeni" autocomplete="new-password" minlength="8" required></label>
        <label class="alan"><span>Yeni şifre (tekrar)</span><input type="password" name="tekrar" autocomplete="new-password" required></label>
        <button class="dugme" id="kaydet">Şifreyi kaydet</button>
      </div>
      ${zorunlu ? `<button type="button" class="dugme duz" id="cik">Çıkış yap</button>` : ""}
    </form>`;
  if (zorunlu) $("#cik").onclick = () => { Oturum.kapat(); git("#/giris", true); };
  const f = $("#f");
  f.onsubmit = async ev => {
    ev.preventDefault();
    if (f.yeni.value.length < 8) return ($("#hata").innerHTML = `<div class="hata">Yeni şifre en az 8 karakter olmalı.</div>`);
    if (f.yeni.value !== f.tekrar.value) return ($("#hata").innerHTML = `<div class="hata">Yeni şifreler birbirini tutmuyor.</div>`);
    const d = $("#kaydet"); d.disabled = true;
    try {
      await api("/api/auth/sifre-degistir", { yontem: "POST", govde: { eskiSifre: f.eski.value, yeniSifre: f.yeni.value } });
      Oturum.kullanici = { ...Oturum.kullanici, sifreDegismeli: false };
      balon("Şifreniz değiştirildi.", "iyi");
      git("#/gorevler", true);
    } catch (h) {
      $("#hata").innerHTML = `<div class="hata">${e(h.message)}</div>`;
      d.disabled = false;
    }
  };
}

// =====================================================================
// GÖREVLER
// =====================================================================
function gorevOnbellek(id, x) {
  if (x) localStorage.setItem("gorev:" + id, JSON.stringify(x));
  else try { return JSON.parse(localStorage.getItem("gorev:" + id) || "null"); } catch { return null; }
}

async function gorevlerEkrani() {
  const k = Oturum.kullanici || {};
  kok.innerHTML = `${ust("Görevlerim", `<button class="sag" id="yenile">Yenile</button>`)}
    <div class="sayfa"><a class="selam" href="#/profil"><span class="avatar kucuk" id="selamAvatar">${e(basharf(k.adSoyad))}</span>
      <span class="soluk">Merhaba ${e((k.adSoyad || "").split(" ")[0])} 👋 · ${tarih(new Date(), false)}</span></a>
    <div id="liste">${yukleniyor()}</div></div>`;

  async function yukle() {
    let liste;
    try {
      liste = await api("/api/gorevler/benim");
      localStorage.setItem("gorevlerim", JSON.stringify(liste));
    } catch (h) {
      liste = JSON.parse(localStorage.getItem("gorevlerim") || "null");
      if (!liste) throw h;
      balon("İnternet yok — son kaydedilen liste gösteriliyor.");
    }
    const el = $("#liste");
    if (!el) return;
    if (!liste.length) {
      el.innerHTML = `<div class="kart bos"><div class="simge">🌿</div><h3>Şu an atanmış görev yok</h3>
        <p class="soluk">Şube size teslimat görevi verdiğinde burada görünecek ve telefonunuza bildirim gelecek.</p></div>`;
      return;
    }
    el.innerHTML = liste.map(g => `
      <a class="kart gorev-kart" href="#/gorev/${g.id}">
        <div class="satir ara"><span class="no">${e(g.gorevNo)}</span><span class="rozet r-${g.durum}">${DURUMLAR[g.durum] || g.durum}</span></div>
        <div class="adres">📍 ${e(g.hane.adres)}</div>
        <div class="soluk">${e([g.hane.mahalle, g.hane.ilce].filter(Boolean).join(" / "))}</div>
        <div class="soluk kucuk" style="margin-top:6px">${g.kalemler.map(x => `${e(x.ad)} ${miktar(x.miktar)} ${e(x.birim)}`).join(" · ")}</div>
      </a>`).join("");
  }
  fotoAdresi(k).then(url => {
    const a = $("#selamAvatar");
    if (url && a) { a.textContent = ""; a.style.backgroundImage = `url('${url}')`; }
  });
  $("#yenile").onclick = () => { $("#liste").innerHTML = yukleniyor(); yukle().catch(h => ($("#liste").innerHTML = `<div class="hata">${e(h.message)}</div>`)); };
  await yukle();
  const t = setInterval(() => yukle().catch(() => {}), 60000);
  return () => clearInterval(t);
}

async function gorevEkrani(id) {
  kok.innerHTML = `${ust("Görev", "", true)}<div class="sayfa">${yukleniyor()}</div>`;
  let x;
  try {
    x = await api(`/api/gorevler/${id}`);
    gorevOnbellek(id, x);
  } catch (h) {
    x = gorevOnbellek(id);
    if (!x) throw h;
  }
  const bekleyen = (await Kuyruk.liste()).some(k => k.gorevId === id && k.tur === "tamamla" && !k.kalici);
  const hn = x.hane || {};
  const hedef = hn.enlem && hn.boylam ? `${hn.enlem},${hn.boylam}` : [hn.adres, hn.mahalle, hn.ilce, "Adana"].filter(Boolean).join(", ");

  let eylem = "";
  if (bekleyen) eylem = `<div class="uyari">📤 Bu teslimat telefonda kayıtlı; internet gelince şubeye otomatik gönderilecek.</div>`;
  else if (x.durum === "Atandi") eylem = `<button class="dugme" id="eylem">✋ Görevi üstlen</button>`;
  else if (x.durum === "Ustlenildi") eylem = `<button class="dugme" id="eylem">🚚 Teslimata başla</button>`;
  else if (x.durum === "Basladi") eylem = `<a class="dugme" href="#/teslim/${id}">✍️ Teslimatı tamamla</a>`;
  else if (x.durum === "Tamamlandi") eylem = `<div class="kart" style="background:var(--yesil-acik)"><b style="color:var(--yesil)">✓ Teslim edildi</b>
      <div class="soluk">${e(x.teslim?.teslimAlanAdSoyad || "")} · ${tarih(x.tamamlanmaTarihi)}</div></div>`;
  else if (x.durum === "Iptal") eylem = `<div class="hata">Bu görev iptal edildi. ${e(x.iptalNedeni || "")}</div>`;

  kok.innerHTML = `${ust(x.gorevNo, "", true)}
    <div class="sayfa">
      <div class="kart">
        <div class="satir ara"><h2 style="margin:0">${e(hn.basvuranAdSoyad || "İhtiyaç sahibi")}</h2><span class="rozet r-${x.durum}">${DURUMLAR[x.durum] || x.durum}</span></div>
        <p style="margin:10px 0 2px">📍 ${e(hn.adres)}</p>
        <p class="soluk" style="margin:0">${e([hn.mahalle, hn.ilce].filter(Boolean).join(" / "))}${hn.kisiSayisi ? ` · ${hn.kisiSayisi} kişilik hane` : ""}</p>
        ${hn.notlar ? `<p class="soluk kucuk">📝 ${e(hn.notlar)}</p>` : ""}
        <div class="dugmeler" style="margin-top:12px">
          ${hn.telefon ? `<a class="dugme ikincil kucuk" style="width:100%" href="tel:${e(hn.telefon.replace(/\s/g, ""))}">📞 Ara</a>` : `<span></span>`}
          <a class="dugme ikincil kucuk" style="width:100%" href="https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(hedef)}">🗺️ Yol tarifi</a>
        </div>
      </div>
      <div class="kart"><h3>Teslim edilecekler</h3>
        ${x.kalemler.map(k => `<div class="kalem"><span>${e(k.ad)}</span><b>${miktar(k.miktar)} ${e(k.birim)}</b></div>`).join("")}
      </div>
      ${x.not ? `<div class="kart"><h3>Şubenin notu</h3><p class="soluk" style="margin:0">${e(x.not)}</p></div>` : ""}
      <div id="hata"></div>
      ${eylem}
      <p class="soluk kucuk" style="text-align:center">Görev ${tarih(x.olusturmaTarihi)} tarihinde oluşturuldu.</p>
    </div>`;

  const b = $("#eylem");
  if (b) b.onclick = async () => {
    b.disabled = true;
    try {
      if (x.durum === "Atandi") {
        await api(`/api/gorevler/${id}/ustlen`, { yontem: "POST" });
        balon("Görevi üstlendiniz. Hazır olduğunuzda teslimata başlayın.", "iyi");
        yonlendir();
      } else {
        await api(`/api/gorevler/${id}/basla`, { yontem: "POST" });
        git(`#/teslim/${id}`);
      }
    } catch (h) {
      $("#hata").innerHTML = `<div class="hata">${e(h.message)}</div>`;
      b.disabled = false;
    }
  };
}

// =====================================================================
// TESLİMAT: fotoğraf · video · imza · konum · KVKK
// =====================================================================
function kucult(dosya, enUzun = 1600, kalite = 0.82) {
  return new Promise((coz, red) => {
    const url = URL.createObjectURL(dosya);
    const img = new Image();
    img.onload = () => {
      const o = Math.min(1, enUzun / Math.max(img.naturalWidth, img.naturalHeight));
      const c = document.createElement("canvas");
      c.width = Math.round(img.naturalWidth * o); c.height = Math.round(img.naturalHeight * o);
      c.getContext("2d").drawImage(img, 0, 0, c.width, c.height);
      const k = document.createElement("canvas");
      const ko = 220 / Math.max(c.width, c.height);
      k.width = Math.round(c.width * ko); k.height = Math.round(c.height * ko);
      k.getContext("2d").drawImage(c, 0, 0, k.width, k.height);
      const kucuk = k.toDataURL("image/jpeg", 0.7);
      URL.revokeObjectURL(url);
      c.toBlob(b => (b ? coz({ blob: b, kucuk }) : red(new Error("Fotoğraf işlenemedi."))), "image/jpeg", kalite);
    };
    img.onerror = () => { URL.revokeObjectURL(url); red(new Error("Fotoğraf okunamadı.")); };
    img.src = url;
  });
}

async function teslimEkrani(id) {
  kok.innerHTML = `${ust("Teslimat", "", true)}<div class="sayfa">${yukleniyor()}</div>`;
  let x;
  try { x = await api(`/api/gorevler/${id}`); gorevOnbellek(id, x); }
  catch (h) { x = gorevOnbellek(id); if (!x) throw h; }
  if (x.durum !== "Basladi") { git(`#/gorev/${id}`, true); return; }

  const anahtar = "teslim:" + id;
  const durum = Object.assign({ medya: [], teslimAlan: "", verilmeyen: [], imzaId: null }, JSON.parse(localStorage.getItem(anahtar) || "{}"));
  const kaydet = () => localStorage.setItem(anahtar, JSON.stringify(durum));
  const sunucuMedya = x.medyalar || [];
  const sunucuIdler = new Set(sunucuMedya.map(m => m.id));
  const say = tip => new Set([...sunucuMedya.filter(m => m.tip === tip).map(m => m.id), ...durum.medya.filter(m => m.tip === tip).map(m => m.id)]).size;
  const sunucudaImzaVar = sunucuMedya.some(m => m.tip === "Imza");
  let konum = null, izleyici = null, imzaCizildi = false;

  kok.innerHTML = `${ust(x.gorevNo + " · Teslimat", "", true)}
    <div class="sayfa">
      <div class="kart">
        <div class="adim"><span class="n" id="n1">1</span><h3>Teslimat fotoğrafı</h3></div>
        <div class="bilgi" style="margin-bottom:8px">📸 Kişinin yüzünü değil, <b>teslim edilen ürünleri</b> veya tutanağı çekin.</div>
        <div class="kucukresimler" id="fotolar"></div>
        <label class="dugme ikincil" id="fotoD">📷 Fotoğraf çek<input type="file" accept="image/*" capture="environment" hidden id="fotoG"></label>
      </div>

      <div class="kart">
        <div class="adim"><span class="n" id="n2">2</span><h3>Kısa video <span class="soluk kucuk">(isteğe bağlı · en fazla 30 sn)</span></h3></div>
        <div class="kucukresimler" id="videolar"></div>
        <label class="dugme ikincil" id="videoD">🎥 Video çek<input type="file" accept="video/*" capture="environment" hidden id="videoG"></label>
      </div>

      <div class="kart">
        <div class="adim"><span class="n" id="n3">3</span><h3>Teslim edilenler</h3></div>
        <p class="soluk kucuk" style="margin-top:0">Verilemeyen bir kalem olduysa işaretini kaldırın.</p>
        ${x.kalemler.map(k => `<label class="onay" style="margin:8px 0"><input type="checkbox" data-kalem="${k.id}" ${durum.verilmeyen.includes(k.id) ? "" : "checked"}>
          <span>${e(k.ad)} — <b>${miktar(k.miktar)} ${e(k.birim)}</b></span></label>`).join("")}
      </div>

      <div class="kart">
        <div class="adim"><span class="n" id="n4">4</span><h3>Teslim alan ve imza</h3></div>
        <label class="alan"><span>Teslim alanın adı soyadı</span><input type="text" id="teslimAlan" autocomplete="off" value="${e(durum.teslimAlan || x.hane?.basvuranAdSoyad || "")}"></label>
        ${sunucudaImzaVar ? `<div class="bilgi">✓ İmza daha önce alındı ve şubeye gönderildi.</div>` : `
        <div class="satir ara" style="margin-bottom:6px"><b style="font-size:14px">İmza</b><button type="button" class="dugme duz" id="imzaTemizle" style="padding:4px">Temizle</button></div>
        <canvas id="imzaAlani"></canvas>
        <p class="soluk kucuk" style="margin:6px 0 0">Teslim alan kişi parmağıyla kutunun içine imza atsın.</p>`}
      </div>

      <div class="kart">
        <div class="adim"><span class="n" id="n5">5</span><h3>Konum ve onay</h3></div>
        <div class="konum"><span class="nokta" id="konumNokta"></span><span id="konumYazi">Konum alınıyor…</span>
          <button type="button" class="dugme duz" id="konumYenile" style="margin-left:auto;padding:4px">Yenile</button></div>
        <label class="onay" style="margin-top:14px"><input type="checkbox" id="kvkk">
          <span>Teslim alan kişi; adı soyadı, imzası ve teslimat fotoğrafının yalnızca yardım kaydı amacıyla Türk Kızılay Adana Çukurova Şubesi tarafından işlenmesini kabul etti (KVKK).</span></label>
      </div>

      <div id="hata"></div>
      <button class="dugme yesil" id="tamamla">✓ Teslimatı tamamla</button>
      <div class="bosluk"></div>
    </div>`;

  // ----- Medya -----
  async function medyaCiz() {
    const kuyruktaki = new Map((await Kuyruk.liste()).map(k => [k.id, k]));
    const kutu = m => {
      const k = kuyruktaki.get(m.id);
      const d = sunucuIdler.has(m.id) || !k ? "✓" : k.kalici ? "⚠️ hata" : "⏳";
      return m.tip === "Video"
        ? `<div class="kucukresim video" data-id="${m.id}">🎬<span class="durum">${d}</span></div>`
        : `<div class="kucukresim" data-id="${m.id}" style="background-image:url('${m.kucuk || ""}')"><span class="durum">${d}</span></div>`;
    };
    const sunucuKutu = m => m.tip === "Video"
      ? `<div class="kucukresim video">🎬<span class="durum">✓</span></div>`
      : `<div class="kucukresim" style="background:var(--yesil-acik);display:grid;place-items:center;color:var(--yesil);font-weight:700">📷<span class="durum">✓</span></div>`;
    for (const [tip, kap] of [["Foto", "#fotolar"], ["Video", "#videolar"]]) {
      const yerel = durum.medya.filter(m => m.tip === tip);
      const yerelIdler = new Set(yerel.map(m => m.id));
      $(kap).innerHTML = sunucuMedya.filter(m => m.tip === tip && !yerelIdler.has(m.id)).map(sunucuKutu).join("") + yerel.map(kutu).join("");
    }
    $("#fotoD").classList.toggle("gizli", say("Foto") >= 5);
    $("#videoD").classList.toggle("gizli", say("Video") >= 2);
    $("#n1").classList.toggle("tamam", say("Foto") > 0);
    $("#n2").classList.toggle("tamam", say("Video") > 0);
    // Hatalı yüklemeye dokununca silinebilsin
    $$(".kucukresim[data-id]").forEach(el => (el.onclick = async () => {
      const k = kuyruktaki.get(el.dataset.id);
      if (!k || !k.kalici) return;
      if (!confirm(`Bu dosya gönderilemedi: ${k.sonHata}\n\nSilip yeniden çekmek ister misiniz?`)) return;
      await Kuyruk.sil(k.id);
      durum.medya = durum.medya.filter(m => m.id !== k.id); kaydet(); medyaCiz();
    }));
  }

  async function medyaEkle(tip, blob, ad, kucuk) {
    const m = { id: yeniId(), tip, kucuk };
    await Kuyruk.medyaEkle({ gorevId: id, tip, istemciId: m.id, blob, ad, cekimTarihi: new Date().toISOString() });
    durum.medya.push(m); kaydet();
    await medyaCiz();
    kuyruguIsle().then(medyaCiz);
  }

  $("#fotoG").onchange = async ev => {
    const d = ev.target.files[0]; ev.target.value = "";
    if (!d) return;
    try {
      const { blob, kucuk } = await kucult(d);
      await medyaEkle("Foto", blob, `foto_${Date.now()}.jpg`, kucuk);
    } catch (h) { balon(h.message, "kotu"); }
  };
  $("#videoG").onchange = async ev => {
    const d = ev.target.files[0]; ev.target.value = "";
    if (!d) return;
    if (d.size > 58 * 1024 * 1024) return balon("Video çok büyük (en fazla 58 MB). Daha kısa çekin.", "kotu");
    const tur = d.type || "video/mp4";
    const uzanti = tur.includes("3gpp") ? "3gp" : tur.includes("webm") ? "webm" : "mp4";
    try { await medyaEkle("Video", new Blob([d], { type: tur }), `video_${Date.now()}.${uzanti}`, null); }
    catch (h) { balon(h.message, "kotu"); }
  };
  await medyaCiz();

  // ----- Kalemler ve teslim alan -----
  $$("[data-kalem]").forEach(c => (c.onchange = () => {
    durum.verilmeyen = $$("[data-kalem]").filter(x => !x.checked).map(x => x.dataset.kalem); kaydet();
  }));
  $("#n3").classList.add("tamam");
  $("#teslimAlan").oninput = ev => { durum.teslimAlan = ev.target.value; kaydet(); };

  // ----- İmza -----
  const tuval = $("#imzaAlani");
  if (tuval) {
    const oran = window.devicePixelRatio || 1;
    tuval.width = tuval.clientWidth * oran; tuval.height = tuval.clientHeight * oran;
    const c = tuval.getContext("2d");
    c.scale(oran, oran); c.lineWidth = 2.6; c.lineCap = "round"; c.lineJoin = "round"; c.strokeStyle = "#1a1446";
    let ciziyor = false, son = null;
    const nokta = ev => { const r = tuval.getBoundingClientRect(); return { x: ev.clientX - r.left, y: ev.clientY - r.top }; };
    tuval.onpointerdown = ev => { ciziyor = true; son = nokta(ev); tuval.setPointerCapture(ev.pointerId); c.beginPath(); c.arc(son.x, son.y, 1.2, 0, 7); c.fillStyle = c.strokeStyle; c.fill(); };
    tuval.onpointermove = ev => {
      if (!ciziyor) return;
      const n = nokta(ev);
      c.beginPath(); c.moveTo(son.x, son.y); c.lineTo(n.x, n.y); c.stroke();
      son = n; imzaCizildi = true; $("#n4").classList.add("tamam");
    };
    tuval.onpointerup = tuval.onpointercancel = () => (ciziyor = false);
    $("#imzaTemizle").onclick = () => { c.clearRect(0, 0, tuval.width, tuval.height); imzaCizildi = false; $("#n4").classList.remove("tamam"); };
  } else $("#n4").classList.add("tamam");

  // ----- Konum -----
  function konumBaslat() {
    if (izleyici != null) navigator.geolocation.clearWatch(izleyici);
    $("#konumYazi").textContent = "Konum alınıyor…";
    izleyici = navigator.geolocation.watchPosition(p => {
      if (!konum || p.coords.accuracy <= konum.accuracy || Date.now() - konum.zaman > 60000)
        konum = { lat: p.coords.latitude, lng: p.coords.longitude, accuracy: p.coords.accuracy, zaman: Date.now() };
      const m = Math.round(konum.accuracy);
      $("#konumYazi").textContent = `Konum alındı · ±${m} m`;
      $("#konumNokta").className = "nokta " + (m <= 50 ? "iyi" : "orta");
    }, h => {
      $("#konumYazi").textContent = h.code === 1 ? "Konum izni verilmedi. Ayarlardan izin verip Yenile'ye basın." : "Konum alınamadı. Açık alana çıkıp Yenile'ye basın.";
      $("#konumNokta").className = "nokta";
    }, { enableHighAccuracy: true, maximumAge: 15000, timeout: 30000 });
  }
  $("#konumYenile").onclick = () => { konum = null; konumBaslat(); };
  konumBaslat();

  // ----- Bitir -----
  $("#tamamla").onclick = async () => {
    const eksik = [];
    if (say("Foto") === 0) eksik.push("en az 1 fotoğraf");
    if (!sunucudaImzaVar && !imzaCizildi && !durum.imzaId) eksik.push("imza");
    if (!$("#teslimAlan").value.trim()) eksik.push("teslim alanın adı soyadı");
    if (!konum) eksik.push("konum");
    if (!$("#kvkk").checked) eksik.push("KVKK onayı");
    if (eksik.length) {
      $("#hata").innerHTML = `<div class="hata">Eksik: ${eksik.join(", ")}</div>`;
      $("#hata").scrollIntoView({ behavior: "smooth", block: "center" });
      return;
    }
    $("#hata").innerHTML = "";
    const d = $("#tamamla"); d.disabled = true; d.textContent = "Kaydediliyor…";
    try {
      if (!sunucudaImzaVar && imzaCizildi) {
        const blob = await new Promise(r => tuval.toBlob(r, "image/png"));
        durum.imzaId = durum.imzaId || yeniId(); kaydet();
        await Kuyruk.medyaEkle({ gorevId: id, tip: "Imza", istemciId: durum.imzaId, blob, ad: "imza.png", cekimTarihi: new Date().toISOString() });
      }
      await Kuyruk.tamamlaEkle(id, {
        teslimAlanAdSoyad: $("#teslimAlan").value.trim(), kvkkOnay: true,
        enlem: konum.lat, boylam: konum.lng, hassasiyetMetre: Math.round(konum.accuracy),
        cihazSaati: new Date().toISOString(), teslimEdilmeyenKalemler: durum.verilmeyen,
      });
      d.textContent = "Şubeye gönderiliyor…";
      await kuyruguIsle();
      const kalan = (await Kuyruk.liste()).filter(k => k.gorevId === id);
      const tamamlaKaydi = kalan.find(k => k.tur === "tamamla");
      if (tamamlaKaydi && tamamlaKaydi.kalici) {
        await Kuyruk.sil(tamamlaKaydi.id);
        throw new Error(tamamlaKaydi.sonHata);
      }
      const medyaHatasi = kalan.find(k => k.tur === "medya" && k.kalici);
      if (medyaHatasi) {
        await Kuyruk.sil("tamamla:" + id);
        throw new Error("Bir dosya gönderilemedi: " + medyaHatasi.sonHata + " (Kırmızı işaretli dosyaya dokunup silin, yeniden çekin.)");
      }
      localStorage.removeItem(anahtar);
      Telefon.titret();
      const gitti = !tamamlaKaydi;
      kok.innerHTML = `${ust("Teslimat", "")}<div class="sayfa"><div class="kart basari">
        <div class="simge">${gitti ? "✓" : "📤"}</div>
        <h2>${gitti ? "Teslimat tamamlandı" : "Teslimat telefona kaydedildi"}</h2>
        <p class="soluk">${gitti ? "İmza, fotoğraf ve konum şubeye iletildi. Emeğiniz için teşekkürler ❤️"
          : "Şu an internet yok. Bağlantı gelince her şey şubeye otomatik gönderilecek; uygulamayı kapatabilirsiniz."}</p></div>
        <a class="dugme" href="#/gorevler">Görevlerime dön</a></div>`;
      history.replaceState(null, "", "#/teslim-bitti");
    } catch (h) {
      await medyaCiz();
      $("#hata").innerHTML = `<div class="hata">${e(h.message)}</div>`;
      d.disabled = false; d.textContent = "✓ Teslimatı tamamla";
    }
  };

  return () => { if (izleyici != null) navigator.geolocation.clearWatch(izleyici); };
}

// =====================================================================
// ÇAĞRILAR (kan bağışı · afet)
// =====================================================================
async function cagrilarEkrani() {
  kok.innerHTML = `${ust("Çağrılar", `<button class="sag" id="yenile">Yenile</button>`)}<div class="sayfa" id="liste">${yukleniyor()}</div>`;
  const etiket = { Geliyorum: "🙋 Geliyorum", Yolda: "🚗 Yoldayım", Vardim: "📍 Vardım", Gelemiyorum: "Gelemiyorum" };

  async function yukle() {
    const liste = await api("/api/cagrilar/benim");
    const el = $("#liste");
    if (!el) return;
    if (!liste.length) {
      el.innerHTML = `<div class="kart bos"><div class="simge">🩸</div><h3>Açık çağrı yok</h3>
        <p class="soluk">Kan grubunuza uygun bir kan bağışı ya da afet toplanma çağrısı olduğunda burada görünecek ve telefonunuz uyaracak.</p></div>`;
      return;
    }
    el.innerHTML = liste.map(c => `
      <div class="kart cagri ${c.tip}">
        <div class="satir ara"><span class="rozet r-${c.tip}">${CAGRI_TIPI[c.tip] || c.tip}</span><span class="soluk kucuk">${once(c.olusturmaTarihi)}</span></div>
        <h2 style="margin:10px 0 6px">${e(c.baslik)}</h2>
        ${c.alanKanGrubu ? `<div class="satir"><span class="kan">${e(c.alanKanGrubu)}</span><span class="soluk kucuk">kan grubuna ihtiyaç var</span></div>` : ""}
        ${c.aciklama ? `<p style="margin:8px 0">${e(c.aciklama)}</p>` : ""}
        ${c.yer ? `<p class="soluk" style="margin:4px 0">📍 ${e(c.yer)}</p>` : ""}
        ${c.enlem ? `<a class="dugme ikincil kucuk" style="margin-top:6px" href="https://www.google.com/maps/dir/?api=1&destination=${c.enlem},${c.boylam}">🗺️ Yol tarifi</a>` : ""}
        <div class="yanitlar">${Object.entries(etiket).map(([d, ad]) =>
          `<button class="yanit ${c.yanitim === d ? "secili" : ""} ${d === "Gelemiyorum" ? "hayir" : ""}" data-cagri="${c.id}" data-durum="${d}">${ad}</button>`).join("")}</div>
      </div>`).join("");
    $$(".yanit", el).forEach(b => (b.onclick = () => yanitla(b)));
  }

  async function yanitla(b) {
    const { cagri, durum } = b.dataset;
    $$(`.yanit[data-cagri="${cagri}"]`).forEach(x => (x.disabled = true));
    let p = null;
    if (durum !== "Gelemiyorum") {
      p = await new Promise(r => navigator.geolocation.getCurrentPosition(r, () => r(null), { timeout: 6000, maximumAge: 120000 }));
    }
    try {
      await api(`/api/cagrilar/${cagri}/yanit`, { yontem: "POST", govde: { durum, not: null, enlem: p?.coords.latitude ?? null, boylam: p?.coords.longitude ?? null } });
      balon(durum === "Gelemiyorum" ? "Bilgi verdiğiniz için teşekkürler." : "Şubeye iletildi. Teşekkürler, iyi ki varsınız ❤️", "iyi");
      await yukle();
    } catch (h) {
      balon(h.message, "kotu");
      $$(`.yanit[data-cagri="${cagri}"]`).forEach(x => (x.disabled = false));
    }
  }

  $("#yenile").onclick = () => yukle().catch(h => balon(h.message, "kotu"));
  await yukle();
  // Çağrı bildirimlerini okundu say
  api("/api/bildirimler/benim").then(l => Promise.all(l.filter(b => !b.okundu && (b.tur === "KanBagisi" || b.tur === "Afet"))
    .map(b => api(`/api/bildirimler/${b.id}/okundu`, { yontem: "POST" })))).then(yokla).catch(() => {});
  const t = setInterval(() => yukle().catch(() => {}), 45000);
  return () => clearInterval(t);
}

// =====================================================================
// BİLDİRİMLER
// =====================================================================
async function bildirimlerEkrani() {
  kok.innerHTML = `${ust("Bildirimler", `<button class="sag" id="hepsi">Tümü okundu</button>`)}<div class="sayfa" id="liste">${yukleniyor()}</div>`;
  const simge = { KanBagisi: "🩸", Afet: "⚠️", Gorev: "📦" };
  const hedef = b => b.tur === "Gorev" && b.ilgiliId ? `#/gorev/${b.ilgiliId}` : (b.tur === "KanBagisi" || b.tur === "Afet") ? "#/cagrilar" : null;

  async function yukle() {
    const liste = await api("/api/bildirimler/benim");
    const el = $("#liste");
    if (!liste.length) {
      el.innerHTML = `<div class="kart bos"><div class="simge">🔔</div><h3>Henüz bildirim yok</h3><p class="soluk">Görev ve çağrılar burada listelenir.</p></div>`;
      return liste;
    }
    el.innerHTML = liste.map(b => `
      <div class="kart bildirim ${b.okundu ? "" : "okunmadi"}" data-id="${b.id}" data-hedef="${hedef(b) || ""}">
        <div class="simge">${simge[b.tur] || "🔔"}</div>
        <div><b>${e(b.baslik)}</b><div class="soluk kucuk">${e(b.metin)}</div><div class="soluk kucuk">${once(b.tarih)}</div></div>
      </div>`).join("");
    $$(".bildirim", el).forEach(k => (k.onclick = async () => {
      api(`/api/bildirimler/${k.dataset.id}/okundu`, { yontem: "POST" }).then(yokla).catch(() => {});
      if (k.dataset.hedef) git(k.dataset.hedef); else k.classList.remove("okunmadi");
    }));
    return liste;
  }
  let liste = await yukle();
  $("#hepsi").onclick = async () => {
    await Promise.all(liste.filter(b => !b.okundu).map(b => api(`/api/bildirimler/${b.id}/okundu`, { yontem: "POST" }).catch(() => {})));
    liste = await yukle(); yokla();
  };
}

// =====================================================================
// PROFİL
// =====================================================================
const fotoOnbellek = new Map();
async function fotoAdresi(k) {
  if (!k || !k.fotoVar) return null;
  const anahtar = k.id + "|" + (k.fotoTarihi || "");
  if (fotoOnbellek.has(anahtar)) return fotoOnbellek.get(anahtar);
  try {
    const c = await fetch(`/api/kullanicilar/${k.id}/foto`, { headers: { Authorization: "Bearer " + Oturum.token } });
    if (!c.ok) return null;
    const url = URL.createObjectURL(await c.blob());
    fotoOnbellek.set(anahtar, url);
    return url;
  } catch { return null; }
}

function basharf(ad) {
  const p = String(ad || "").trim().split(/\s+/).filter(Boolean);
  return p.length ? (p[0][0] + (p.length > 1 ? p[p.length - 1][0] : "")).toLocaleUpperCase("tr-TR") : "?";
}

/** Ortadan kare kırpıp 600 px JPEG yapar. */
function kareKirp(dosya, boyut = 600) {
  return new Promise((coz, red) => {
    const url = URL.createObjectURL(dosya);
    const img = new Image();
    img.onload = () => {
      const k = Math.min(img.naturalWidth, img.naturalHeight);
      const o = Math.min(boyut, k);
      const c = document.createElement("canvas");
      c.width = c.height = o;
      c.getContext("2d").drawImage(img, (img.naturalWidth - k) / 2, (img.naturalHeight - k) / 2, k, k, 0, 0, o, o);
      URL.revokeObjectURL(url);
      c.toBlob(b => (b ? coz(b) : red(new Error("Fotoğraf işlenemedi."))), "image/jpeg", 0.86);
    };
    img.onerror = () => { URL.revokeObjectURL(url); red(new Error("Fotoğraf okunamadı.")); };
    img.src = url;
  });
}

async function profilEkrani() {
  let k = Oturum.kullanici || {};
  try { k = await api("/api/auth/ben"); Oturum.kullanici = k; } catch { /* çevrimdışı: kayıtlı bilgi */ }
  const bekleyen = (await Kuyruk.liste()).filter(x => !x.kalici);
  kok.innerHTML = `${ust("Profil")}
    <div class="sayfa">
      <div class="kimlik">
        <img src="img/logo-beyaz.png" alt="">
        <div class="kucuk" style="opacity:.85">Türk Kızılay · Adana Çukurova Şubesi</div>
        <div class="avatar" id="avatar">${e(basharf(k.adSoyad))}</div>
        <div class="ad">${e(k.adSoyad)}</div>
        <div class="unvan">${e(k.unvan || ROLLER[k.rol] || "")}</div>
        <div class="alt">
          <div>Kart no<b>${e(k.kartNo || "—")}</b></div>
          <div>Kan grubu<b>${e(k.kanGrubu || "—")}</b></div>
          <div>Kullanıcı<b>${e(k.kullaniciAdi)}</b></div>
        </div>
      </div>

      <div class="kart">
        <h3>Profil fotoğrafım</h3>
        <p class="soluk kucuk" style="margin-top:0">Şube sizi kolayca tanısın; yüzünüzün net göründüğü bir fotoğraf seçin.</p>
        <div class="dugmeler">
          <label class="dugme ikincil kucuk" style="width:100%">📷 Çek<input type="file" accept="image/*" capture="user" hidden id="fotoCek"></label>
          <label class="dugme ikincil kucuk" style="width:100%">🖼️ Galeriden<input type="file" accept="image/*" hidden id="fotoSec"></label>
        </div>
        ${k.fotoVar ? `<button class="dugme duz" id="fotoSil" style="width:100%;margin-top:4px">Fotoğrafı kaldır</button>` : ""}
      </div>

      ${bekleyen.length ? `<div class="kart"><h3>📤 Gönderilmeyi bekleyenler</h3>
        <p class="soluk">${bekleyen.length} kayıt telefonda bekliyor (fotoğraf, video, imza veya teslimat bilgisi).</p>
        <button class="dugme ikincil" id="gonder">Şimdi göndermeyi dene</button></div>` : ""}

      <div class="kart">
        <a class="dugme ikincil" href="#/sifre">🔑 Şifremi değiştir</a>
        <div class="bosluk"></div>
        <button class="dugme duz" id="cikis">Çıkış yap</button>
      </div>
      <div class="altbilgi">kizilaycukurovagonullu.com.tr<br>Raks&amp;Ay Yazılım tarafından şubeye armağandır<br>Sürüm ${e(Telefon.surum())}</div>
    </div>`;
  fotoAdresi(k).then(url => {
    const a = $("#avatar");
    if (url && a) { a.textContent = ""; a.style.backgroundImage = `url('${url}')`; }
  });
  const fotoYukle = async ev => {
    const d = ev.target.files[0]; ev.target.value = "";
    if (!d) return;
    try {
      balon("Fotoğraf yükleniyor…");
      const f = new FormData();
      f.append("dosya", await kareKirp(d), "profil.jpg");
      Oturum.kullanici = await api("/api/auth/ben/foto", { yontem: "POST", form: f });
      balon("Profil fotoğrafınız kaydedildi.", "iyi");
      yonlendir();
    } catch (h) { balon(h.message, "kotu"); }
  };
  $("#fotoCek").onchange = fotoYukle;
  $("#fotoSec").onchange = fotoYukle;
  const fs = $("#fotoSil");
  if (fs) fs.onclick = async () => {
    if (!confirm("Profil fotoğrafınız kaldırılsın mı?")) return;
    try { Oturum.kullanici = await api("/api/auth/ben/foto", { yontem: "DELETE" }); yonlendir(); }
    catch (h) { balon(h.message, "kotu"); }
  };

  const g = $("#gonder");
  if (g) g.onclick = async () => {
    g.disabled = true; g.textContent = "Gönderiliyor…";
    const s = await kuyruguIsle();
    if (s.sorun) balon(s.sorun, "kotu");
    yonlendir();
  };
  $("#cikis").onclick = async () => {
    if (bekleyen.length && !confirm("Telefonda gönderilmemiş kayıtlar var. Çıkış yaparsanız internet gelince gönderilemezler. Yine de çıkılsın mı?")) return;
    Oturum.kapat();
    git("#/giris", true);
  };
}

// =====================================================================
// BAŞLANGIÇ
// =====================================================================
window.yonlendir = yonlendir;
window.addEventListener("hashchange", yonlendir);
window.addEventListener("online", () => { kuyruguIsle(); yokla(); });
window.onOneGeldi = () => {
  if (!Oturum.token) return;
  yokla(); kuyruguIsle();
  if (["#/gorevler", "#/cagrilar", "#/bildirimler"].includes(location.hash)) yonlendir();
};

$("#kayanMetin").innerHTML = BASKAN_MESAJI;
$("#kayanMetin2").innerHTML = BASKAN_MESAJI;

(async function basla() {
  const acilis = $("#acilis");
  const bekle = new Promise(r => setTimeout(r, 1800));
  if (location.hash === "#/teslim-bitti") location.replace("#/gorevler");
  await yonlendir();
  await bekle;
  acilis.classList.add("bitti");
  setTimeout(() => acilis.remove(), 600);
  if (Oturum.token) { yokla(); kuyruguIsle(); }
  setInterval(() => { if (Oturum.token) { yokla(); kuyruguIsle(); } }, 30000);
})();
