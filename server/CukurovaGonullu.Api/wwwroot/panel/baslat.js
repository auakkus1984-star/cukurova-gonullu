"use strict";
/* Modüller yüklendikten sonra oturumu geri yükle */
if (oturum?.token) apiGet("/api/auth/ben").then(k => { oturum.kullanici = k; sessionStorage.setItem("panelOturum", JSON.stringify(oturum)); kabukBaslat(); }).catch(() => cikisYap());
