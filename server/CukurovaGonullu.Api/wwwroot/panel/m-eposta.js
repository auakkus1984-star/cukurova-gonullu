"use strict";
/* Kurum maili (Microsoft 365 / Outlook): gelen-giden kutusu, okuma, yanıt, iletme, gelen evrak kaydı. Ay Yazılım */
const EP_KLASOR = [["inbox", "📥", "Gelen kutusu"], ["sentitems", "📤", "Gönderilen"], ["drafts", "📝", "Taslaklar"], ["archive", "🗄️", "Arşiv"], ["junkemail", "🚫", "Gereksiz"], ["deleteditems", "🗑️", "Silinen"]];
const epKisi = a => a ? (a.ad && a.ad !== a.eposta ? `${a.ad} <${a.eposta}>` : a.eposta || "") : "";
const epBoyut = b => b > 1048576 ? (b / 1048576).toFixed(1) + " MB" : Math.max(1, Math.round(b / 1024)) + " KB";

Modul.ekle({
  id: "eposta", ad: "Kurum maili", ikon: "📧", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan, [sonuc]) {
    if (sonuc) {
      history.replaceState(null, "", "#/eposta");
      if (sonuc.startsWith("ok:")) { localStorage.setItem("epKutu", sonuc.slice(3)); balon("Kurum mailiniz bağlandı. 🎉"); }
    }
    const d = await apiGet("/api/eposta/durum");
    const hataKutusu = sonuc?.startsWith("hata:") ? `<div class="mesaj h" style="margin-bottom:14px"><b>Microsoft bağlantısı kurulamadı:</b> ${e(sonuc.slice(5))}</div>` : "";
    if (!d.etkin) { alan.innerHTML = sayfaBasligi("Kurum maili") + hataKutusu + epKurulum(d); return; }
    if (!d.baglantilar.length) {
      alan.innerHTML = sayfaBasligi("Kurum maili", "@kizilay.org.tr kurum e-postanız panelin içinde") + hataKutusu + `
        <div class="kart ep-bos"><div class="ep-logo">📧</div><h3>Kurum hesabınızı bağlayın</h3>
          <p>Microsoft'un kendi giriş sayfası açılır; kurum e-postanız ve şifrenizle giriş yapıp izin verirsiniz.<br>
          <b>Şifreniz bu sisteme hiç yazılmaz ve saklanmaz.</b> Bağlantıyı istediğiniz an kaldırabilirsiniz.</p>
          <button class="btn" id="epBagla">🔗 Microsoft ile bağlan</button></div>`;
      $("#epBagla").onclick = epBaglan;
      return;
    }
    let kutu = d.baglantilar.find(b => b.id === localStorage.getItem("epKutu")) || d.baglantilar[0];
    let klasor = "inbox", ara = "", sayfa = 0, liste = [], secili = null;
    alan.innerHTML = sayfaBasligi("Kurum maili", "", `<button class="btn ikincil" id="epAyar">⚙️ Hesaplar</button><button class="btn" id="epYeni">✉️ Yeni ileti</button>`) + hataKutusu + `
      <div class="ep">
        <aside class="ep-sol">
          <select id="epKutu">${d.baglantilar.map(b => `<option value="${b.id}">${e(b.eposta)}${b.subeKutusu ? " · şube" : ""}${b.benim ? "" : " (" + e(b.adSoyad || "") + ")"}</option>`).join("")}</select>
          <nav id="epKlasor">${EP_KLASOR.map(([k, i, a]) => `<button data-k="${k}"><span>${i}</span>${a}<b></b></button>`).join("")}</nav>
        </aside>
        <section class="ep-orta"><div class="ep-ara"><input type="search" id="epAra" placeholder="🔎 E-postalarda ara…"></div><div id="epListe" class="ep-liste"></div></section>
        <section class="ep-sag" id="epOku"><div class="ep-yer">Okumak için soldan bir ileti seçin.</div></section>
      </div>`;
    $("#epKutu").value = kutu.id;
    const yol = s => `/api/eposta/${kutu.id}${s}`;
    const klasorCiz = (okunmamis) => $$("#epKlasor button").forEach(b => {
      b.classList.toggle("s", b.dataset.k === klasor);
      if (b.dataset.k === klasor && okunmamis !== undefined) $("b", b).textContent = okunmamis || "";
    });
    const satir = m => `<div class="ep-s${m.okundu ? "" : " yeni"}${secili === m.id ? " s" : ""}" data-id="${e(m.id)}">
        <div class="ep-s1"><span>${e(klasor === "sentitems" || klasor === "drafts" ? "Kime: " + (m.kime.map(k => k.ad || k.eposta).join(", ") || "—") : (m.kimden?.ad || m.kimden?.eposta || "—"))}</span><time>${kisaTarih(m.tarih)}</time></div>
        <div class="ep-s2">${m.onemli ? "❗ " : ""}${m.ekVar ? "📎 " : ""}${e(m.konu || "(konu yok)")}</div>
        <div class="ep-s3">${e(m.onizleme)}</div></div>`;
    const listeCiz = (dahaVar) => {
      const l = $("#epListe");
      l.innerHTML = liste.length ? liste.map(satir).join("") + (dahaVar ? `<button class="btn ikincil kucuk ep-daha" id="epDaha">Daha eski iletiler</button>` : "") : `<div class="ep-yer">${ara ? "Aramaya uyan ileti yok." : "Bu klasör boş."}</div>`;
      $$(".ep-s", l).forEach(s => s.onclick = () => oku(s.dataset.id));
      $("#epDaha")?.addEventListener("click", () => { sayfa++; yukle(true); });
    };
    const yukle = async (ekle = false) => {
      if (!ekle) { sayfa = 0; $("#epListe").innerHTML = `<div class="yuk">Yükleniyor…</div>`; }
      try {
        const r = await apiGet(yol(`/mesajlar?klasor=${klasor}&sayfa=${sayfa}${ara ? "&ara=" + encodeURIComponent(ara) : ""}`));
        liste = ekle ? liste.concat(r.mesajlar) : r.mesajlar;
        klasorCiz(r.okunmamis); listeCiz(r.dahaVar);
      } catch (x) { epHata($("#epListe"), x, kutu); }
    };
    const oku = async id => {
      secili = id;
      $$(".ep-s").forEach(s => s.classList.toggle("s", s.dataset.id === id));
      const o = $("#epOku"); o.innerHTML = `<div class="yuk">Açılıyor…</div>`;
      $(".ep").classList.add("okuyor");
      let m;
      try { m = await apiGet(yol(`/mesajlar/${encodeURIComponent(id)}`)); } catch (x) { return epHata(o, x, kutu); }
      const li = liste.find(x => x.id === id); if (li && !li.okundu) { li.okundu = true; $(`.ep-s[data-id="${CSS.escape(id)}"]`)?.classList.remove("yeni"); }
      const z = m.ozet, ekler = m.ekler.filter(a => !a.satirici);
      o.innerHTML = `<div class="ep-oku-ust">
          <button class="btn ikincil kucuk ep-geri" id="epGeri">← Liste</button>
          <h3>${m.ozet.onemli ? "❗ " : ""}${e(z.konu || "(konu yok)")}</h3>
          <dl class="ep-bas"><dt>Kimden</dt><dd>${e(epKisi(z.kimden))}</dd><dt>Kime</dt><dd>${e(z.kime.map(epKisi).join("; "))}</dd>
          ${m.bilgi.length ? `<dt>Bilgi</dt><dd>${e(m.bilgi.map(epKisi).join("; "))}</dd>` : ""}<dt>Tarih</dt><dd>${tarih(z.tarih)}</dd></dl>
          ${ekler.length ? `<div class="ep-ekler">${ekler.map(a => `<button class="ep-ek" data-a="${e(a.id)}" ${a.dosya ? "" : "disabled"}>📎 ${e(a.ad)} <small>${epBoyut(a.boyut)}</small></button>`).join("")}</div>` : ""}
          <div class="ep-dugme"><button class="btn kucuk" data-t="yanitla">↩️ Yanıtla</button><button class="btn ikincil kucuk" data-t="tumunu">↩️ Tümünü yanıtla</button><button class="btn ikincil kucuk" data-t="ilet">↪️ İlet</button>
            <span class="bosluk"></span><button class="btn ikincil kucuk" id="epEvrak">📨 Gelen evrak olarak kaydet</button><button class="btn ikincil kucuk" id="epYaz">🖨️</button></div>
        </div>
        <div class="ep-resim" id="epResimBar" hidden>🛡️ Gizliliğiniz için dış resimler gösterilmedi. <button class="btn ikincil kucuk" id="epResim">Resimleri göster</button></div>
        <iframe class="ep-govde" sandbox="allow-popups allow-popups-to-escape-sandbox" referrerpolicy="no-referrer" title="İleti"></iframe>`;
      const ifr = $(".ep-govde", o);
      const dis = /<img[^>]+src=["']?https?:/i.test(m.govde) || /url\(\s*['"]?https?:/i.test(m.govde);
      const ciz = resim => { ifr.srcdoc = epSrcdoc(m, resim); };
      ciz(false);
      if (m.govdeTipi === "html" && dis) { $("#epResimBar").hidden = false; $("#epResim").onclick = () => { ciz(true); $("#epResimBar").hidden = true; }; }
      $("#epGeri").onclick = () => $(".ep").classList.remove("okuyor");
      $$(".ep-ek", o).forEach(b => b.onclick = () => dosyaAc(yol(`/mesajlar/${encodeURIComponent(id)}/ekler/${encodeURIComponent(b.dataset.a)}`)));
      $$("[data-t]", o).forEach(b => b.onclick = () => epYaz(kutu, b.dataset.t, m, () => { if (klasor === "sentitems") yukle(); }));
      $("#epYaz").onclick = () => yazdir(z.konu || "E-posta", `<h2 style="margin:0 0 6px">${e(z.konu || "(konu yok)")}</h2>
        <p style="font-size:12px;color:#555">Kimden: ${e(epKisi(z.kimden))}<br>Kime: ${e(z.kime.map(epKisi).join("; "))}<br>Tarih: ${tarih(z.tarih)}</p><hr>
        <div style="white-space:pre-wrap">${e(epDuzMetin(m))}</div>`);
      $("#epEvrak").onclick = async ev => {
        if (!await onayla(`Bu e-posta "gelen evrak" olarak kaydedilsin mi?\n\nE-postanın aslı (.eml) ve ${ekler.length ? ekler.length + " eki" : "ekleri"} evrakın ekine konur, kayıt numarası verilir.`, { baslik: "Gelen evrak kaydı", evet: "Kaydet" })) return;
        ev.target.disabled = true;
        try {
          const r = await apiPost(yol(`/mesajlar/${encodeURIComponent(id)}/evrak`));
          const p = pencere(`<h3>📨 ${r.zaten ? "Bu e-posta zaten kayıtlı" : "Gelen evrak kaydedildi"}</h3><p style="font-size:20px;margin:6px 0"><b>${e(r.kayitNo)}</b></p>
            <p class="not">Havale ve cevap takibini evrak defterinden yapabilirsiniz.</p><div class="alt"><button class="btn ikincil" data-k>Kapat</button><button class="btn" data-g>Evrakı aç</button></div>`);
          $("[data-k]", p).onclick = p.kapat; $("[data-g]", p).onclick = () => { p.kapat(); git("evrak/" + r.id); };
        } catch (x) { balon(x.message, "kotu"); } finally { ev.target.disabled = false; }
      };
    };

    $("#epKutu").onchange = ev => { kutu = d.baglantilar.find(b => b.id === ev.target.value); localStorage.setItem("epKutu", kutu.id); secili = null; $("#epOku").innerHTML = `<div class="ep-yer">Okumak için soldan bir ileti seçin.</div>`; yukle(); };
    $$("#epKlasor button").forEach(b => b.onclick = () => { klasor = b.dataset.k; $$("#epKlasor b").forEach(x => x.textContent = ""); klasorCiz(); $(".ep").classList.remove("okuyor"); yukle(); });
    let zaman; $("#epAra").oninput = ev => { clearTimeout(zaman); zaman = setTimeout(() => { ara = ev.target.value.trim(); yukle(); }, 450); };
    $("#epYeni").onclick = () => epYaz(kutu, "yeni", null, () => { if (klasor === "sentitems") yukle(); });
    $("#epAyar").onclick = () => epHesaplar(d.baglantilar);
    klasorCiz();
    await yukle();
    yenilemeKur(() => { if (!ara && sayfa === 0 && klasor === "inbox") yukle(); }, 120000);
  },
});

