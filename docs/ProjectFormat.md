# .myge Proje Formatı

UTF-8 JSON, camelCase alan adları, enum değerleri metin. Uzantı: `.myge`.

```json
{
  "formatVersion": 20,
  "project": {
    "name": "Machine01",
    "company": "MYG TECH",
    "revision": "A",
    "machineName": "Machine01",
    "projectNumber": "P-001",
    "customer": "",
    "preparedBy": "",
    "checkedBy": "",
    "date": "25.11.2026",
    "logoPath": ""
  },
  "projectSettings": {
    "referenceFormat": "-{prefix}{n}", "wireNumberFormat": "{n}",
    "text": {
      "fontFamily": "Arial", "referenceHeight": 3, "descriptionHeight": 2.5, "crossReferenceHeight": 2.5,
      "pinHeight": 2, "wireNumberHeight": 2.2, "potentialNameHeight": 3, "linkHeight": 2.5
    },
    "display": { "wireNumberTick": true, "eplanJunctions": true, "eplanPageLinks": true, "graphicContactMirror": true },
    "wireLabel": {
      "parts": [
        { "token": "WireNumber", "text": "", "empty": "hideWithSeparator" },
        { "token": null, "text": " | ", "empty": "hideWithSeparator" },
        { "token": "Potential", "text": "", "empty": "question" }
      ],
      "preset": "Numara ve potansiyel", "showOnSchematic": false, "userTemplates": []
    }
  },
  "pages": [
    {
      "id": "page-001",
      "name": "Güç Devresi",
      "type": "schematic",
      "format": "a3",
      "orientation": "landscape",
      "width": 420,
      "height": 297,
      "titleBlock": { "pageTitle": "Ana güç" },
      "objects": [
        {
          "kind": "device",
          "id": "3f1c…",
          "symbolId": "iec.contactor.3p",
          "x": 100, "y": 60, "rotation": 0, "scale": 1,
          "reference": "-K1",
          "description": "",
          "pinDesignations": { "13": "23" },
          "labelPlacement": "auto", "labelOffsetX": 0, "labelOffsetY": 0, "labelManual": false,
          "pinLabelsVisible": true, "pinLabelsFlipped": false, "terminalNumber": "",
          "connectionPoints": [ { "id": "1", "x": -10, "y": -10, "direction": "up" } ]
        },
        { "kind": "junction", "id": "…", "x": 50, "y": 40, "shape": "tee", "rotation": 270, "size": 1.2, "visible": true },
        { "kind": "line", "id": "…", "x1": 0, "y1": 0, "x2": 10, "y2": 0, "thickness": 0.35 },
        { "kind": "rectangle", "id": "…", "x": 10, "y": 10, "width": 30, "height": 20, "thickness": 0.35 },
        { "kind": "text", "id": "…", "x": 5, "y": 5, "text": "Metin", "height": 3.5, "rotation": 0 },
        { "kind": "potential", "id": "…", "x": 60, "y": 40, "rotation": 0, "name": "L1", "potentialKind": "l1", "voltage": "400VAC", "description": "" },
        { "kind": "pageLink", "id": "…", "x": 380, "y": 40, "rotation": 0, "name": "L1-A", "description": "" },
        { "kind": "symbol", "id": "…", "symbolId": "iec.lamp", "x": 0, "y": 0, "rotation": 0, "scale": 1 },
        {
          "kind": "image", "id": "…", "x": 30, "y": 20, "width": 60, "height": 25,
          "sourceResourceId": "res-3fa1c0d2e4b59a71",
          "renderResourceId": "res-81b0e6c3d2a4f5e9",
          "transparencyEnabled": true, "transparentColor": 4294967295, "tolerance": 12
        }
      ],
      "terminalBridges": [ { "a": "<klemens id>", "b": "<klemens id>" } ],
      "wireData": [
        {
          "a": { "ownerId": "3f1c…", "pinId": "2" }, "b": { "ownerId": "8a0d…", "pinId": "U1" },
          "number": "101", "color": "BK", "crossSection": "2,5 mm²", "cableType": "H07V-K",
          "description": "", "numberLocked": false,
          "numberAt": 0.5, "numberFlipped": false, "numberPlacementManual": false
        }
      ]
    }
  ],
  "devices": [
    {
      "reference": "-K1", "description": "Pompa kontaktörü", "category": "Kontaktör ve Röle/Kontaktörler",
      "manufacturer": "Schneider", "model": "LC1D09BD", "orderNumber": "LC1D09BD", "location": "+PANO1",
      "datasheet": "", "libraryVersion": "MYG IEC 60617 1.0.0",
      "properties": { "Bobin gerilimi": "24VDC" }, "notes": "",
      "templateId": "dev.contactor.9a.24vdc",
      "contacts": [ { "kind": "power", "pins": ["1", "2"] }, { "kind": "no", "pins": ["13", "14"] } ]
    }
  ],
  "resources": [
    { "id": "res-3fa1c0d2e4b59a71", "fileName": "logo.jpg", "data": "/9j/4AAQSkZJRgABAQ…" },
    { "id": "res-81b0e6c3d2a4f5e9", "fileName": "logo-saydam.png", "data": "iVBORw0KGgoAAAANSU…" }
  ]
}
```

