/*
 * Çevrimdışı gönderim kuyruğu.
 * Sahada internet kesilse bile fotoğraf, video, imza ve "teslimat tamamlandı" bilgisi
 * telefonda (IndexedDB) saklanır; bağlantı gelince sırayla sunucuya gönderilir.
 * Sunucu tarafı tekrar gönderimlere karşı korumalıdır (istemciId), aynı dosya iki kez kaydedilmez.
 */
(function () {
  const VT_ADI = "cukurova-kuyruk", DEPO = "gonderim";
  let vtSozu = null;

  function vt() {
    if (!vtSozu) {
      vtSozu = new Promise((coz, red) => {
        const r = indexedDB.open(VT_ADI, 1);
        r.onupgradeneeded = () => r.result.createObjectStore(DEPO, { keyPath: "id" });
        r.onsuccess = () => coz(r.result);
        r.onerror = () => red(r.error);
      });
    }
    return vtSozu;
  }

  async function islem(kip, fn) {
    const d = await vt();
    return new Promise((coz, red) => {
      const t = d.transaction(DEPO, kip);
      const s = t.objectStore(DEPO);
      const sonuc = fn(s);
      t.oncomplete = () => coz(sonuc && "result" in sonuc ? sonuc.result : undefined);
      t.onerror = () => red(t.error);
      t.onabort = () => red(t.error || new Error("Kayıt yapılamadı (telefon hafızası dolu olabilir)."));
    });
  }

  const hepsi = () => islem("readonly", s => s.getAll());
  const koy = kayit => islem("readwrite", s => s.put(kayit));
  const sil = id => islem("readwrite", s => s.delete(id));

  let calisiyor = false;

  window.Kuyruk = {
    async medyaEkle({ gorevId, tip, istemciId, blob, ad, cekimTarihi }) {
      await koy({ id: istemciId, tur: "medya", gorevId, tip, blob, ad, cekimTarihi, zaman: Date.now(), deneme: 0 });
    },

    async tamamlaEkle(gorevId, govde) {
      await koy({ id: "tamamla:" + gorevId, tur: "tamamla", gorevId, govde, zaman: Date.now(), deneme: 0 });
    },

    async liste() { return (await hepsi()).sort((a, b) => a.zaman - b.zaman); },

    async bekleyenSayisi() { return (await hepsi()).filter(x => !x.kalici).length; },

    async sil(id) { await sil(id); },

    /** Kuyruğu sunucuya gönderir. gonder(kayit) → {tamam, kalici, hata} döndürmeli. */
    async isle(gonder) {
      if (calisiyor) return { gonderilen: 0 };
      calisiyor = true;
      let gonderilen = 0, sorun = null;
      try {
        const kayitlar = await this.liste();
        for (const k of kayitlar) {
          if (k.kalici) continue;
          if (k.tur === "tamamla" &&
              kayitlar.some(m => m.tur === "medya" && m.gorevId === k.gorevId && !m.kalici && !m.gitti)) continue;
          const s = await gonder(k);
          if (s.tamam) {
            await sil(k.id); k.gitti = true; gonderilen++;
          } else if (s.kalici) {
            k.kalici = true; k.sonHata = s.hata; await koy(k); sorun = s.hata;
          } else {
            k.deneme = (k.deneme || 0) + 1; k.sonHata = s.hata; await koy(k); sorun = s.hata;
            break; // bağlantı yok: sırayı bozmadan sonra tekrar denenecek
          }
        }
      } finally {
        calisiyor = false;
      }
      return { gonderilen, sorun };
    },
  };
})();
