"use strict";
/* Faaliyet paylaşımları: kermes, ziyaret, resmî buluşma — fotoğraf, kısa video ve not; vitrinde yayınlanır. Ay Yazılım */

Modul.ekle({
  id: "paylasimlar", ad: "Faaliyet paylaşımları", ikon: "📸", grup: "Kurumsal", gorunur: Yetki.gorevYonetim,
  async ac(alan) {
    alan.innerHTML = sayfaBasligi("Faaliyet paylaşımları", `Kermes, ziyaret ve buluşmalardan kareler · yayındakiler <a href="/#faaliyetler" target="_blank">ana sayfada</a> görünür`, `<button class="btn" id="pYeni">＋ Yeni paylaşım</button>`) + `<div id="pListe"></div>`;
    const yukle = async () => {
      const l = await apiGet("/api/paylasimlar/tum");
      const k = $("#pListe");
      if (!l.length) { k.innerHTML = `<div class="kart bos">Henüz paylaşım yok. İlk faaliyetinizi ekleyin 📸</div>`; return; }
      k.innerHTML = `<div class="pay-izgara">${l.map(p => {
        const kapak = p.medyalar.find(m => m.tip === "Foto");
        const vid = p.medyalar.filter(m => m.tip === "Video").length, fot = p.medyalar.filter(m => m.tip === "Foto").length;
        return `<div class="pay-kart" data-id="${p.id}"><div class="pay-kapak" ${kapak ? `data-kapak="${e(kapak.adres)}"` : ""}>${!kapak ? (p.youtube ? "▶ YouTube" : vid ? "🎥 Video" : "📷 Fotoğraf yok") : ""}</div>
          <div class="pay-ic"><div class="pay-ust">${p.yayinda ? rozet("Yayında", "yesil") : rozet("Taslak", "sari")}<span class="saat">${gun(p.tarih)}</span></div>
          <b>${e(p.baslik)}</b><small>${e(p.yer || "")}</small><small>${fot ? `📷 ${fot} ` : ""}${vid ? `🎥 ${vid} ` : ""}${p.youtube ? "▶ YouTube" : ""}</small></div></div>`;
      }).join("")}</div>`;
      $$(".pay-kart", k).forEach(c => c.onclick = () => paylasimDuzenle(l.find(p => p.id === c.dataset.id), yukle));
      $$("[data-kapak]", k).forEach(async d => { try { d.style.backgroundImage = `url(${await blobUrl(d.dataset.kapak)})`; } catch { } });
    };
    $("#pYeni").onclick = () => paylasimFormu(null, yukle);
    await yukle();
  },
});

const PAYLASIM_ALANLARI = [
  { ad: "baslik", etiket: "Başlık", zorunlu: true, genis: true, yerTutucu: "Örn. Çukurova Kaymakamımızı ziyaret ettik" },
  { ad: "tarih", etiket: "Tarih", tur: "tarih", zorunlu: true }, { ad: "yer", etiket: "Yer", yerTutucu: "Örn. Çukurova Kaymakamlığı" },
  { ad: "metin", etiket: "Kısa not", tur: "alan", satir: 4, genis: true, yerTutucu: "Bugün … ziyaret ettik, … konuştuk. Desteklerinden dolayı teşekkür ederiz." },
  { ad: "youtubeAdresi", etiket: "YouTube adresi (uzun videolar için, isteğe bağlı)", genis: true, yerTutucu: "https://youtu.be/…" },
];
async function paylasimFormu(p, sonra) {
  const s = await formPenceresi({
    baslik: p ? "Paylaşımı düzenle" : "Yeni faaliyet paylaşımı", alanlar: PAYLASIM_ALANLARI, deger: p || { tarih: bugunIso() },
    dugme: p ? "Kaydet" : "Devam: fotoğraf / video ekle",
    kaydet: v => (p ? apiPut("/api/paylasimlar/" + p.id, { ...v, yayinda: p.yayinda }) : apiPost("/api/paylasimlar", { ...v, yayinda: false })),
  });
  if (!s) return;
  sonra?.();
  paylasimDuzenle(s, sonra);
}