async function epBaglan() {
  try { const r = await apiGet("/api/eposta/ms/baslat"); location.href = r.adres; }
  catch (x) { balon(x.message, "kotu"); }
}

function epHata(yer, x, kutu) {
  const yeniden = /yeniden bağlan/i.test(x.message);
  yer.innerHTML = `<div class="mesaj h" style="margin:12px">${e(x.message)}${yeniden ? `<div style="margin-top:10px"><button class="btn kucuk" data-yb>🔗 ${e(kutu.eposta)} için yeniden bağlan</button></div>` : ""}</div>`;
  $("[data-yb]", yer)?.addEventListener("click", epBaglan);
}

function epDuzMetin(m) {
  if (m.govdeTipi !== "html") return m.govde;
  const d = new DOMParser().parseFromString(m.govde, "text/html");
  d.querySelectorAll("style,script,head").forEach(x => x.remove());
  d.querySelectorAll("br").forEach(x => x.replaceWith("\n"));
  d.querySelectorAll("p,div,tr,li,h1,h2,h3").forEach(x => x.append("\n"));
  return (d.body?.textContent || "").replace(/\n{3,}/g, "\n\n").trim();
}

function epSrcdoc(m, resim) {
  const csp = `default-src 'none'; style-src 'unsafe-inline'; font-src data:; img-src data: cid:${resim ? " https: http:" : ""}`;
  const bas = `<meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="${csp}"><base target="_blank">
    <style>body{font-family:Calibri,Segoe UI,Arial,sans-serif;font-size:14px;color:#1F1A1B;margin:14px;word-wrap:break-word}img{max-width:100%;height:auto}pre{white-space:pre-wrap}</style>`;
  if (m.govdeTipi !== "html") return `${bas}<pre>${e(m.govde)}</pre>`;
  return bas + m.govde.replace(/<meta[^>]*http-equiv[^>]*>/gi, "").replace(/<script[\s\S]*?<\/script>/gi, "");
}

