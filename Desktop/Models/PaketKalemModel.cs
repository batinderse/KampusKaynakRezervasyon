using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KampusKaynakRezervasyon.Desktop.Models;

public sealed class PaketKalemModel : INotifyPropertyChanged
{
    private int _sira;
    private string _kaynakId = string.Empty;
    private DateTime _baslangicTarihi = DateTime.Today;
    private string _baslangicSaati = "09:00";
    private DateTime _bitisTarihi = DateTime.Today;
    private string _bitisSaati = "11:00";
    private string _durum = "BEKLIYOR";
    private string? _hataKodu;
    private string? _hataAciklamasi;
    private int? _ucret;

    public int Sira
    {
        get => _sira;
        set => SetField(ref _sira, value);
    }

    public string KaynakId
    {
        get => _kaynakId;
        set => SetField(ref _kaynakId, value);
    }

    public DateTime BaslangicTarihi
    {
        get => _baslangicTarihi;
        set => SetField(ref _baslangicTarihi, value);
    }

    public string BaslangicSaati
    {
        get => _baslangicSaati;
        set => SetField(ref _baslangicSaati, value);
    }

    public DateTime BitisTarihi
    {
        get => _bitisTarihi;
        set => SetField(ref _bitisTarihi, value);
    }

    public string BitisSaati
    {
        get => _bitisSaati;
        set => SetField(ref _bitisSaati, value);
    }

    public string Durum
    {
        get => _durum;
        set
        {
            if (SetField(ref _durum, value))
            {
                OnPropertyChanged(nameof(DurumRozetiMetni));
                OnPropertyChanged(nameof(DurumRozetiRengi));
                OnPropertyChanged(nameof(DurumArkaplanRengi));
            }
        }
    }

    public string? HataKodu
    {
        get => _hataKodu;
        set
        {
            if (SetField(ref _hataKodu, value))
            {
                OnPropertyChanged(nameof(DurumRozetiMetni));
            }
        }
    }

    public string? HataAciklamasi
    {
        get => _hataAciklamasi;
        set => SetField(ref _hataAciklamasi, value);
    }

    public int? Ucret
    {
        get => _ucret;
        set => SetField(ref _ucret, value);
    }

    public string DurumRozetiMetni
    {
        get
        {
            if (_durum == "TAMAM") return "✓ GEÇTİ";
            if (_durum == "RED") return $"✕ RED ({_hataKodu})";
            return "BEKLİYOR";
        }
    }

    public string DurumRozetiRengi
    {
        get
        {
            if (_durum == "TAMAM") return "#2E7D32"; // Yeşil
            if (_durum == "RED") return "#C62828";   // Kırmızı
            return "#757575";                        // Gri
        }
    }

    public string DurumArkaplanRengi
    {
        get
        {
            if (_durum == "TAMAM") return "#E8F5E9"; // Açık Yeşil
            if (_durum == "RED") return "#FFEBEE";   // Açık Kırmızı
            return "#F5F5F5";                        // Açık Gri
        }
    }

    public string BaslangicIso => $"{BaslangicTarihi:yyyy-MM-dd}T{BaslangicSaati}";
    public string BitisIso => $"{BitisTarihi:yyyy-MM-dd}T{BitisSaati}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
