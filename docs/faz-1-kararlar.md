# Faz 1 kararlari ve ertelenen bulgular

Faz 1 plan yurutmesi (2026-10-26 - 2026-11-25) sirasinda yurutucunun kullanici adina verdigi kararlar ve final butun-dal incelemesinden ertelenen kucuk bulgular. Kaynak: yurutme defteri (`.superpowers/`, silindi). Her kararda sondaki "yanlissa maliyeti" kararin yanlis cikmasi halinde ne olacagini soyler.

## Kararlar

- **Pre-flight:** SkeletonId T14'te `ui/src/lib/theme/types.ts` icinde tanimlanir, T15 oradan ice aktarir — planin "gecici tanimla sonra tasi" onerisinin tek adimli hali — yanlissa maliyeti: bir import yolu.
- **Pre-flight:** Kullanici 2026-10-26'da kare suresi testinden vazgecti; Gorev 0 yalnizca kayit + deneme temizligi olarak yapilir, oyun ici tik dogrulamasi Gorev 18 elle test listesinde kalir — yanlissa maliyeti: yan ekrandaki panelin oyunda takilma yaratmasi gec fark edilir.
- **Pre-flight:** Gorev 18'deki Debug `--measure-toggle-file` anahtari ve kare suresi olcumu ayni karar nedeniyle cikarildi; olcum yalnizca CPU/bellek — yanlissa maliyeti: kare suresi istenirse anahtar sonradan eklenir.
- **Pre-flight:** Worktree yerine ayni klasorde `faz-1` dali — onayli plan dali adlandiriyor, kullanici dosyalari Documents\godbless altinda goruyor — yanlissa maliyeti: yok (main korunuyor).
- **Pre-flight:** `.superpowers/` .gitignore'a eklenir (Gorev 0 commit'inde) — sdd calisma alani depoya girmemeli.
- **Task 0:** Plan basliklari "### Gorev N:" → "### Task N (Gorev N):" — yurutme betikleri "Task N" basligi ariyor; icerik ayni — yanlissa maliyeti: yok.
- **Task 2:** RawNotification (Core/Notifications) ve Rect/ScreenInfo (Core/Shell/ScreenInfo.cs) Gorev 6/5 yerine burada tanimlandi — kopru olaylari bu tipleri tasiyor; Gorev 5 ve 6 bunlari yeniden kullanir, yeniden tanimlamaz — yanlissa maliyeti: yok.
- **Task 2:** Komut cozumlemede RespectRequiredConstructorParameters + RespectNullableAnnotations acik; eksik zorunlu alan InvalidData — planin "semaya uymayan veri reddedilir" kuralinin dogrudan karsiligi; ek test Route_missing_required_field_is_invalid — yanlissa maliyeti: yok.
- **Task 2:** JSON kodlayici JavaScriptEncoder.Create(UnicodeRanges.All) — Turkce karakterler kacislanmadan gider, < > & ' yine kacislanir — yanlissa maliyeti: yok.
- **Task 3:** Koprunun iki yonu de JSON metni tasir; cekirdek olaylari PostWebMessageAsJson degil PostWebMessageAsString ile gonderir (Gorev 4'teki IEventSink buna uyar) — Transport arayuzu string tabanli ve bozuk mesaj denetimi tek yerde — yanlissa maliyeti: tek satir.
- **Task 3:** ui/node_modules ve ui/dist kok .gitignore yerine sablonun ui/.gitignore'u ile disarida — ayni etki — yanlissa maliyeti: yok.
- **Task 3:** WebView2 tasiyicisi ve tekil `bridge` client.ts yerine webview.ts ve index.ts'de — client.ts window'a dokunmadan test edilebilsin — yanlissa maliyeti: yok.
- **Task 4:** Adim 5 elle dogrulama, WebView2 uzaktan hata ayiklama portu (WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS) + CDP ile otomatik yapildi: yerlesim (-400,357 400x1032), NOACTIVATE/TOOLWINDOW, on plan degismedi (opera), store.save/load gidis-donus, bilinmeyen komut reddi + icersiz kayit, dis gezinti engeli, tek ornek — gecti. Release'te gelistirici araclarinin kapali olmasi calistirarak dogrulanmadi (kod yolu) ve gercek fare tiklamasi yapilmadi (spike + Gorev 18 elle listesi) — yanlissa maliyeti: Release'te F12 acilabilir; Gorev 18'de yakalanir.
- **Task 5:** Serit yatayda monitor Bounds kenarina, dikeyde WorkArea'ya gore hesaplanir — kendi AppBar'imiz calisma alanini daralttiginda serit kaymasin ve yan ekrandaki gorev cubugu ortulmesin; plan testleri ayni degerleri veriyor, ek test Strip_does_not_cover_a_bottom_taskbar — yanlissa maliyeti: yok.
- **Task 5:** Surukleme sistem tasima dongusu (WM_NCLBUTTONDOWN/HTCAPTION) yerine imleci 15 ms'de bir izleyen zamanlayiciyla — WebView2 icerigi baska surecte, fare yakalama capraz surecte guvenilmez; WM_EXITSIZEMOVE yerine sol tusun birakilmasi — yanlissa maliyeti: surukleme hissi; Gorev 17 elle dogrulamasinda gorulur.
- **Task 5:** Ekranlar WinForms Screen yerine EnumDisplayMonitors + GetMonitorInfo ile (onbelleksiz), Scale GetDpiForMonitor — AppBar sonrasi calisma alani bayat okunmasin — yanlissa maliyeti: yok.
- **Task 5:** Plan disi ekleme: uygulama kapanirken (Dispose) ve cekirdek cokmesinde (OnFatal) AppBar birakilir; sert sonlandirmada Windows alani kendisi geri veriyor (olculdu) — yanlissa maliyeti: yok.
- **Task 5:** Surukleme kabul edilince C# bekleme yapmadan son yerlesimi yeni ekran/kenarla uygular ve shell.dropped gonderir; arayuzun sonraki shell.apply'i ayni sonucu verir — yanlissa maliyeti: yok.
- **Task 5:** Elle dogrulama CDP ile: serit sag/sol (alan ayirma 1520/1440), tam (alan geri), bagli olmayan ekran (gizlendi + shell.status), ekran numaralari (2 kaplama, 3 sn), sert kapatmada alanin geri gelmesi — gecti. Gercek fareyle surukleme, Gezgin'i yeniden baslatma, kablo cikarma, uyku/uyanma ve klavye modu calistirilarak dogrulanmadi (Gorev 17/18 elle listesi) — yanlissa maliyeti: bu yollarda hata Gorev 18'de yakalanir.
- **Task 6:** Plan disi duzeltme: arayuz ilk yoklamadan once hazir olursa anlik goruntu ilk yoklamada gonderilir (_primed/_uiReady) — yoksa merkezdeki mevcut bildirimler arayuze hic ulasmazdi — yanlissa maliyeti: yok.
- **Task 6:** Erisim "unspecified" ise RequestAccessAsync bir kez cagrilir; "allowed" degilse 30 sn'de bir yeniden denenir — plandaki davranis — yanlissa maliyeti: yok.
- **Task 6:** Elle dogrulama gercek mesaj yerine PowerShell kimligiyle gosterilen test bildirimiyle (ToastNotificationManager) CDP uzerinden yapildi: access allowed, snapshot 7, ekleme tick'i (id 222523), silme tick'i, kayitta icerik yok — gecti — yanlissa maliyeti: WhatsApp/Discord bicimleri zaten spike'ta olculdu.
- **Task 7:** Performans modu normale donerken surecleri "Normal"e degil, oyun moduna gecerken yakalanan ONCEKI oncelik ve EcoQoS durumuna geri yukler; zaten Idle/BelowNormal olan sureclerin onceligi yukseltilmez — Chromium bazi yardimci surecleri kendisi Idle+EcoQoS tutuyor, onlari bozuyorduk (olculdu) — yanlissa maliyeti: yok.
- **Task 7:** Oyun yoklamasi UI is parcaciginda WinForms Timer (1 sn) — WebView2 bellek hedefi UI is parcacigi istiyor, maliyet ihmal edilir — yanlissa maliyeti: yok.
- **Task 7:** Elle dogrulama CS2 yerine perf.setMode ile: oyun modunda godbless + WebView2 surecleri BelowNormal + EcoQoS, normale donuste ozgun degerler (AboveNormal 4/0, Idle 5/5 korundu), baska uygulamalarin WebView2 surecleri degismedi; ui.ready'de game.state/perf.mode/auto.paused geldi. Gercek tam ekran oyunla algilama bu derlemede calistirilmadi (sinyal okuma kodu spike'ta CS2 ile olculdu; Gorev 18 elle listesi) — yanlissa maliyeti: algilama hatasi Gorev 18'de gorulur.
- **Task 8:** Saf medya yardimcilari Core'da test edildi (FriendlyApp, MediaTimeline.PositionMs, ArtRetryPolicy) — plandaki tek test (durum eslemesi) PhoneBox eklemelerini kapsamiyordu — yanlissa maliyeti: yok.
- **Task 8:** THIRD-PARTY-NOTICES.md PhoneBox'i teknik uyarlama olarak anar; kod birebir kopyalanmadigi icin MIT telif satiri eklenmedi, kopyalanirsa eklenecek — yanlissa maliyeti: atif eksikligi; tek paragraf.
- **Task 8:** Yonetici sagligi 30 sn'lik zamanlayiciyla (bozuksa yeniden RequestAsync) — "bir sonraki olayda" olay gelmezse hic gelmeyebilir — yanlissa maliyeti: yok.
- **Task 8:** Elle dogrulama okuma ile: Spotify (paused, current, konum/sure) ve Opera oturumu, iki kapak ~25 KB PNG — gecti. Oynat/duraklat/sonraki komutlari kullanicinin muzigini degistirmemek icin calistirilmadi (Gorev 18 elle listesi) — yanlissa maliyeti: komut hatasi Gorev 18'de gorulur.
- **Task 9:** Kisayollar uygulama acilir acilmaz varsayilanlarla (Ctrl+Alt+H/P/G) kaydedilir; arayuzun hotkeys.set'i yeniden kaydeder — arayuz yuklenmeden de calissin — yanlissa maliyeti: yok.
- **Task 9:** Ikon PNG iceren cok boyutlu .ico (16/32/48/256), tools/make-icon.ps1 ile uretilir; tepsi ikonu gomulu kaynaktan — yanlissa maliyeti: gorsel.
- **Task 9:** Tepsi ipucu PlacementController.VisibilityChanged ve ShellForm.UiStopped ile guncellenir (plan "shell.status gorunmezse" diyordu; ayni bilgi C# icinden) — yanlissa maliyeti: yok.
- **Task 9:** Elle dogrulama: hotkeys.status uc kisayol true, Ctrl+Alt+H taklidiyle hotkey.pressed hidden, app.focus Spotify one geldi (odak kilidi sorun degil), tanimsiz AUMID reddedildi + kayit, autostart.set true/false ile Run degeri eklendi/silindi — gecti. Tepsi ikonunun gorunusu, menu ogeleri ve system.openNotificationSettings calistirilarak dogrulanmadi (Gorev 18) — yanlissa maliyeti: gorsel/menu hatasi Gorev 18'de gorulur.
- **Task 10:** Gorunmez satirli baslikta sohbet adi uygulama adi olur, metin kalan satirlardan gelir (invisible-only testinde text 'x') — planin "sohbet = uygulama adi" kurali metni bos birakmayi gerektirmiyor — yanlissa maliyeti: yok.
- **Task 10:** tsconfig.app.json'a resolveJsonModule eklendi — testler ornek JSON'u ice aktariyor, svelte-check icin gerekli — yanlissa maliyeti: yok.
- **Task 11:** Card'a isGroup alani eklendi — spec 6.3 grupta onizlemeyi "Gonderen: mesaj" bicimde istiyor, karar cozumleyiciden gelmeli — yanlissa maliyeti: yok.
- **Task 11:** applyTick once eklemeleri sonra silmeleri isler — boylece yer degistirme ayri bir "ayni turda eklenen anahtarlar" listesi gerektirmeden dogal olarak kart ayakta kalir; olay dizisi testleri bunu dogruluyor — yanlissa maliyeti: yok.
- **Task 11:** sweep ile duşen kartlarin id'leri dismissedIds'e eklenir — merkezde hala duran eski bildirim bir sonraki anlik goruntude karti diriltmesin — yanlissa maliyeti: yok.
- **Task 13:** snoozeFor(card, until) eklendi; erteleme kaydi yalnizca key/app/conversation/until alanlarini kopyalar — "erteleme mesaj metni tasimaz" kuralini tip yerine yapiyla garanti eder; EMPTY_REMINDERS sabiti eklendi — yanlissa maliyeti: yok.
- **Task 13:** cancel hem pending hem due'dan siler; addSnooze ayni anahtarin due kaydini da temizler — yeni mesaj gelen ya da yeniden ertelenen sohbette eski hatirlatma kalmasin — yanlissa maliyeti: yok.
- **Task 14:** withDefaults(loaded) eklendi: diskten gelen eksik/eski ayarlar varsayilanlarla tamamlanir, bilinmeyen alanlar atilir — ilerideki surum eklemeleri ve bozuk-ama-gecerli JSON panoyu kirmasin — yanlissa maliyeti: yok.
- **Task 14:** selectProfile previousId'yi sifirlar; boylece oyun sirasindaki elle secim oyun bitince geri alinmaz (plan testi) — yanlissa maliyeti: yok.
- **Task 14:** activeProfile(s) yardimcisi eklendi — Gorev 16/17 aktif profili tek yerden okusun — yanlissa maliyeti: yok.
- **Task 15:** Saat boyutlari spec'te yazmiyordu; tasarim prototipinden alindi (Sakin 34px, Kokpit 30px, Sicak 46px) — yanlissa maliyeti: tek deger.
- **Task 15:** app.css varsayilan Sakin degiskenlerini :root'ta tasir; applySkeleton calisma aninda kok ogeye yazar — tema yuklenmeden once de dogru renkler — yanlissa maliyeti: yok.
- **Task 16:** Tam izgara sutunlari s 4 / m 6 / l 8 (plan s 3 / m 4 / l 6) ve Calisma varsayilani bildirimler l, medya s, saat s — 1920 genislikte gorsel kontrolde sagda 2 sutun bos kaliyordu; yeni degerler 12 sutunu dolduruyor — yanlissa maliyeti: kullanici duzenleme modunda boyut degistirebilir.
- **Task 16:** Seritte "Eski" kartlar listelenmez, "+k daha" sayisina katilir; tamda "Eski" basligiyla listelenir — spec 6.4 seridi ozellikle tanimlamiyor, dar seritte en dusuk oncelikli bilgi — yanlissa maliyeti: kucuk bir gorunum degisikligi.
- **Task 16:** Anahtar kelimeler Settings.keywords'te tutulur; Rules.keywords kullanilmaz (bos kalir) — ilk acilis sorusu ayarlara yaziyor (spec 6.5) — yanlissa maliyeti: yok.
- **Task 16:** Bildirim olaylari ayarlar yuklenene kadar kuyruga alinir (anahtar kelime eslestirici gercek listeyle calissin) — yanlissa maliyeti: acilista milisaniyelik gecikme.
- **Task 16:** Uygulama isareti icin ikon yerine uygulama adinin ilk harfi (soluk kare) — uygulama ikonlarini okumak Faz 1 kapsaminda degil — yanlissa maliyeti: gorsel.
- **Task 16:** Elle dogrulama: gercek uygulamada CDP ile acilis (Calisma tam, 3 modul, 5 kart — iceriklere bakilmadi), test bildirimi karti olustu ve silinince dustu, arayuzden profil degisimi Oyun = 400 px serit + topmost, Calisma = tam; gorsel kontrol sahte verilerle Vite + tarayici panelinde (1920 tam, 400 serit). Gercek WhatsApp/Discord mesaji ve CS2 ile otomatik profil gecisi bu adimda calistirilmadi (state testleri + Gorev 18) — yanlissa maliyeti: Gorev 18'de gorulur.
- **Task 17:** Ayarlar taslaklari (oyun istisnalari metni, kisayol taslaklari) acilistaki degerle baslar ve kullanici yazarken disaridan ezilmez; gecersiz satirlar ayiklanip "Gecersiz: ..." diye gosterilir, gecerliler gonderilir (en fazla 100) — C# tarafi zaten reddeder, arayuz once ayiklar — yanlissa maliyeti: yok.
- **Task 17:** Kisayol degisikligi uc kisayol da gecerliyse gonderilir (hotkeys.set ucunu birlikte tasir); gecersiz olan alanin altinda "Gecersiz kisayol" yazar — yanlissa maliyeti: yok.
- **Task 17:** Duzenleme modu perfMode normal iken acilir; oyun moduna gecince editing bayragi kalsa da gorunum kapanir (derived) ve normal moda donunce kaldigi yerden devam eder — yanlissa maliyeti: yok.
- **Task 17:** Ayarlar icerigi en fazla 640 px genislikte ortalanir; "Ayarlar" ve "Duzenle" ust cubukta kucuk SVG simgeler (aria-label ile) — 1920 tam ekranda form cok yayiliyordu — yanlissa maliyeti: gorsel.
- **Task 17:** Elle dogrulama sahte verilerle Vite + tarayici panelinde (1280 tam, 400 serit): ilk acilis penceresi, Bitir, duzenleme modu (S/M/L dongusu, Paneli tasi tutamagi), ayarlar ekrani. Gercek uygulamada Bitir'e basilmadi (HKCU Run yazardi); gercek fareyle surukle-birak, klavye modu ve ilk acilis Gorev 18 elle test listesinde — yanlissa maliyeti: Gorev 18'de gorulur.
- **Task 18:** WebView2 --disable-gpu ile calisir — olcum: oyun modu bellegi GPU acikken 238-269 MB (butce 200), kapaliyken 131-147 MB; CPU %0,25 -> %0,36 (butce %0,5); panel oyunla ekran kartini paylasmaz; spec konuda sessiz — yanlissa maliyeti: tek satir geri alinir, panel bellegi ~100 MB artar.
- **Task 18:** Olcumde bulunan uc hata Gorev 18 icinde TDD ile duzeltildi (da1290e): renderer onceligi/EcoQoS yeniden dayatma (ProcessLoweringTests), serit TOPMOST icin gizli sahip kaldirildi + saniyelik yedek kontrol (ZOrderPolicyTests), Alt+F4/Gorev Yoneticisi kapatmasi uygulamadan cikar (sistem duzeyinde WM_CLOSE / SC_CLOSE ile RED->GREEN) — yanlissa maliyeti: yok.
- **Task 18:** Normal mod son derlemeyle 10 dk olculemedi (kullanici Football Manager oynuyordu, oyun algilama oyun modunu tutuyordu); ayni cizim yapilandirmasiyla 5 dk olcum (CPU %0,29, 146 MB) kabul edildi — yanlissa maliyeti: butcenin cok altinda, dusuk.
- **Task 18:** Odak testi "on plan degismedi" yerine "godbless hic one gecmedi" olcutuyle yapildi (100 ms yoklama) — kullanici bilgisayardayken on plan kendiliginden degisiyordu; Run kaydi yolu oturum kapatmayi gerektirdigi icin elle teste kaldi — yanlissa maliyeti: elle testte gorulur.
- **Task 18:** Testler Claude MSIX paketinin sanallastirmasinda calisti; kullanicinin gercek godbless verisine dokunulmadi. Otomatik baslatma (HKCU Run) ve ilk acilis gercek ortamda elle test listesinde — yanlissa maliyeti: elle testte gorulur.
- **Task 18:** olcum.ps1'e iki tani eklendi (olcum sirasinda mod degisirse uyari, %1 ustu orneklerde en cok CPU kullanan surec) — ilk oyun olcumu fark edilmeden gecersiz cikmisti — yanlissa maliyeti: yok.
- **Final:** WebView2/WER cokme dokumlerinde mesaj metni diske dusebilir — uygulamanin kendi yazmalari disinda, isletim sistemi mekanizmasi; kullanici karar verir (gerekirse WebView2 cokme raporlamasi kapatilabilir) — yanlissa maliyeti: nadir cokmede yerel dokumde icerik.
- **Final:** Kare suresi / 1% low etkisi olculmedi — kullanici karari (2026-10-26), GPU'suz cizimle risk azaldi — yanlissa maliyeti: oyunda takilma fark edilirse olculur.
- **Final:** Baska yerden okunan sohbetin hatirlatmasi yine de calar (kart dusmus olsa bile) — "cevap vermeyi hatirlat" beklentisiyle tutarli, belirsiz; kullaniciya soruldu sayilmaz — yanlissa maliyeti: gereksiz bir hatirlatma.
- **Final:** D3D tam ekran yolunda istisna listesi uygulanmiyor — spec 5.6 bu yolu kosulsuz tanimliyor; I1 duzeltmesiyle duraklatma artik gercek care — yanlissa maliyeti: tam ekran video oyun sayilir, tepsiden duraklatilir.
- **Final:** Anahtar kelime eslestirmesi yalnizca Turkce I/ı kurali — plan zorunlu kiliyor; "ISTANBUL" "istanbul" ile eslesmez — yanlissa maliyeti: Ingilizce buyuk harfli mesajlarda kacan eslesme.
- **Final:** Klavye modu birakilinca odak onceki uygulamaya geri verilmiyor — spec 5.2 belirsiz, pencere yalnizca etkinlesemez hale doner — yanlissa maliyeti: kullanici bir kez tiklar.
- **Final:** Ustu kapali tam paneldeki Chromium zamanlayici kisitlamasi dogrulanmadi — saat/sure gostergesi gecikebilir; elle test listesine eklenebilir — yanlissa maliyeti: kapali panelde dakikalik gecikme.
- **Final:** WhatsApp yer degistirmesi iki yoklamaya bolunurse kart duser ve sayac 1'den doner — spec olcumle ayni tur kuralini tanimliyor — yanlissa maliyeti: nadir sayac sifirlanmasi.
- **Final:** 15 elle testten 11'i bekliyor — kullanici bilgisayarda/oyunda, fiziksel islem (kablo, uyku, DPI) gerekiyor; docs/olcumler.md listesinde — yanlissa maliyeti: birlestirme oncesi kullanici calistirmali.

## Final inceleme

- Final review: opus inceleyici, f837d85..3bf1efa — Critical 0, Important 4, Minor 16 + notlar; "With fixes".
- Final: fixed I1 "Otomatik gecisi duraklat" oyun algilamayi durdurmuyordu — review-fixes.test.ts "game.state does not switch profile while auto-switch is paused" (+ duraklatinca geri alma, devamda yeniden uygulama) RED→GREEN, suite UI 114/114
- Final: fixed I2 ekrani kaybolan panele uygulama icinden donus yoktu (tepsi "Ayarlar" ile ana ekranda gecici kurtarma, ayarlar kapaninca ya da var olan ekran secilince biter) — review-fixes.test.ts "tray settings while the panel is hidden for a missing screen opens it on the primary screen" (+2) RED→GREEN, suite UI 114/114
- Final: fixed I3 her ProcessFailed cokme sayiliyordu (GPU/yardimci yalnizca kayit, yanitsizlik 30 sn surerse yeniden yukleme) — ProcessFailurePolicyTests (6) RED→GREEN, suite C# 118/118; gercek uygulamada GPU sureci 3 kez sonlandirildi → LogOnly, renderer → Reload
- Final: fixed I4 arayuz yeniden yuklenince gizli mod kapaniyordu (sessionStorage, ayni acilis icinde korunur) — review-fixes.test.ts "hidden mode survives a reload within the same launch" RED→GREEN, suite UI 114/114

## Ertelenen kucuk bulgular (Faz 2 oncesi bakilacak)

- I4b kapatilan kartlar yeniden baslatmada (bildirim merkezinde duruyorsa) 24 sa'e kadar geri doner — spec 12'deki "kartlar merkezden yeniden kurulur" siniriyla tutarli
- ~~M1~~ **(duzeltildi 2026-12-05: yalnizca bizim yaptigimiz geri alinir; PID baslangic saatiyle dogrulanir, olu PIDler atilir; yalitilmis calistirmada oyun->normal oncelikler ozgune dondu)** M1 normal moda donuste eski PID ozgun ayarlari geri yazilir (Chromium'un sonradan Idle'a aldigi surec yukselebilir; olu PID'ler tutulur, PID yeniden kullanimi riski)
- ~~M2~~ **(duzeltildi 2026-11-25/28)** M2 serit ABN_FULLSCREENAPP kuralini uygulamiyor; ayni ekranda tam ekran uygulamanin ustunde kalir
- ~~M3~~ **(duzeltildi 2026-11-25/28)** M3 kayitli JSON yuzeysel dogrulaniyor (NaN until → 0 ms dongusu, gecersiz genislik/screenId, sig withDefaults); profiles/rules/snoozes'a version alani yok
- ~~M4~~ **(duzeltildi 2026-11-25/28)** M4 store.load yalnizca IOException yakaliyor; InitializeAsync disindaki hatalar kayda dusmuyor (panel bos/gorunmez kalabilir)
- ~~M5~~ **(duzeltildi 2026-11-25/28)** M5 24 sa'ten eski kartlar acilista 60 sn'ye kadar gorunur (snapshot sonrasi sweep yok)
- ~~M6~~ **(duzeltildi 2026-12-05: cikista app.exiting/app.exitReady el sikismasi, 1,5 sn sinir; cokmede kayip hala mumkun)** M6 500 ms kayit gecikmesi cikis/cokmede son degisikligi kaybettirebilir
- ~~M7~~ **(duzeltildi 2026-12-05: clampToViewport, form acilinca yeniden kistirilir)** M7 kart menusu ekran sinirina kistirilmiyor
- ~~M8~~ **(duzeltildi 2026-11-25/28)** M8 odakli alan blur olmadan kaldirilirsa klavye modu acik kalabilir
- ~~M9~~ **(duzeltildi 2026-12-05: modulde uyari + "Coz"; unspecified "henuz verilmedi"; cekirdek bildirmeden uyari yok)** M9 bildirim modulu yalnizca denied'da uyariyor, "Coz" dugmesi yok; unspecified'da yaniltici bos mesaj
- ~~M10~~ **(duzeltildi 2026-11-25/28)** M10 tek okunamayan bildirim tum yoklamayi bozar; hata saniyede bir, geri cekilmesiz kayda yazilir
- M11 medya adaptorunde kucuk yarislar (EnsureManagerAsync serilestirilmemis, eski oturumlar, kapak cozumleme UI is parcaciginda)
- ~~M12~~ **(duzeltildi 2026-12-05: tek satir metin sayilir, sohbet adi uygulama adi)** M12 tek satirli bildirimde o satir sohbet adi olur; erteleme/oncelikte rules/snoozes'a yazilabilir (plan sorunu)
- ~~M13~~ **(duzeltildi 2026-12-05: uzerine gelince bekleme suresinin yerinde ×)** M13 kartlarda gorunur × yok (sag tik "Kapat"; spec 6.6)
- ~~M14~~ **(duzeltildi 2026-11-25/28)** M14 RollingLog yalnizca IOException yakaliyor; OnFatal icinde yetki hatasi yeniden baslatmayi bozar
- ~~M15~~ **(duzeltildi 2026-12-05: SM_SWAPBUTTON ile birincil tus; elle denenmedi, sistem ayari degistirilmedi)** M15 surukleme fiziksel sol tusu okuyor (tuslari degistirilmis farede hemen birakir)
- ~~M16~~ **(duzeltildi 2026-12-05: en fazla 20 profil; ekle dugmesi yerine not, bozuk kayit 20ye kirpilir)** M16 20'den fazla profilde tepsi sessizce guncellenmez (UI sinirlamiyor)
- notlar — Web varsayilanlari sayi-dizgi ve buyuk/kucuk harf duyarsiz eslestirme kabul ediyor; dizilerde null eleman NRE olarak kayda dusuyor; OnFatal hayalet tepsi simgesi; VisibilityChanged "Arayuz durdu" ipucunu eziyor; README "sabitle" / menu "Onemli yap"; yalnizca sifir genislikli bosluktan baslik gorunmez sayilmiyor

## Faz 1 sonrasi kullanici testi (2026-11-25)

- **Kullanici karari:** Tam mod "arka katman" yerine: tama gecildigi anda bir kez one gelir, en ustte sabit kalmaz.
- **Karar:** Serit, kendi ekranini tamamen kaplayan gorunur bir pencere varken arkaya gecer (inceleme M2) — yanlissa maliyeti: bir kaplama yanlis pozitif verirse serit arkada kalir; gunlukte gecis satiri gorulur.
- **Karar:** Klavye istegi pointerdown'da gider; etkinlesme artigi odak kaymasi 80 ms sonra alana geri verilir — yanlissa maliyeti: bos alana tiklayinca odak alana geri donebilir.
- **Karar:** Paneli one almak icin sifir hareketli sahte fare girdisi (SendInput) — yanlissa maliyeti: Windows bu yolu kapatirsa ikinci tiklama gerekir.