function epYaz(kutu, tur, m, sonra) {
  const z = m?.ozet, ben = kutu.eposta.toLowerCase();
  const konuOn = { yanitla: "YNT: ", tumunu: "YNT: ", ilet: "İLT: " }[tur] || "";
  const konu = z ? (/^(re|ynt|fw|fwd|ilt)\s*:/i.test(z.konu) ? z.konu : konuOn + z.konu) : "";
  let kime = "", bilgi = "";
  if (tur === "yanitla" || tur === "tumunu") kime = z.kimden?.eposta || "";
  if (tur === "tumunu") {
    const hepsi = [...z.kime, ...m.bilgi].map(a => a?.eposta).filter(a => a && a.toLowerCase() !== ben && a.toLowerCase() !== kime.toLowerCase());
    bilgi = [...new Set(hepsi)].join("; ");
  }
  const baslik = { yeni: "✉️ Yeni ileti", yanitla: "↩️ Yanıtla", tumunu: "↩️ Tümünü yanıtla", ilet: "↪️ İlet" }[tur];
  const ekler = [];
  const p = pencere(`<h3>${baslik} <small class="not">· ${e(kutu.eposta)}</small></h3>
    <div class="form-izgara" style="grid-template-columns:1fr">
      <label><span>Kime</span><input id="yKime" value="${e(kime)}" placeholder="ornek@kizilay.org.tr; ikinci@…"></label>
      <label><span>Bilgi (CC)</span><input id="yBilgi" value="${e(bilgi)}"></label>
      <label><span>Konu</span><input id="yKonu" value="${e(konu)}" maxlength="250"></label>
      <label><span>İleti</span><textarea id="yMetin" rows="10" placeholder="${tur === "yeni" ? "" : "Yazdığınız metin, önceki yazışmanın üstüne eklenir."}"></textarea></label>
    </div>
    <div class="ep-ekler" id="yEkler"></div>
    <div class="alt" style="flex-wrap:wrap"><button class="btn ikincil" id="yEk">📎 Ek ekle</button><span class="not">En fazla 3 MB</span><span class="bosluk"></span>
      <button class="btn ikincil" data-k>Vazgeç</button><button class="btn" id="yGonder">📤 Gönder</button></div>`, { genislik: "genis" });
  $("[data-k]", p).onclick = p.kapat;
  const ekCiz = () => {
    $("#yEkler", p).innerHTML = ekler.map((a, i) => `<span class="ep-ek">📎 ${e(a.ad)} <small>${epBoyut(a.boyut)}</small> <a href="#" data-s="${i}">✕</a></span>`).join("");
    $$("[data-s]", p).forEach(x => x.onclick = ev => { ev.preventDefault(); ekler.splice(+x.dataset.s, 1); ekCiz(); });
  };
  $("#yEk", p).onclick = () => {
    const i = document.createElement("input"); i.type = "file"; i.multiple = true;
    i.onchange = async () => {
      for (const f of i.files) {
        if (ekler.reduce((t, a) => t + a.boyut, 0) + f.size > 3 * 1024 * 1024) { balon("Ekler toplamı 3 MB'ı geçemez.", "kotu"); break; }
        const b64 = await new Promise((coz, red) => { const r = new FileReader(); r.onload = () => coz(String(r.result).split(",")[1] || ""); r.onerror = red; r.readAsDataURL(f); });
        ekler.push({ ad: f.name, tip: f.type || "application/octet-stream", icerikBase64: b64, boyut: f.size });
      }
      ekCiz();
    };
    i.click();
  };
  const bol = s => s.split(/[;,]/).map(x => x.trim()).filter(Boolean);
  $("#yGonder", p).onclick = async ev => {
    const govde = { tur, mesajId: m?.ozet.id || null, kime: bol($("#yKime", p).value), bilgi: bol($("#yBilgi", p).value), konu: $("#yKonu", p).value.trim(), govde: $("#yMetin", p).value, ekler: ekler.map(({ ad, tip, icerikBase64 }) => ({ ad, tip, icerikBase64 })) };
    if ((tur === "yeni" || tur === "ilet") && !govde.kime.length) return balon("Alıcı yazın.", "kotu");
    if (tur === "yeni" && !govde.konu) return balon("Konu yazın.", "kotu");
    if (!govde.govde.trim() && tur !== "ilet" && !await onayla("İleti metni boş. Yine de gönderilsin mi?")) return;
    ev.target.disabled = true; ev.target.textContent = "Gönderiliyor…";
    try { await apiPost(`/api/eposta/${kutu.id}/gonder`, govde); balon("İleti gönderildi. ✅"); p.kapat(); sonra?.(); }
    catch (x) { balon(x.message, "kotu"); ev.target.disabled = false; ev.target.textContent = "📤 Gönder"; }
  };
  setTimeout(() => (tur === "yeni" || tur === "ilet" ? $("#yKime", p) : $("#yMetin", p)).focus(), 50);
}