function fotoKucult(dosya, enBuyuk = 1920) {
  return new Promise(coz => {
    if (!dosya.type.startsWith("image/") || dosya.size < 600 * 1024) return coz(dosya);
    const img = new Image();
    img.onload = () => {
      const o = Math.min(1, enBuyuk / Math.max(img.width, img.height));
      const c = document.createElement("canvas"); c.width = Math.round(img.width * o); c.height = Math.round(img.height * o);
      c.getContext("2d").drawImage(img, 0, 0, c.width, c.height);
      URL.revokeObjectURL(img.src);
      c.toBlob(b => coz(b && b.size < dosya.size ? new File([b], dosya.name.replace(/\.\w+$/, "") + ".jpg", { type: "image/jpeg" }) : dosya), "image/jpeg", 0.86);
    };
    img.onerror = () => coz(dosya);
    img.src = URL.createObjectURL(dosya);
  });
}
function videoSuresi(dosya) {
  return new Promise(coz => {
    const v = document.createElement("video"); v.preload = "metadata";
    v.onloadedmetadata = () => { URL.revokeObjectURL(v.src); coz(v.duration); };
    v.onerror = () => coz(0);
    v.src = URL.createObjectURL(dosya);
  });
}
function ilerlemeliYukle(yol, dosya, ilerleme) {
  return new Promise((coz, red) => {
    const x = new XMLHttpRequest(), f = new FormData();
    f.append("dosya", dosya, dosya.name);
    x.open("POST", yol);
    x.setRequestHeader("Authorization", "Bearer " + oturum.token);
    x.upload.onprogress = ev => { if (ev.lengthComputable) ilerleme(ev.loaded / ev.total); };
    x.onload = () => {
      let v = null; try { v = JSON.parse(x.responseText); } catch { }
      if (x.status >= 200 && x.status < 300) coz(v);
      else red(new Error(v?.detail || v?.title || (x.status === 413 ? "Dosya çok büyük." : "Yüklenemedi (" + x.status + ").")));
    };
    x.onerror = () => red(new Error("Bağlantı koptu, dosya yüklenemedi."));
    x.send(f);
  });
}

