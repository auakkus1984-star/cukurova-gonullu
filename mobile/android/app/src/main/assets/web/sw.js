/* Çukurova Gönüllü — iPhone / web uygulaması servis çalışanı:
   anlık bildirimleri gösterir ve uygulamanın internetsiz açılabilmesi için dosyaları saklar. */
const ONBELLEK = "cg-v1";
const DOSYALAR = ["./", "index.html", "stil.css", "tarayici.js", "kuyruk.js", "uygulama.js", "img/logo.png", "img/logo-beyaz.png", "img/gonullu.jpg", "img/ataturk-imza.png", "img/ikon-180.png"];

self.addEventListener("install", e => {
  e.waitUntil(caches.open(ONBELLEK).then(c => c.addAll(DOSYALAR)).catch(() => {}).then(() => self.skipWaiting()));
});
self.addEventListener("activate", e => {
  e.waitUntil(caches.keys().then(k => Promise.all(k.filter(x => x !== ONBELLEK).map(x => caches.delete(x)))).then(() => self.clients.claim()));
});
// Önce internet, yoksa saklanan dosya (API istekleri hiç saklanmaz)
self.addEventListener("fetch", e => {
  const u = new URL(e.request.url);
  if (e.request.method !== "GET" || u.origin !== location.origin || !u.pathname.startsWith("/uygulama/")) return;
  e.respondWith(fetch(e.request).then(c => {
    if (c.ok) { const k = c.clone(); caches.open(ONBELLEK).then(o => o.put(e.request, k)); }
    return c;
  }).catch(() => caches.match(e.request, { ignoreSearch: true }).then(c => c || caches.match("index.html"))));
});

self.addEventListener("push", e => {
  let v = {};
  try { v = e.data ? e.data.json() : {}; } catch (x) { v = { baslik: "Çukurova Gönüllü", metin: e.data ? e.data.text() : "" }; }
  const acil = v.tur === "KanBagisi" || v.tur === "Afet";
  e.waitUntil(self.registration.showNotification(v.baslik || "Çukurova Gönüllü", {
    body: v.metin || "", icon: "img/ikon-180.png", badge: "img/ikon-180.png",
    tag: v.id || undefined, renotify: true, requireInteraction: acil,
    vibrate: acil ? [300, 150, 300, 150, 300] : [200],
    data: { hedef: v.hedef || "#/bildirimler" },
  }));
});

self.addEventListener("notificationclick", e => {
  e.notification.close();
  const adres = new URL("./" + (e.notification.data && e.notification.data.hedef || ""), self.registration.scope).href;
  e.waitUntil(self.clients.matchAll({ type: "window", includeUncontrolled: true }).then(l => {
    for (const c of l) if (c.url.startsWith(self.registration.scope)) { c.navigate(adres).catch(() => {}); return c.focus(); }
    return self.clients.openWindow(adres);
  }));
});