function epHesaplar(liste) {
  const p = pencere(`<h3>⚙️ Bağlı kurum hesapları</h3>
    <p class="not">Kendi bağladığınız hesabı yalnızca siz görürsünüz. <b>“Şube kutusu”</b> açılan hesabı kurucu, başkan ve sekreter birlikte görür (ör. şubenin ortak adresi).</p>
    <div class="ep-hesap">${liste.map(b => `<div class="kart" style="display:flex;gap:10px;align-items:center;flex-wrap:wrap;margin:8px 0">
        <div style="flex:1;min-width:200px"><b>${e(b.eposta)}</b><div class="not">${e(b.adSoyad || "")}${b.benim ? " · sizin bağlantınız" : ""} · son kullanım ${b.sonKullanim ? kisaTarih(b.sonKullanim) : "—"}</div></div>
        ${b.benim || Yetki.yonetici() ? `<label style="display:flex;gap:6px;align-items:center;margin:0"><input type="checkbox" data-sube="${b.id}" ${b.subeKutusu ? "checked" : ""} style="width:auto"> Şube kutusu</label>
        <button class="btn ikincil kucuk" data-sil="${b.id}" data-ad="${e(b.eposta)}">Bağlantıyı kaldır</button>` : ""}</div>`).join("")}</div>
    <div class="alt"><button class="btn ikincil" data-k>Kapat</button><button class="btn" data-bg>🔗 Başka hesap bağla</button></div>`, { genislik: "genis" });
  $("[data-k]", p).onclick = p.kapat;
  $("[data-bg]", p).onclick = epBaglan;
  $$("[data-sube]", p).forEach(c => c.onchange = async () => {
    try { await apiPost(`/api/eposta/baglantilar/${c.dataset.sube}/sube?acik=${c.checked}`); balon(c.checked ? "Şube kutusu olarak paylaşıldı." : "Artık yalnızca sahibi görüyor."); }
    catch (x) { c.checked = !c.checked; balon(x.message, "kotu"); }
  });
  $$("[data-sil]", p).forEach(b => b.onclick = async () => {
    if (!await onayla(`${b.dataset.ad} bağlantısı kaldırılsın mı?\n\nE-postalarınız silinmez; yalnızca bu panelin erişimi biter.`, { tehlikeli: true, evet: "Kaldır" })) return;
    try { await apiDel(`/api/eposta/baglantilar/${b.dataset.sil}`); localStorage.removeItem("epKutu"); p.kapat(); balon("Bağlantı kaldırıldı."); git("eposta"); }
    catch (x) { balon(x.message, "kotu"); }
  });
}