## Kurallar

- `formatVersion` **zorunludur**. Yoksa, 1'den küçükse veya programın desteklediğinden büyükse dosya açılmaz ve
  kullanıcıya anlaşılır mesaj gösterilir.
- Tüm ölçüler mm, açılar derece (saat yönü; 0/90/180/270).
- `objects[].kind` nesne türünü belirler: `line`, `rectangle`, `text`, `symbol`, `device`, `junction`.
- Cihazın `connectionPoints` değerleri **sembolün lokal koordinatlarındadır**; global konum ve yön her seferinde
  `x`, `y`, `rotation`, `scale` ile hesaplanır.
- **Kablolar dosyada saklanmaz.** Açılışta cihaz ve junction konumlarından yeniden üretilir.
- `objects[].kind = "image"`: resim. **Resim verisi dosyaya gömülür** (`resources[].data`, base64); kaynak dosya
  silinse veya taşınsa da proje bozulmaz. Kaynak kimliği içerikten (SHA-256) türetilir, aynı resim bir kez saklanır.
- Saydamlık tahribatsızdır: `sourceResourceId` orijinal, `renderResourceId` saydamlığı uygulanmış PNG'dir
  (saydamlık kapalıysa ikisi aynıdır). `transparentColor` ARGB tamsayı, `tolerance` 0–100.
- Kayıtta yalnızca nesnelerin kullandığı kaynaklar yazılır; silinmiş resimlerin verisi dosyada kalmaz.
- `titleBlock` sayfaya özel antet değerleridir; boş alanlar proje değerini kullanır.
- Hesaplanan (salt okunur) özellikler yazılmaz; okurken alan adları büyük/küçük harf duyarsızdır.
- **Tanınmayan alan içeren dosya açılmaz.** Eski bir program sürümü yeni alanları sessizce atıp dosyayı
  geri kaydederse veri kaybolurdu; bunun yerine hangi alanın tanınmadığını söyleyen bir hata verilir.
- Programın desteklediğinden **yeni** bir `formatVersion` taşıyan dosya da açılmaz ("programı güncelleyin").
- **Güvenli kayıt:** JSON üretilir → geri okunabildiği doğrulanır → geçici dosyaya yazılıp diske boşaltılır →
  asıl dosya tek adımda değiştirilir; önceki sürüm `<dosya>.myge.bak` olarak saklanır. Kayıt herhangi bir adımda
  başarısız olursa mevcut dosya hiç değişmez.
- **Açılışta onarım:** Tekrar eden nesne/sayfa kimlikleri, geçersiz sayfa ölçüleri, boş nesne kayıtları, bozuk
  base64 resim verisi ve eksik resim kaynakları onarılır; kullanıcıya liste halinde bildirilir ve proje "değişti"
  olarak işaretlenir. Bozuk/eksik resimler çarpılı yer tutucu olarak çizilir.
- **Tanınmayan nesne türü** (`kind`) varsa dosya açılmaz; hata mesajı sayfa adını ve nesne sırasını verir.

## Sürüm geçmişi

