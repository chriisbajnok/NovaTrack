# NovaTrack

Windows-alkalmazás a SteelSeries Arctis Nova Pro Wireless dokkoló OLED-kijelzőjéhez. A szám címe, előadója és lejátszási ideje közvetlenül a Windows médiavezérlőjéből érkezik. A böngészős lejátszók akkor működnek, ha megosztják ezeket az adatokat a Windowszal.

![A lejátszó OLED-előnézete mintaadatokkal](docs/player.png)

## Letöltés és indítás

1. Töltsd le a [legújabb Windows-csomagot](https://github.com/chriisbajnok/NovaTrack/releases/latest) és csomagold ki egy írható mappába.
2. Szükséges a [SteelSeries GG](https://steelseries.com/gg) és a [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/10). A program 64 bites Windows 10 2004 vagy újabb rendszert céloz.
3. Indítsd el a GG-t, majd a NovaTrack.exe-t. Bal kattintással a tálcaikonon megnyílik a beállítópanel. A kiadás nincs digitálisan aláírva.

A NovaTrack független projekt. A dokkoló firmware-ét nem módosítja. A beállításokat az alkalmazás mappájában tárolja. Ha automatikus indítást szeretnél, a Windows indítópultjába a futtatható fájl parancsikonját tedd.

## Fordítás forrásból


A futtatáshoz Windows és .NET 10 Desktop Runtime (x64) szükséges. A fordításhoz .NET 10 SDK kell. Frissítés előtt lépj ki a tálcaikon menüjéből, majd a projekt gyökérmappájában futtasd a következő parancsot.

```powershell
dotnet publish .\src\NovaTrack.csproj -c Release -o . -p:DebugType=None
```

## OLED-nézetek

Jobb kattintás a tálcaikonon → Grafikus lejátszó, Klasszikus vagy Két sor, sáv nélkül. A választást a view.txt tárolja. Ha a GG nem jeleníti meg a grafikát, válaszd a Klasszikus nézetet.

## Zenevezérlés

Kattints a NovaTrack tálcaikonjára jobb egérgombbal. Az Előző szám, Szünet / Lejátszás, Következő szám és Leállítás parancsok az aktuális Windows-médialejátszóra hatnak. A szürke parancsokat a lejátszó nem kínálja fel. Szünetkor a grafikus nézet 12 másodpercig pulzáló szünetikont mutat, majd órára vált. Ha az „Óra üresjáratban” ki van kapcsolva, ekkor visszaadja a kijelzőt a dokkolónak.

## Borító

A Grafikus lejátszó a Windows médiavezérlőjéből kapott képet középen négyzetesre vágja, majd fekete-fehérben jeleníti meg. Ha nincs kép, a lejátszás ikonja marad. A tálcaikon menüjében a „Borító a grafikus nézetben” kapcsolóval rejtheted el.

A „Nagy borító” alapból aktív. A kép a kijelző teljes magasságát kitölti. Kikapcsoláskor több hely jut a címnek. Az alkalmazás mindkét mérethez közvetlenül a lejátszó által átadott képből készít élesített, fekete-fehér változatot.


## Élő grafikus nézet

Hagyd kikapcsolva a borítót a teljes grafikus nézethez. Az új cím jobbról csúszik be. A forrásikon a Windows által közölt alkalmazás alapján jelenik meg. Ha a böngésző nem azonosítja külön a YouTube Musicot, a „YouTube Music ikon böngészőhöz” minden böngészős lejátszásnál ezt az ikont mutatja.

Az egyszerű idősáv jelölője a szám lejátszási helyzetét követi. Rövid megszakításkor az előző szám marad a kijelzőn legfeljebb két másodpercig, a tálcáról indított számváltáskor legfeljebb négy másodpercig. Az új szám azonnal megjelenik, amint a Windows jelzi a lejátszását. A tálca Szünet gombjára ez a várakozás nem vonatkozik.


## Windows-panel és indítás

Bal kattintással a tálcaikonon megnyílik az élő előnézet és a beállítópanel. A már futó NovaTrack.exe újbóli elindítása is a panelt nyitja meg. Az ablak bezárása után az app a tálcán fut tovább. A jobb gombos menüben található a Kilépés.

A 7,6 másodperces indítóanimációban egy gyűrűs bolygó képpontjaiból áll össze a beállított felirat. A felirat legfeljebb 14 karakter lehet. A Lejátszás gomb újra megmutatja az animációt. A grafikus nézet képe percenként legfeljebb egy képponttal tér el az eredeti helyétől az egyenletesebb használat érdekében. Ez nem garantálja a beégés elkerülését.

## GPU a dokkolón

A Ctrl + Alt + G billentyűkombináció vagy a Hőfok a dokkolón gomb 15 másodpercre megmutatja az első NVIDIA GPU hőmérsékletét. Ugyanígy visszaválthatsz. A mérés az NVIDIA illesztőprogramját használja. Ha nincs adat, vonal jelenik meg. A grafikus nézetben üresjáratkor az óra 13, a GPU 7 másodpercig látható. A váltogatás kikapcsolható.

A gyári menü változatlan. A Hőfok tekeréssel kapcsoló kísérleti és alapból ki van kapcsolva. Ha engedélyezed, hangerő módban két gyors le–fel párt próbálj, mindig pontosan egy fokozattal. A mozdulat közben a gyári hangerő ténylegesen változik. A funkcióhoz a dokkolónak el kell küldenie az egyes hangerőértékeket USB-n. ChatMix módban nem működik.

## Discord

A SteelSeries GG → Engine → Apps → Discord modulban állítható be, hogy milyen értesítések kerüljenek az OLED-re. A NovaTrack csak átadja a kijelzőt a GG-nek. A modul futása önmagában nem igazolja a Discord engedélyezését vagy az OLED-események beállítását.

A Discord elsőbbsége híváskor beállítással a Windowsban aktív Discord mikrofon-munkamenet hatására az alkalmazás szünetelteti a saját kijelzését. A mikrofonteszt is kiválthatja, a néma vagy csak hallgatott hívást esetleg nem érzékeli. A funkció nem rögzít hangot. Az Átadás a Discordnak gombbal kézzel is átválthatsz. Ha a GG éppen nem küld értesítést, a dokkoló gyári képe jelenhet meg.