function epKurulum(d) {
  if (!Yetki.yonetici()) return `<div class="kart ep-bos"><div class="ep-logo">📧</div><h3>Kurum maili henüz açılmadı</h3><p>Kurucu sunucu ayarını tamamladığında burada “Microsoft ile bağlan” düğmesi çıkacak.</p></div>`;
  return `<div class="kart"><h3 style="margin-top:0">📧 Kurum mailini açmak için tek seferlik kurulum</h3>
    <p class="not">Sistem kimsenin şifresini tutmaz. Microsoft'a “bu panel kurum maillerini okuyup gönderebilsin” diye bir uygulama kaydı açılır; herkes kendi hesabıyla izin verir.</p>
    <ol class="ep-adim">
      <li><b>portal.azure.com</b> → <b>Microsoft Entra ID</b> → <b>Uygulama kayıtları</b> → <b>Yeni kayıt</b>.</li>
      <li>Ad: <code>Çukurova Gönüllü Paneli</code> · Hesap türü: <b>Herhangi bir kuruluş dizinindeki hesaplar</b>.</li>
      <li>Yeniden yönlendirme URI'si → <b>Web</b>: <code>${e(d.donusAdresi)}</code></li>
      <li><b>API izinleri</b> → Microsoft Graph → <b>Temsilci</b>: <code>Mail.ReadWrite</code>, <code>Mail.Send</code>, <code>User.Read</code>, <code>offline_access</code>.</li>
      <li><b>Sertifikalar ve gizli diziler</b> → Yeni gizli anahtar (24 ay) → <b>Değer</b>'i kopyalayın.</li>
      <li>Sunucuda <code>.env</code> dosyasına <code>MS_CLIENT_ID=</code> (Uygulama kimliği) ve <code>MS_CLIENT_SECRET=</code> yazın, <code>docker compose up -d</code>.</li>
    </ol>
    <p class="not">İlk girişte “yönetici onayı gerekiyor” çıkarsa Kızılay Bilgi İşlem'in tek seferlik onay vermesi gerekir; ekranda çıkan istek onlara gider.</p></div>`;
}