| Sürüm | Değişiklik |
|---|---|
| 1 | İlk format. Junction'lar her zaman 4 yönlü. |
| 2 | Junction'a `shape` (`angle`/`tee`/`cross`) ve `rotation` eklendi. v1 dosyalardaki junction'lar açılırken `cross` olarak yükseltilir (eski davranış korunur). |
| 3 | `resources` (gömülü dosyalar) ve `image` nesnesi eklendi. v2 dosyalar değişiklik gerektirmeden açılır. |
| 4 | `devices` (proje cihazları, etiket başına bir kayıt), `projectSettings` (etiket/kablo numarası şablonu), sayfada `wireData` (kablo numarası, renk, kesit, tip), cihaz yerleşiminde `description` ve `pinDesignations`. v3 dosyalar açılırken her etiket için cihaz kaydı oluşturulur; çizim ve bağlantılar değişmez. |
| 5 | Nesne türleri `potential` (L1, +24V... potansiyel tanımı: `name`, `potentialKind`, `voltage`, `description`, `rotation`) ve `pageLink` (sayfalar arası bağlantı: `name`, `description`, `rotation`). v4 dosyalar değişiklik gerektirmeden açılır. |
| 6 | Proje cihazında `templateId` (cihaz kütüphanesi kaydı) ve `contacts` (kontak kapasitesi: `kind` no/nc/changeover/power, `pins`). v5 dosyalar değişiklik gerektirmeden açılır. |
| 7 | `devicePin` nesnesi (cihaz tasarım pini: `name`, `function`, `description`, `rotation`), dikdörtgende `dashed`, kök düzeyde `symbols` (projede kullanılan kullanıcı sembollerinin tam tanımı; başka bilgisayarda açılınca kataloğa eklenir). v6 dosyalar değişiklik gerektirmeden açılır. |
| 8 | Gömülü sembolde `referencePosition` (etiket, işlev metni ve çapraz referansın yeri: `right` varsayılan, `left`, `top`). v7 dosyalar değişiklik gerektirmeden açılır. |
| 9 | Tasarlanabilir kapak: bilgi alanı nesnesi (`field`: `field` anahtarı, `label`, `showLabel`, `height`, `align`, `bold`, `visible`), metinde `align` ve `bold`. Kapak artık otomatik çizilmez; v8 ve öncesindeki boş kapak sayfalarına açılışta Standart şablon yerleştirilir. Kapak şablonu dosyası `.mygk`: aynı nesne biçimiyle `formatVersion`, `name`, `format`, `orientation`, `objects`, `resources`. |
| 10 | Etiket ve yazı yerleşimi. Cihaz yerleşiminde `labelPlacement` (`auto` = sembolün varsayılanı, `right`, `left`, `top`, `bottom`, `hidden`), `labelOffsetX/Y` (mm kaydırma), `labelManual` (otomatik düzen dokunmaz), `pinLabelsVisible`, `pinLabelsFlipped`. Kablo verisinde `numberAt` (numaranın A ucundan oranı, 0–1), `numberFlipped`, `numberPlacementManual`. `projectSettings.text`: proje yazı tipi (`fontFamily`) ve tanımlayıcı metin boyları (mm). v9 dosyalar değişiklik gerektirmeden açılır; eksik alanlar varsayılanı alır (görünüm aynı kalır). |
| 11 | Klemens blokları: cihaz yerleşiminde `terminalNumber` (blok içi numara, `-X1:3`), sayfada `terminalBridges` (köprülenen iki klemensin kimliği `a`, `b`; klemensler ayrılsa da köprü kalır, ağda iletken bağlantı sayılır). v10 dosyalar değişiklik gerektirmeden açılır. |
| 12 | `projectSettings.display` (EPLAN görünümü: kablo no çentiği, eğik T düğümü, dolu sayfa bağlantısı oku, resimli kontak aynası; eski dosyalarda kapalı, yeni projelerde açık). Tasarım pininde `nameHeight`, `nameOffsetX/Y`, `descriptionHeight`, `descriptionOffsetX/Y`. Sembolde `image` şekli (`x`, `y`, `width`, `height`, `data` base64) ve metinde `rightAligned`; sembol pininde `labelX`, `labelY`, `labelHeight`, `labelAlign` (pin adının tasarımdaki yeri). v11 dosyalar değişiklik gerektirmeden açılır. |
| 13 | `projectSettings.wireLabel`: kablo etiketi formatı (`parts`: değişken `token` ya da sabit `text`, boş değer kuralı `empty`: `hideWithSeparator`, `hide`, `question`), hazır şablon adı `preset`, şemada tam etiket `showOnSchematic`, kullanıcı şablonları `userTemplates`. Değişkenler: WireNumber, CableType, CrossSection, Color, Description, From/ToDevice, From/ToDeviceDescription, From/ToTerminal, From/ToPin, From/ToPotential, From/ToPage, Potential, Voltage, PotentialKind, Page, Column. v12 dosyalar "sadece kablo numarası" formatıyla açılır. |
| 14 | Yazı yönü: tasarım pininde `nameRotation`, `descriptionRotation` (derece, saat yönü: 0/90/180/270); sembol metninde `rotation`, sembol pininde `labelRotation`. Metin nesnesinin mevcut `rotation` değeri artık çizimde de uygulanır. v13 dosyalar değişiklik gerektirmeden açılır. |
| 15 | Köşe etiketi: cihazda `labelPlacement: "corner"` (kutu içi sol üst) ve `labelPartInfo` (bool, yoksa otomatik: köşedeyse marka/model/sipariş no yazılır); sembolde `referencePosition: "corner"`. v14 dosyalar değişiklik gerektirmeden açılır. |
| 16 | Cihaz tasarım kutusu: dikdörtgende `deviceReference` ve `deviceDescription` (köşede yazılır, "Seçimden cihaz oluştur" cihaza aktarır). v15 dosyalar değişiklik gerektirmeden açılır. |
| 17 | EPLAN çıktısı: `settings.frame` (`classic` / `eplan` — yoksa klasik), `display.eplanLabels`; proje bilgisinde `description`, `brand`, `installationSite`, `projectManager`, `createdDate`, `modifiedDate`, `abbreviation`, `companyAddress`, `companyPhone`, `documentNumber`, `origin`, `plant` (=), `location` (+), `revisions` [{change, date, name}]. v16 dosyalar değişiklik gerektirmeden açılır, görünümleri değişmez. |
| 18 | Kablo kuralları: `settings.plcInputWireColor` / `plcOutputWireColor` (PLC giriş/çıkış kablosu rengi), `settings.wireNaming` (`sequential` / `signal`), `display.showWireColor`. v17 dosyalar değişiklik gerektirmeden açılır. |
| 19 | Pin işlev yazıları: cihaz yerleşiminde `pinTexts` (pin kimliği → işlev yazısı, PLC kutusunda kanalın görevi), `settings.text.pinFunctionHeight`. v18 dosyalar değişiklik gerektirmeden açılır. |
| 20 | Pano yerleşimi: proje cihazında `footprint` (`width`, `height`, `depth` mm; `mount`: `dinRail` / `plate` / `door`; `verify`: ölçü katalogdan doğrulanmadı). v19 dosyalar değişiklik gerektirmeden açılır. |

