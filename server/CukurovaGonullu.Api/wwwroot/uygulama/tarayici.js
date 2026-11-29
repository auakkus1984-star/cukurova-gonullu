/* Tarayıcıda (iPhone / web uygulaması) çalışırken Android köprüsünün yerini tutar.
   Android uygulamasında window.Telefon zaten vardır; bu dosya o zaman hiçbir şey yapmaz. */
(function () {
  if (window.Telefon) return;
  window.WEB_SURUMU = true;
  window.Telefon = {
    oturumKaydet() {}, oturumKapat() {}, goruldu() {},
    titret() { try { navigator.vibrate && navigator.vibrate(200); } catch (e) {} },
    surum() { return "Web"; },
  };
  document.documentElement.classList.add("web");

  // iPhone'da Safari'den açıldıysa (ana ekrana eklenmemişse) kısa bir yol tarifi göster
  const ios = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
  const eklenmis = navigator.standalone === true || matchMedia("(display-mode: standalone)").matches;
  let kapali = false; try { kapali = localStorage.getItem("anaEkranIpucu") === "kapali"; } catch (e) {}
  if (ios && !eklenmis && !kapali) {
    addEventListener("DOMContentLoaded", () => {
      const d = document.createElement("div");
      d.className = "anaekran";
      d.innerHTML = '<span>📲 Uygulama gibi kullanmak için alttaki <b>Paylaş</b> düğmesine, sonra <b>Ana Ekrana Ekle</b>\'ye dokunun.</span><button aria-label="Kapat">✕</button>';
      d.querySelector("button").onclick = () => { d.remove(); try { localStorage.setItem("anaEkranIpucu", "kapali"); } catch (e) {} };
      document.body.appendChild(d);
    });
  }
})();
