# Faz 2 kararları (2026-12-06)

Kapsam tasarım belgesi bölüm 2 ve 7.1'deki Faz 2 listesi. Tümü `faz-2` dalında.

## Kararlar

- **Tek izleyici döngüsü (MonitorHub):** sistem, ağ, yayında göstergesi ve Claude oturumları tek 1 sn'lik arka plan döngüsünde. Arayüz `monitor.set` ile yalnızca etkin profilde görünen modüllerin verisini ister (performans bütçesi). Oyun modunda aralıklar uzar (sistem/hız 2 sn, ping 10 sn).
- **Eşikler arayüzde:** çekirdek ham değer gönderir; CPU'nun "10 sn boyunca ≥ %90" hesabı ve RAM/GPU eşikleri arayüzde, ayarlanabilir. Eşik aşılınca arayüz "en çok kullananlar"ı ister (tam düzende, 5 sn'de bir).
- **GPU:** NVML (sürücüyle gelen `nvml.dll`), çekirdek sürücüsü yok. Yoksa GPU satırı gizlenir.
- **Yayında göstergesi:** modül değil, üst çubukta tek satır; yalnızca kullanım varken görünür.
- **Claude Code:** `idle` → "cevap bekliyor", izin bekleme durumları → "izin bekliyor"; `busy` ve tanınmayan durumlar gösterilmez. Gizli modda proje adı da gizlenir. × ile gizlenen oturum yeniden beklemeye düşünce tekrar görünür.
- **notify:** `PipeOptions.CurrentUserOnly`, tek satır JSON ≤ 4 KB, kontrol karakterleri temizlenir, dakikada 30 kart. Kart panoya "Yerel" uygulamalı normal kart olarak düşer; tıklanınca açılacak uygulama yok.
- **Göreve çevir:** mesaj metni diske yazılmasın diye görev "Cevap ver: <sohbet> (<uygulama>)" olarak açılır.
- **Kartlar:** sütunsuz kart not. Bitti'de 7 günü geçen arşive (görünmez), arşivde 90 günü geçen silinir. En fazla 300 kart, 280 karakter.
- **Zamanlayıcı:** bitiş zamanı (`endsAt`) saklanır; panel yeniden yüklense de doğru kalır. Ses varsayılan kapalı (sessizlik testi).
- **Tema:** özel tema yalnızca 8 rengi değiştirir; font/şekil iskeletten gelir. Kontrast uyarır, engellemez. Dışa aktarma kimliksiz tek dosya.
- **Geçiş:** Faz 1'den kalan profillere yeni modüller bir kez eklenir (`settings.modulesVersion`): tam düzene sistem, ağ, zamanlayıcı, kartlar; şeride sistem.
- **Hızlı not kısayolu:** Ctrl+Alt+N; kısayolu alan süreç öne geçebildiği için çekirdek klavye modunu hemen açar.

## Doğrulananlar

- C# 170/170, arayüz 177/177, lint ve tip denetimi temiz.
- Yalıtılmış canlı çalıştırma: gerçek CPU/GPU (NVML: yük, sıcaklık, VRAM)/RAM, modem ve 1.1.1.1 ping'i, hız geldi; `notify` kartı düştü (çıkış 0), hatalı argüman çıkış 2; Ctrl+Alt+N kutuyu açtı ve pencere öne geçti; not kaydedildi.

## Doğrulanmayanlar (elle test)

- Mikrofon/kamera kullanılırken üst çubuk satırı (Discord sesli kanalı ile).
- Claude Code oturumu cevap/izin beklerken satırın görünüp oturum çalışınca düşmesi.
- Hızlı nota gerçek klavyeyle yazma (otomatik denemede Claude penceresi öne geçti; tuşlar oraya gitti).
- Oyun modunda izleyici CPU payı (performans bütçesi ölçümü).