| 21 | Pano yerleşimi sayfası: sayfa türü `panelLayout`, sayfada `panelScale` (gerçek mm = kağıt mm × ölçek); nesneler `panelEnclosure`, `panelRail`, `panelDuct`, `panelDevice`, `panelDimension` (tüm koordinatlar kağıt mm). v20 dosyalar değişiklik gerektirmeden açılır. |
| 23 | Pano yerleşimi: `page.panelFront` (kapak/ön yüz yerleşimi sayfası). v22 dosyalar değişiklik gerektirmeden açılır. |
| 22 | Pano yerleşimi: `panelLink` nesnesi (şema bağlantı çizgisi: `x1,y1,x2,y2`, `count`, `from`, `to`). v21 dosyalar değişiklik gerektirmeden açılır. |
| 24 | Çok damarlı kablo: `cable` nesnesi (`x1,y1,x2,y2` tanım çizgisi, `reference`, `cableType`, `cores`, `hasPe`, `crossSection`, `length`, `shielded`, `coreScheme`: `colors`/`numbers`, `fromText`, `toText`, `description`); kestiği teller damar olur. v23 dosyalar değişiklik gerektirmeden açılır. |
| 25 | Revizyon izleme: `page.revisionMark` (sayfanın son değiştiği revizyon) ve `baseline` (son yayın: `revision`, `date`, `pageHashes`, `pageNames`, `devices`). v24 dosyalar değişiklik gerektirmeden açılır. |
| 26 | `settings.outputLanguage`: çizim/rapor çıktı dili (`turkish` / `english`). v25 dosyalar değişiklik gerektirmeden açılır. |
| 27 | Kapak kesimi: `footprint.cutout` (`none` / `round` / `rect`), `cutoutWidth` (yuvarlakta çap), `cutoutHeight` (mm). v26 dosyalar değişiklik gerektirmeden açılır. |
| 28 | Plaka delikleri: `footprint.holePitchX`, `holePitchY`, `holeDiameter` (mm); `settings.plateDrill` (`railPitchMm`, `railEndMm`, `ductPitchMm`, `ductEndMm`, `holeMm`). v27 dosyalar değişiklik gerektirmeden açılır. |

> **Bilinen hata (37afe6e):** Bu commit'teki derleme, sürüm sabiti 2'de kaldığı için resim içeren dosyaları
> `"formatVersion": 2` olarak yazdı. Bu dosyalar güncel sürümde sorunsuz açılır ve bir sonraki kayıtta 3 olur.
> Regresyon testleri (`FormatCompatibilityTests`) sürüm numarasını sabite değil sabit değere (3) göre kontrol eder.

## Sürüm yükseltme

Format değiştiğinde `ProjectDocument.CurrentFormatVersion` artırılır ve eski sürümler için dönüşüm adımı
`ProjectSerializer.Deserialize` içinde, nesneye çevirmeden önce JSON ağacı üzerinde uygulanır.
