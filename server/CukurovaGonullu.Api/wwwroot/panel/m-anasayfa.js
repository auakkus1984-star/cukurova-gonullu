"use strict";
/* Panelin açılış ekranı: karşılama, hızlı işlemler, canlı bilgili büyük modül kutuları. Ay Yazılım */
const KUTU_RENK = { basvurular: 1, gorevler: 2, depo: 4, haneler: 3, cagrilar: 1, bagiscilar: 6, evrak: 2, yazilar: 5, toplantilar: 4, uyeler: 3, paylasimlar: 1, kurumsal: 5, mesajlar: 6, eposta: 2, muhasebe: 3, saatler: 2, faaliyet: 5, seffaflik: 4, kullanicilar: 2, kayan: 1, denetim: 6, pano: 2 };
const KUTU_ACIKLAMA = {
  pano: "Canlı görevler ve son teslimatlar", haneler: "Sosyal yardım dosyaları ve formlar", cagrilar: "Kan bağışı ve afet çağrıları", bagiscilar: "Etki raporu ve teşekkür mektubu",
  yazilar: "Resmî yazılar ve özel günler", toplantilar: "Hazırun, gündem, katılım", uyeler: "Üye kayıtları ve kurullar", paylasimlar: "Vitrindeki faaliyet galerisi",
  kurumsal: "Tarihçe ve yönetim kadrosu", eposta: "Outlook gelen · giden kutusu", saatler: "Hizmet saatleri ve teşekkür belgesi", faaliyet: "Yıllık faaliyet raporu", seffaflik: "Aylık şeffaflık raporu",
  kullanicilar: "Hesaplar, roller, şifreler", kayan: "Uygulamadaki kayan yazı", denetim: "Kim, ne zaman, ne yaptı",
};
Modul.liste.unshift({
  id: "anasayfa", ad: "Ana sayfa", ikon: "🏠", grup: "Genel",
  async ac(alan) {
    const k = oturum.kullanici, s = new Date().getHours();
    const selam = s < 5 ? "İyi geceler" : s < 12 ? "Günaydın" : s < 18 ? "İyi günler" : s < 22 ? "İyi akşamlar" : "İyi geceler";
    const iste = (kosul, yol) => kosul ? apiGet(yol).catch(() => null) : Promise.resolve(null);
    const [pano, basv, evrak, mesaj, mali, urun] = await Promise.all([
      iste(true, "/api/pano"), iste(!Yetki.sayman(), "/api/basvurular?durum=Bekliyor"), iste(Yetki.gorevYonetim(), "/api/evraklar/ozet"),
      iste(Yetki.gorevYonetim(), "/api/mesajlar/sayi"), iste(Yetki.muhasebe(), "/api/muhasebe/ozet"), iste(!Yetki.sayman(), "/api/urunler")]);
    if (aktifModul !== "anasayfa") return;
    const o = pano?.ozet || {};
    const kritik = urun ? urun.filter(u => u.kritikSeviye > 0 && u.stokMiktari <= u.kritikSeviye).length : 0;
    const bilgi = {
      basvurular: basv && [basv.length ? `${basv.length} başvuru onay bekliyor` : "Bekleyen başvuru yok", basv.length || null],
      gorevler: pano && [`${o.bugunGorev} görev bugün · ${o.bugunTamamlanan} tamamlandı`, null],
      depo: urun && [`${urun.length} malzeme · stok kartları`, kritik ? [`${kritik} kritik`, "s"] : null],
      evrak: evrak && [evrak.banaHavale ? `${evrak.banaHavale} evrak size havale` : `${evrak.cevapBekleyen} evrak cevap bekliyor`, (evrak.banaHavale + evrak.geciken) || null],
      mesajlar: mesaj && [mesaj.yeni ? `${mesaj.yeni} yeni mesaj` : "Yeni mesaj yok", mesaj.yeni || null],
      muhasebe: mali && [`Bu ay net: ${tl(mali.buAyGelir - mali.buAyGider)}`, mali.onayBekleyen ? [`${mali.onayBekleyen} onay`, "s"] : null],
    };
    const ozet = [[sayi(o.aktifGonullu), "aktif gönüllü"], [sayi(o.bugunGorev), "bugünkü görev"], mali ? [tl(mali.toplamBakiye).replace(",00", ""), "toplam bakiye"] : [sayi(o.buAyTeslimat), "bu ay teslimat"]];
    const hizli = [
      [Yetki.gorevYonetim(), "＋ Yeni görev", () => gorevOlustur(null)], [Yetki.depo(), "＋ Stok girişi", () => git("depo")],
      [Yetki.muhasebe(), "＋ Bağış makbuzu", () => git("muhasebe/makbuz")], [Yetki.gorevYonetim(), "＋ Gelen evrak", () => evrakFormu(null, "Gelen", null)],
      [Yetki.gorevYonetim(), "＋ Kan çağrısı", () => cagriAc(null)], [Yetki.gorevYonetim(), "＋ Faaliyet paylaşımı", () => paylasimFormu(null, null)],
    ].filter(h => h[0]);
    const gorunur = Modul.liste.filter(m => m.id !== "anasayfa" && (!m.gorunur || m.gorunur()));
    alan.innerHTML = `<div class="as-bant"><div><h1>${selam}, ${e(k.adSoyad)} 👋</h1><p>${new Date().toLocaleDateString("tr-TR", { weekday: "long", day: "numeric", month: "long", year: "numeric" })} · Türk Kızılay Adana Çukurova Şubesi</p></div>
      <div class="as-ozet">${ozet.map(([d, a]) => `<div><b>${d}</b><span>${e(a)}</span></div>`).join("")}</div></div>
      ${hizli.length ? `<div class="as-hizli">${hizli.map((h, i) => `<button data-h="${i}">${e(h[1])}</button>`).join("")}</div>` : ""}
      ${GRUPLAR.filter(g => g !== "Genel" || gorunur.some(m => m.grup === "Genel")).map(g => {
        const l = gorunur.filter(m => m.grup === g);
        return l.length ? `<div class="as-grup">${e(g)}</div><div class="as-izgara">${l.map(m => {
          const [aciklama, rz] = bilgi[m.id] || [KUTU_ACIKLAMA[m.id] || "", null];
          const [rzMetin, rzTur] = Array.isArray(rz) ? rz : [rz, ""];
          return `<a class="as-kutu" href="#/${m.id}">${rzMetin ? `<span class="as-rz ${rzTur}">${e(String(rzMetin))}</span>` : ""}<span class="as-ik k${KUTU_RENK[m.id] || 2}">${m.ikon}</span><b>${e(m.ad)}</b><small>${e(aciklama)}</small></a>`;
        }).join("")}</div>` : "";
      }).join("")}`;
    $$(".as-hizli [data-h]", alan).forEach(b => b.onclick = () => hizli[+b.dataset.h][2]());
    menuCiz({ basvurular: basv?.length || 0, evrak: evrak ? evrak.banaHavale + evrak.geciken : 0, mesajlar: mesaj?.yeni || 0 });
  },
});
