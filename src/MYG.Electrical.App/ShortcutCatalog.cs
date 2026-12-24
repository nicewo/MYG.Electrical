namespace MYG.Electrical.App;

/// <summary>Uygulamadaki klavye ve fare kısayolları (Yardım → Klavye kısayolları ve docs/KlavyeKisayollari.md).</summary>
public static class ShortcutCatalog
{
    public static readonly IReadOnlyList<(string Group, string Keys, string Action)> All =
    [
        ("Dosya", "Ctrl+N", "Yeni proje"),
        ("Dosya", "Ctrl+O", "Proje aç"),
        ("Dosya", "Ctrl+S", "Kaydet"),
        ("Dosya", "Ctrl+Shift+S", "Farklı kaydet"),
        ("Dosya", "Ctrl+P", "Yazdır (tüm sayfalar / geçerli sayfa / aralık)"),
        ("Dosya", "Ctrl+Shift+P", "Tüm projeyi PDF'e aktar"),
        ("Düzen", "Ctrl+Z / Ctrl+Y", "Geri al / İleri al"),
        ("Düzen", "Ctrl+X / Ctrl+C / Ctrl+V", "Kes / Kopyala / Yapıştır"),
        ("Düzen", "Ctrl+A", "Tümünü seç"),
        ("Düzen", "Del", "Seçimi sil"),
        ("Düzen", "R", "Seçimi veya yerleştirme önizlemesini 90° döndür"),
        ("Düzen", "Ctrl+R", "Fare altındaki pin adını / açıklamasını 90° döndür (dikey yazı)"),
        ("Düzen", "Shift+R", "Seçili cihazın etiketini sıradaki konuma al (sağ → alt → sol → üst)"),
        ("Düzen", "← → ↑ ↓", "Seçimi bir grid adımı kaydır"),
        ("Düzen", "Shift + ok tuşları", "Seçimi 1 mm kaydır"),
        ("Araçlar", "S", "Seç"),
        ("Araçlar", "L", "Çizgi"),
        ("Araçlar", "W", "Kablo (çok damarlı) — tellerin üzerinden çapraz çizin"),
        ("Araçlar", "T", "Metin"),
        ("Araçlar", "D", "Dirsek (90° bağlantı noktası)"),
        ("Araçlar", "J", "T bağlantı"),
        ("Araçlar", "Esc", "İşlemi iptal et, seçim aracına dön"),
        ("Görünüm", "Fare tekerleği", "İmlecin olduğu noktaya yakınlaştır / uzaklaştır"),
        ("Görünüm", "Orta tuş + sürükle", "Kaydır (pan)"),
        ("Görünüm", "F", "Sayfaya sığdır"),
        ("Görünüm", "Ctrl+Num+ / Ctrl+Num−", "Yakınlaştır / Uzaklaştır"),
        ("Sayfa", "PgUp / PgDn", "Önceki / sonraki sayfa"),
        ("Fare", "Ctrl + tık", "Seçime ekle / çıkar"),
        ("Fare", "Yazıya çift tık", "Yerinde düzenle: Enter kaydet, Shift+Enter yeni satır, Esc vazgeç"),
        ("Fare", "Soldan sağa sürükle", "Pencere seçimi: yalnızca tamamen içinde kalanlar"),
        ("Fare", "Sağdan sola sürükle", "Kesişme seçimi: alana değen her şey"),
        ("Fare", "Sağ tık", "Seç aracında bağlam menüsü, diğer araçlarda iptal"),
        ("Fare", "Cihaza çift tık", "Cihaz özellikleri penceresi"),
        ("Fare", "Etiketi sürükle", "Cihaz etiketini taşı (cihaz yerinde kalır, etiket cihazla birlikte taşınır)"),
        ("Fare", "Kablo numarasını sürükle", "Numarayı kablo boyunca kaydır; karşı yana geçince öbür yana yazılır"),
        ("Fare", "Kabloya tık", "Kablo bilgisi (numara, renk, kesit) sağ panelde"),
        ("Fare", "Kütüphaneden sürükle", "Sembol veya cihazı bırakılan noktaya yerleştir"),
        ("Proje", "F7", "Tasarım kuralları denetimi (DRC)"),
        ("Proje", "Ctrl+Shift+K", "Kanal tablosu (PLC / sürücü kanal işlevleri, Excel'den yapıştır)"),
    ];
}
