/* Tarayıcıda (iPhone / web uygulaması) çalışırken Android köprüsünün (window.Telefon) yerini tutar:
   anlık bildirimler (Web Push), kamerayla barkod okuma, titreşim, internetsiz açılış.
   Android uygulamasında window.Telefon zaten vardır; o zaman bu dosya hiçbir şey yapmaz. */
(function () {
  if (window.Telefon) return;
  window.WEB_SURUMU = true;
  document.documentElement.classList.add("web");

  const ios = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
  const eklenmis = navigator.standalone === true || matchMedia("(display-mode: standalone)").matches;
  const bildirimDestegi = "serviceWorker" in navigator && "PushManager" in window && "Notification" in window;
  const oku = k => { try { return localStorage.getItem(k); } catch (e) { return null; } };
  const yaz = (k, v) => { try { localStorage.setItem(k, v); } catch (e) {} };

  // ---------- Servis çalışanı ----------
  let kayit = null;
  if ("serviceWorker" in navigator) {
    kayit = navigator.serviceWorker.register("sw.js", { scope: "./" }).catch(() => null);
  }

  // ---------- Anlık bildirimler ----------
  const b64 = s => { s = s.replace(/-/g, "+").replace(/_/g, "/"); const d = atob(s + "===".slice((s.length + 3) % 4)); return Uint8Array.from(d, c => c.charCodeAt(0)); };
  async function abonelikGonder() {
    const token = oku("token");
    if (!token || !bildirimDestegi || Notification.permission !== "granted") return false;
    const r = await kayit; if (!r) return false;
    let a = await r.pushManager.getSubscription();
    if (!a) {
      const k = await (await fetch("/api/web-bildirim/anahtar")).json();
      a = await r.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: b64(k.anahtar) });
    }
    const j = a.toJSON();
    const c = await fetch("/api/web-bildirim/abonelik", {
      method: "POST", headers: { "Content-Type": "application/json", Authorization: "Bearer " + token },
      body: JSON.stringify({ endpoint: j.endpoint, keys: j.keys }),
    });
    return c.ok;
  }
  async function bildirimleriAc() {
    const izin = await Notification.requestPermission();
    if (izin !== "granted") return false;
    return abonelikGonder().catch(() => false);
  }
  async function abonelikBirak() {
    try {
      const r = await kayit; const a = r && await r.pushManager.getSubscription();
      if (!a) return;
      fetch("/api/web-bildirim/abonelik-sil", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ endpoint: a.endpoint }) }).catch(() => {});
      await a.unsubscribe();
    } catch (e) {}
  }

  // ---------- Kamerayla barkod okuma ----------
  let zxingYukleniyor = null;
  const zxingYukle = () => zxingYukleniyor || (zxingYukleniyor = new Promise((coz, red) => {
    if (window.ZXing) return coz(window.ZXing);
    const s = document.createElement("script");
    s.src = "zxing.min.js"; s.onload = () => window.ZXing ? coz(window.ZXing) : red(); s.onerror = () => { zxingYukleniyor = null; red(); };
    document.head.appendChild(s);
  }));
  async function barkodOku() {
    const bitir = kod => { if (window.barkodGeldi) window.barkodGeldi(kod); };
    const elle = () => bitir((prompt("Barkod numarasını yazın:") || "").trim() || null);
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) return elle();
    const ekran = document.createElement("div");
    ekran.className = "barkod-ekran";
    ekran.innerHTML = '<video playsinline muted autoplay></video><div class="cerceve"></div>' +
      '<div class="alt"><span>Barkodu çerçevenin içine getirin</span><button type="button" data-elle>Elle yaz</button><button type="button" data-kapat>Vazgeç</button></div>';
    document.body.appendChild(ekran);
    let okuyucu = null, bitti = false;
    const kapat = kod => {
      if (bitti) return; bitti = true;
      try { okuyucu && okuyucu.reset(); } catch (e) {}
      const v = ekran.querySelector("video"); if (v.srcObject) v.srcObject.getTracks().forEach(t => t.stop());
      ekran.remove();
      if (kod === undefined) return;
      bitir(kod);
    };
    ekran.querySelector("[data-kapat]").onclick = () => kapat(null);
    ekran.querySelector("[data-elle]").onclick = () => { kapat(); elle(); };
    try {
      const Z = await zxingYukle();
      okuyucu = new Z.BrowserMultiFormatReader();
      const sonuc = await okuyucu.decodeOnceFromConstraints({ video: { facingMode: "environment" } }, ekran.querySelector("video"));
      try { navigator.vibrate && navigator.vibrate(120); } catch (e) {}
      kapat(sonuc && sonuc.getText ? sonuc.getText() : String(sonuc || ""));
    } catch (e) {
      if (bitti) return;
      kapat();
      alert("Kamera açılamadı. Kamera iznini kontrol edin; şimdilik barkodu elle yazabilirsiniz.");
      elle();
    }
  }

  window.Telefon = {
    oturumKaydet() { setTimeout(() => { ipucuGoster(); abonelikGonder().catch(() => {}); }, 800); },
    oturumKapat() { abonelikBirak(); },
    goruldu() {},
    titret() { try { navigator.vibrate && navigator.vibrate([300, 150, 300]); } catch (e) {} },
    surum() { return "Web"; },
    barkodOku() { barkodOku(); },
  };
  window.WebBildirim = { destek: bildirimDestegi, ac: bildirimleriAc, durum: () => bildirimDestegi ? Notification.permission : "yok" };

  // ---------- Yol tarifleri (alt bilgi kutucukları) ----------
  function kutucuk(metin, dugme, tikla, anahtar) {
    if (document.querySelector(".anaekran")) return;
    const d = document.createElement("div");
    d.className = "anaekran";
    d.innerHTML = "<span>" + metin + "</span>" + (dugme ? '<button class="ac">' + dugme + "</button>" : "") + '<button class="x" aria-label="Kapat">✕</button>';
    d.querySelector(".x").onclick = () => { d.remove(); yaz(anahtar, "kapali"); };
    if (dugme) d.querySelector(".ac").onclick = async () => { d.remove(); const ok = await tikla(); if (!ok) alert("Bildirim izni verilmedi. Ayarlar → Bildirimler bölümünden açabilirsiniz."); };
    document.body.appendChild(d);
  }
  function ipucuGoster() {
    if (ios && !eklenmis) {
      if (oku("anaEkranIpucu") !== "kapali")
        kutucuk("📲 Uygulama gibi kullanmak ve <b>bildirim</b> almak için alttaki <b>Paylaş</b> düğmesine, sonra <b>Ana Ekrana Ekle</b>'ye dokunun.", null, null, "anaEkranIpucu");
      return;
    }
    if (oku("token") && bildirimDestegi && Notification.permission === "default" && oku("bildirimIpucu") !== "kapali")
      kutucuk("🔔 Görev ve kan bağışı çağrılarından anında haberdar olmak için bildirimleri açın.", "Aç", bildirimleriAc, "bildirimIpucu");
  }
  addEventListener("DOMContentLoaded", () => {
    ipucuGoster();
    abonelikGonder().catch(() => {}); // izin varsa aboneliği tazele
  });
})();