async function paylasimDuzenle(p, sonra) {
  const pen = pencere(`<h3>${e(p.baslik)} ${p.yayinda ? rozet("Yayında", "yesil") : rozet("Taslak", "sari")}</h3>
    <div class="ozet-satir"><span>📅 <b>${gun(p.tarih)}</b></span>${p.yer ? `<span>📍 <b>${e(p.yer)}</b></span>` : ""}${p.youtube ? `<span>▶ YouTube eklendi</span>` : ""}</div>
    ${p.metin ? `<p style="white-space:pre-line;margin-top:0">${e(p.metin)}</p>` : ""}
    <div class="mesaj u" style="font-size:13.5px">📌 Yüzü görünen kişilerin paylaşım iznini aldığınızdan emin olun. Yardım alan aile ve çocukların yüzü paylaşılmaz.</div>
    <div class="araclar"><label class="btn ikincil kucuk" style="cursor:pointer">📷 Fotoğraf / 🎥 video ekle<input type="file" id="pDosya" accept="image/jpeg,image/png,image/webp,video/mp4,video/quicktime,video/webm" multiple hidden></label>
      <span class="not">Fotoğraflar otomatik küçültülür · video en fazla 60 MB (yaklaşık 1 dakika)</span></div>
    <div id="pYuk"></div><div class="medya-izgara" id="pMedya"></div>
    <div class="alt" style="flex-wrap:wrap;margin-top:16px"><button class="btn ikincil" data-sil>Sil</button><button class="btn ikincil" data-d>Bilgileri düzenle</button>
      ${p.yayinda ? `<button class="btn ikincil" data-y="0">Yayından kaldır</button>` : `<button class="btn yesil" data-y="1">🌐 Yayınla</button>`}<button class="btn" data-k>Kapat</button></div>`, { genislik: "cok-genis" });
  const yenile = async () => { const l = await apiGet("/api/paylasimlar/tum"); const y = l.find(x => x.id === p.id); if (y) { p = y; medyaCiz(); } sonra?.(); };
  const medyaCiz = () => {
    const k = $("#pMedya", pen);
    k.innerHTML = p.medyalar.length ? p.medyalar.map((m, i) => `<div data-m="${m.id}"><span>${m.tip === "Video" ? "🎥 Video" : i === 0 ? "⭐ Kapak" : "📷"}</span>
      <button class="mb sil" title="Sil" data-ms="${m.id}">✕</button>${m.tip === "Foto" && i ? `<button class="mb kap" title="Kapak yap" data-mk="${m.id}">⭐</button>` : ""}</div>`).join("") : `<div class="bos" style="grid-column:1/-1;aspect-ratio:auto">Henüz fotoğraf veya video yok.</div>`;
    p.medyalar.forEach(async m => {
      const d = $(`[data-m="${m.id}"]`, k); if (!d) return;
      try { const u = await blobUrl(m.adres); d.insertAdjacentHTML("afterbegin", m.tip === "Video" ? `<video src="${u}" muted preload="metadata"></video>` : `<img src="${u}" alt="">`); } catch { }
    });
    $$("[data-ms]", k).forEach(b => b.onclick = async () => { if (!await onayla("Bu dosya silinecek.")) return; try { await apiDel("/api/paylasimlar/medya/" + b.dataset.ms); blobUrlOnbellek.delete(`/api/paylasimlar/medya/${b.dataset.ms}`); yenile(); } catch (x) { balon(x.message, "kotu"); } });
    $$("[data-mk]", k).forEach(b => b.onclick = async () => { try { await apiPost(`/api/paylasimlar/medya/${b.dataset.mk}/kapak`); yenile(); } catch (x) { balon(x.message, "kotu"); } });
  };
  medyaCiz();
  $("#pDosya", pen).onchange = async ev => {
    const dosyalar = [...ev.target.files]; ev.target.value = "";
    const yuk = $("#pYuk", pen);
    for (const d0 of dosyalar) {
      const satir = document.createElement("div");
      satir.className = "yuk-satir"; satir.innerHTML = `<span>${e(d0.name)}</span><div class="cubuk"><i></i></div><small>hazırlanıyor…</small>`;
      yuk.appendChild(satir);
      const durum = t => $("small", satir).textContent = t;
      try {
        if (d0.type.startsWith("video/")) {
          if (d0.size > 60 * 1024 * 1024) throw new Error("Video 60 MB'tan büyük. Kısaltın ya da YouTube'a yükleyip adresini ekleyin.");
          const sn = await videoSuresi(d0);
          if (sn > 95) throw new Error(`Video ${Math.round(sn)} saniye. En fazla yaklaşık 1,5 dakika olmalı; uzun videolar için YouTube adresi ekleyin.`);
        }
        const d = await fotoKucult(d0);
        durum("yükleniyor…");
        await ilerlemeliYukle(`/api/paylasimlar/${p.id}/medya`, d, o => { $("i", satir).style.width = Math.round(o * 100) + "%"; durum("%" + Math.round(o * 100)); });
        durum("✅ yüklendi"); setTimeout(() => satir.remove(), 1500);
      } catch (x) { satir.classList.add("hata"); durum(x.message); }
    }
    yenile();
  };
  $("[data-k]", pen).onclick = pen.kapat;
  $("[data-d]", pen).onclick = () => { pen.kapat(); paylasimFormu(p, sonra); };
  $("[data-sil]", pen).onclick = async () => { if (!await onayla("Paylaşım ve tüm fotoğraf/videoları silinecek.", { evet: "Sil" })) return; try { await apiDel("/api/paylasimlar/" + p.id); pen.kapat(); balon("Silindi."); sonra?.(); } catch (x) { balon(x.message, "kotu"); } };
  $("[data-y]", pen).onclick = async ev => {
    const yayin = ev.target.dataset.y === "1";
    if (yayin && !p.medyalar.length && !p.youtube && !await onayla("Bu paylaşımda fotoğraf veya video yok. Yine de yayınlansın mı?")) return;
    if (yayin && !await onayla("Paylaşım ana sayfada herkese açık görünecek. Görüntülerdeki kişilerin izni alındı mı?", { baslik: "Yayınla", evet: "Evet, yayınla" })) return;
    try {
      await apiPut("/api/paylasimlar/" + p.id, { baslik: p.baslik, metin: p.metin, tarih: p.tarih, yer: p.yer, youtubeAdresi: p.youtubeAdresi, yayinda: yayin });
      balon(yayin ? "Yayınlandı 🌐 Ana sayfada görünüyor." : "Yayından kaldırıldı."); pen.kapat(); sonra?.();
    } catch (x) { balon(x.message, "kotu"); }
  };
}
